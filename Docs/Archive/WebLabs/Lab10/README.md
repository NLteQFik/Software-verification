# Лабораторная работа №10. Логирование, Middleware

Отдельный README по ЛР №10. Основные темы: Serilog, конфигурация из `appsettings.json`, собственный Middleware и логирование запросов с ответом не из диапазона 2XX.

## 1. Цель работы

Познакомиться с библиотекой Serilog и изучить работу компонентов Middleware в конвейере обработки HTTP-запросов ASP.NET Core.

Источник: методичка `10_Логирование, Middleware.pdf`, разделы 2–3, вопросы для самопроверки на с. 2.

## 2. Что реализовано

- пакет `Serilog.AspNetCore` в основном проекте `WEB_453502_ARESHCHANKA.UI`;
- настройка Serilog в `Program.cs` через `builder.Host.UseSerilog`;
- настройки Serilog в `appsettings.json`;
- вывод логов в консоль;
- запись логов в файл `Logs/log-ГГГГММДД.txt`;
- собственный Middleware `RequestLoggingMiddleware`;
- логирование всех ответов с кодом состояния вне диапазона 200–299;
- в лог попадают URL и код состояния;
- формат строки соответствует методичке.

Пример строки из файла:

```text
2026-11-27 09:03:09.355 +03:00 [INF] ---> request /nonexistent returns 404
2026-11-27 09:03:09.628 +03:00 [INF] ---> request /Cart/add/1 returns 302
```

## 3. Пакет Serilog

В проект UI добавлен пакет:

```powershell
dotnet add package Serilog.AspNetCore --version 10.0.0
```

Версия `10.0.0` выбрана потому, что проект собирается под `net10.0`. Пакет `Serilog.AspNetCore` подключает:

- `Serilog`;
- `Serilog.Extensions.Hosting`;
- `Serilog.Extensions.Logging`;
- `Serilog.Settings.Configuration`;
- `Serilog.Sinks.Console`;
- `Serilog.Sinks.File`;
- `Serilog.Sinks.Debug`;
- `Serilog.Formatting.Compact`.

Отдельно устанавливать `Serilog.Settings.Configuration`, `Serilog.Sinks.Console` и `Serilog.Sinks.File` не нужно: они уже входят в `Serilog.AspNetCore`.

Фрагмент `WEB_453502_ARESHCHANKA.UI.csproj`:

```xml
<ItemGroup>
  <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.12" />
  <PackageReference Include="Microsoft.AspNetCore.Authentication.OpenIdConnect" Version="10.0.12" />
  <PackageReference Include="Serilog.AspNetCore" Version="10.0.0" />
</ItemGroup>
```

## 4. Настройка Serilog в Program.cs

В начало `Program.cs` добавлен `using Serilog;`, после создания `builder` вызывается:

```csharp
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());
```

Что делает каждая часть:

- `UseSerilog` заменяет стандартный журнал ASP.NET Core на Serilog;
- `ReadFrom.Configuration` читает секцию `Serilog` из `appsettings.json`;
- `ReadFrom.Services` позволяет использовать зарегистрированные в DI сервисы, например enrichers;
- `Enrich.FromLogContext` добавляет свойства из `LogContext`, если они используются.

После этого `ILogger<T>` и `ILoggerFactory` продолжают работать как обычно, но сообщения попадают в настроенные приёмники Serilog.

## 5. Настройки в appsettings.json

Секция `Serilog`:

```json
"Serilog": {
  "Using": [
    "Serilog.Sinks.Console",
    "Serilog.Sinks.File"
  ],
  "MinimumLevel": {
    "Default": "Information",
    "Override": {
      "Microsoft": "Warning",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "WriteTo": [
    {
      "Name": "Console",
      "Args": {
        "outputTemplate": "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
      }
    },
    {
      "Name": "File",
      "Args": {
        "path": "Logs/log-.txt",
        "rollingInterval": "Day",
        "outputTemplate": "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
      }
    }
  ],
  "Enrich": [
    "FromLogContext"
  ]
}
```

Разбор:

- `Using` — подключаемые сборки приёмников;
- `MinimumLevel.Default = Information` — обычные информационные сообщения выводятся;
- `Override` для `Microsoft` и `Microsoft.AspNetCore` — служебные сообщения платформы не засоряют журнал;
- `WriteTo` — два приёмника: консоль и файл;
- `outputTemplate` — единый формат времени, уровня и сообщения;
- `rollingInterval: Day` — новый файл на каждый день;
- `path: Logs/log-.txt` — шаблон имени, дата подставляется автоматически;
- `Enrich: FromLogContext` — поддержка дополнительных свойств из контекста.

Шаблон `{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz}` даёт дату, время с миллисекундами и смещение часового пояса, например `2026-11-27 09:03:09.628 +03:00`.

Шаблон `[{Level:u3}]` даёт трёхбуквенный уровень: `[INF]`, `[WRN]`, `[ERR]`.

Секция `Logging` в `appsettings.json` осталась, но при использовании Serilog именно секция `Serilog` определяет приёмники и минимальный уровень.

## 6. Middleware

Файл `Middleware/RequestLoggingMiddleware.cs`:

```csharp
using Microsoft.AspNetCore.Http;

namespace WEB_453502_ARESHCHANKA.UI.Middleware
{
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(
            RequestDelegate next,
            ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            await _next(context);

            if (context.Response.StatusCode < 200 || context.Response.StatusCode >= 300)
            {
                var url = $"{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}";

                _logger.LogInformation(
                    "---> request {Url} returns {StatusCode}",
                    url,
                    context.Response.StatusCode);
            }
        }
    }
}
```

### 6.1. RequestDelegate

`RequestDelegate` — делегат, который представляет следующий компонент конвейера:

```csharp
public delegate Task RequestDelegate(HttpContext context);
```

Middleware получает его через конструктор и вызывает:

```csharp
await _next(context);
```

Без вызова `_next` конвейер остановится, и следующие компоненты не выполнятся.

### 6.2. Проверка ответа

Логирование выполняется после `await _next(context)`, когда код состояния уже сформирован. Условие:

```csharp
context.Response.StatusCode < 200 || context.Response.StatusCode >= 300
```

пропускает только коды 2XX. В журнал попадают:

- `301`, `302`, `307` — перенаправления;
- `400` — неверный запрос;
- `401` — нет аутентификации;
- `403` — нет прав;
- `404` — ресурс не найден;
- `500` — ошибка сервера.

Коды `200`, `201`, `204` и другие 2XX не логируются.

### 6.3. URL в журнале

URL собирается из пути и строки запроса:

```csharp
var url = $"{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}";
```

Примеры:

```text
/nonexistent
/Cart/add/1
/Catalog?pageNo=2
```

Строка запроса важна для диагностики: по ней видно, какая страница или фильтр вызвали ошибку.

## 7. Подключение Middleware

В `Program.cs`:

```csharp
var app = builder.Build();

app.UseMiddleware<RequestLoggingMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseSession();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
```

Middleware добавлен одним из первых, чтобы видеть ответы всех последующих компонентов:

- перенаправление HTTPS;
- статические файлы;
- сессию;
- аутентификацию и авторизацию;
- маршрутизацию;
- контроллеры и Razor Pages.

Если поставить его после `UseAuthorization`, часть запросов, завершившихся раньше, в журнал не попадёт.

## 8. Проверка работы

1. Запустить PostgreSQL, Keycloak, Redis и API.
2. Запустить UI на `https://localhost:7001`.
3. Открыть несуществующий адрес:

```powershell
curl.exe -k -s -o NUL -w "%{http_code}`n" https://localhost:7001/nonexistent
```

Ожидается `404`, а в консоли и файле появляется:

```text
2026-11-27 09:03:09.355 +03:00 [INF] ---> request /nonexistent returns 404
```

4. Открыть защищённый адрес без входа:

```powershell
curl.exe -k -s -o NUL -w "%{http_code}`n" https://localhost:7001/Cart/add/1
```

Ожидается `302` и строка:

```text
2026-11-27 09:03:09.628 +03:00 [INF] ---> request /Cart/add/1 returns 302
```

5. Открыть существующую страницу:

```powershell
curl.exe -k -s -o NUL -w "%{http_code}`n" https://localhost:7001/Catalog
```

При работающем API ответ `200`, строка в журнал не добавляется.

6. Проверить файл:

```powershell
Get-ChildItem WEB_453502_ARESHCHANKA.UI\Logs
Get-Content WEB_453502_ARESHCHANKA.UI\Logs\log-20261127.txt -Tail 20
```

7. Проверить, что в файл не попадают 2XX-запросы.

Каталог `Logs/` и файлы `*.log` уже исключены из Git через `.gitignore`.

## 9. Вопросы для самопроверки

### 9.1. Для чего используются Middleware?

Middleware — компоненты конвейера, которые обрабатывают HTTP-запрос и ответ. Они могут:

- проверить запрос;
- изменить заголовки;
- выполнить аутентификацию и авторизацию;
- обработать ошибки;
- залогировать запрос;
- вернуть ответ, не передавая запрос дальше;
- выполнить действия после получения ответа от следующих компонентов.

В проекте Middleware только читает код состояния и пишет строку в журнал.

### 9.2. Для чего используется RequestDelegate в конструкторе Middleware?

`RequestDelegate` — ссылка на следующий компонент конвейера. Через него текущий Middleware передаёт управление дальше:

```csharp
await _next(context);
```

Это позволяет встроить компонент в общую цепочку, не нарушая обработку запроса.

### 9.3. Как работает конвейер обработки HTTP-запроса?

Запрос проходит компоненты в порядке их регистрации. Каждый компонент может:

1. выполнить код до вызова `_next`;
2. вызвать следующий компонент;
3. выполнить код после возврата из `_next`;
4. не вызывать `_next` и завершить обработку.

Схема:

```text
Запрос
  -> Middleware 1
       -> Middleware 2
            -> Endpoint
       <- Middleware 2
  <- Middleware 1
Ответ
```

Поэтому логирование после `_next` видит уже сформированный код ответа.

### 9.4. Может ли Middleware обработать ответ, передаваемый клиенту?

Да. После `await _next(context)` доступны:

- `context.Response.StatusCode`;
- `context.Response.Headers`;
- `context.Response.Body`;
- признаки начала отправки ответа.

Можно изменить заголовки, записать данные в тело или залогировать ответ. В проекте Middleware читает код состояния и URL. Если ответ уже начал отправляться, менять заголовки нельзя, но логирование остаётся возможным.

### 9.5. Как добавить Middleware в конвейер?

Через `UseMiddleware<T>`:

```csharp
app.UseMiddleware<RequestLoggingMiddleware>();
```

Порядок вызова определяет порядок в конвейере. Также можно использовать `app.Use(...)` с делегатом, но для класса с зависимостями удобнее `UseMiddleware<T>`.

## 10. Источники

- Методичка `10_Логирование, Middleware.pdf`, разделы 2–3, вопросы для самопроверки с. 2.
- Serilog GitHub — https://github.com/serilog
- Serilog.AspNetCore — https://github.com/serilog/serilog-aspnetcore
- Serilog.Settings.Configuration — https://github.com/serilog/serilog-settings-configuration
- Serilog.Sinks.Console — https://github.com/serilog/serilog-sinks-console
- Serilog.Sinks.File — https://github.com/serilog/serilog-sinks-file
- Microsoft Learn: ASP.NET Core Middleware — https://learn.microsoft.com/aspnet/core/fundamentals/middleware/
- Microsoft Learn: Write custom ASP.NET Core middleware — https://learn.microsoft.com/aspnet/core/fundamentals/middleware/write
- Microsoft Learn: Logging in .NET — https://learn.microsoft.com/dotnet/core/extensions/logging

## 11. Связь с другими лабораторными

- ЛР №9 создала проект тестов и проверила контроллер и логику API.
- ЛР №10 добавила Serilog и Middleware в основной проект UI.
- Логирование не зависит от API: Middleware работает на уровне HTTP-конвейера UI и видит все ответы, включая 404, 302 и 500.
