# Лабораторная работа №4. Работа с REST API

Отдельный README по ЛР №4. Здесь собраны теория, контрольные вопросы и привязка к текущему коду проекта.

## 1. Цель работы

Познакомиться с принципами REST, научиться создавать Web API на ASP.NET Core, подключать PostgreSQL через Entity Framework Core и использовать API из MVC-приложения.

Источник: методичка `4_REST API(4).V04.pdf`, разделы 3.1–3.12, контрольные вопросы на с. 20.

## 2. Архитектура

```text
Браузер
  |
  v
WEB_453502_ARESHCHANKA.UI
  |
  | HttpClient, JSON
  v
WEB_453502_ARESHCHANKA.API
  |
  | EF Core, Npgsql
  v
PostgreSQL в Docker
```

Три проекта:

| Проект | Назначение |
|---|---|
| `WEB_453502_ARESHCHANKA.Domain` | `Book`, `Category`, `ResponseData<T>`, `ListModel<T>` |
| `WEB_453502_ARESHCHANKA.API` | REST API, EF Core, PostgreSQL, миграции, кэш |
| `WEB_453502_ARESHCHANKA.UI` | MVC-каталог, Razor Pages админки, клиенты API |

## 3. Что реализовано в API

### 3.1. Контекст БД

`WEB_453502_ARESHCHANKA.API/Data/AppDbContext.cs`:

```csharp
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Book> Books { get; set; } = null!;
    public DbSet<Category> Categories { get; set; } = null!;
}
```

`DbContext` регистрируется в `Program.cs`:

```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));
```

### 3.2. Миграции и заполнение БД

- `Migrations/20261125085910_InitialCreate.cs`;
- `Data/DbInitializer.cs`.

`SeedData`:

1. Создаёт Scope.
2. Получает `AppDbContext`.
3. Выполняет `Database.MigrateAsync()`.
4. Если категорий нет, добавляет 7 категорий и 14 книг.
5. Не задаёт `Id`.
6. Формирует абсолютные URL изображений API.
7. Сохраняет данные через `SaveChangesAsync`.

### 3.3. Контроллер категорий

`Controllers/CategoriesController.cs`:

- `GET /api/categories`;
- `GET /api/categories/{id}`;
- `POST /api/categories`;
- `PUT /api/categories/{id}`;
- `DELETE /api/categories/{id}`.

Контроллер создан по шаблону API-контроллера с Entity Framework.

### 3.4. Minimal API книг

`EndPoints/BookEndpoints.cs`:

- `GET /api/books/{id:int}`;
- `PUT /api/books/{id:int}`;
- `DELETE /api/books/{id:int}`.

Список и создание вынесены в вертикальные срезы:

- `Features/GetAllBooks.cs` — `GET /api/books/{category:alpha?}`;
- `Features/AddNewBook.cs` — `POST /api/books`.

После ЛР №5 создание и обновление принимают `multipart/form-data` с полями `book` и `file`.

### 3.5. MediatR

`Use-Cases/GetListOfBooks.cs` содержит запрос и обработчик:

```csharp
public sealed record GetListOfBooks(
    string? CategoryNormalizedName,
    int PageNo = 1,
    int PageSize = 3) : IRequest<ResponseData<ListModel<Book>>>;
```

Обработчик фильтрует по `Category.NormalizedName`, ограничивает размер страницы 20 и возвращает `ResponseData<ListModel<Book>>`.

По условию ЛР №4 MediatR обязателен, но по необязательному п. 3.13 активным маршрутом списка является вертикальный срез `GetAllBooks`. Файл MediatR оставлен как реализация п. 3.10, но маршрут для него не регистрируется.

### 3.6. Вертикальные срезы и FluentValidation

`Features/AddNewBook.cs` содержит:

- `RequestDTO`;
- `RequestValidator`;
- `Endpoint : IEndpoint`;
- `Handler`.

`Abstractions/IEndpoint.cs`:

```csharp
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
```

`Extensions/MapIEndpointsExtensions.cs` через рефлексию находит все реализации `IEndpoint` и вызывает `MapEndpoint`.

### 3.7. Кэширование и авторизация

После ЛР №6 и ЛР №8 API дополнительно использует:

- JWT Bearer;
- политику `admin` с ролью `POWER-USER`;
- Hybrid Cache и Redis для списка книг.

Это не отменяет REST-контракты ЛР №4, а расширяет их.

## 4. Что реализовано в UI

- `Models/UriData.cs` — базовый адрес API;
- `Services/BookService/IBookService.cs`;
- `Services/BookService/ApiBookService.cs`;
- `Services/CategoryService/ICategoryService.cs`;
- `Services/CategoryService/ApiCategoryService.cs`;
- `Extensions/HostingExtensions.cs` — регистрация `AddHttpClient`;
- `appsettings.json` — `UriData:ApiUri`;
- `BookController` — каталог;
- `Views/Book/*` — карточки, фильтр, страницы.

`ApiBookService`:

- получает список книг;
- получает книгу по Id;
- создаёт, обновляет и удаляет книги;
- использует `MultipartFormDataContent` для файлов;
- передаёт Bearer-токен для защищённых методов.

## 5. Теоретическая часть и контрольные вопросы

### 5.1. REST

REST — стиль взаимодействия клиента и сервера, основанный на ресурсах и HTTP-методах.

- `GET` — чтение;
- `POST` — создание;
- `PUT` — полное обновление;
- `DELETE` — удаление.

Коды:

- `200 OK`;
- `201 Created`;
- `204 No Content`;
- `400 Bad Request`;
- `401 Unauthorized`;
- `403 Forbidden`;
- `404 Not Found`;
- `500 Internal Server Error`.

`GET`, `PUT`, `DELETE` идемпотентны; `POST` — нет.

### 5.2. Контроллер API и обычный MVC-контроллер

**Вопрос 1. Чем контроллер API отличается от обычного контроллера?**

- API-контроллер помечается `[ApiController]`.
- Использует атрибутную маршрутизацию.
- Возвращает данные, а не `ViewResult`.
- Автоматически форматирует ответ в JSON.
- Автоматически возвращает `400` при невалидной модели.
- Не участвует в маршруте `{controller}/{action}/{id?}` как обычный MVC-контроллер.

Пример: `CategoriesController`.

### 5.3. Выбор Action

**Вопрос 2. Как осуществляется выбор метода контроллера API при обработке HTTP-запроса?**

По HTTP-методу и шаблону маршрута:

```csharp
[HttpGet("{id}")]
[HttpPost]
[HttpPut("{id}")]
[HttpDelete("{id}")]
```

Учитываются ограничения маршрута (`{id:int}`), параметры и атрибуты. В Minimal API метод выбирается по `MapGet`, `MapPost`, `MapPut`, `MapDelete`.

### 5.4. Передача данных

**Вопрос 3. Где в запросе и в каком виде передаются данные в контроллер API?**

- route — `/api/books/1`;
- query string — `?pageNo=2&pageSize=3`;
- body — JSON или `multipart/form-data`;
- headers — `Content-Type`, `Authorization`;
- cookies.

Модель привязывается через `[FromRoute]`, `[FromQuery]`, `[FromBody]`, `[FromForm]`.

### 5.5. Scoped-сервис

**Вопрос 4. Как в коде получить Scoped-сервис?**

Внутри запроса — через конструктор или `[FromServices]`.

Вне запроса:

```csharp
using var scope = app.Services.CreateScope();
var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
```

Именно так работает `DbInitializer.SeedData`.

### 5.6. Возвращаемые значения

**Вопрос 5. Что могут возвращать методы контроллера API?**

- `ActionResult<T>`;
- `IActionResult`;
- конкретный тип (`Book`, `List<Book>`);
- `IResult`/`TypedResults` в Minimal API;
- `NotFound()`, `BadRequest()`, `NoContent()`;
- `Json()`, `File()`, `Redirect()`.

### 5.7. Minimal API

**Вопрос 6. Что такое Minimal API?**

Способ описания HTTP-точек без контроллеров:

```csharp
app.MapGet("/api/books/{id:int}", Handler);
```

Поддерживает DI, привязку параметров, маршруты и типизированные ответы.

### 5.8. Регистрация endpoint

**Вопрос 7. Как зарегистрировать конечную точку для Minimal API?**

```csharp
app.MapGet("/api/books", Handler);
```

В проекте точки списка и создания регистрируются через `IEndpoint` и `MapIEndpoints`.

### 5.9. Группа endpoint

**Вопрос 8. Как зарегистрировать группу конечных точек для Minimal API?**

```csharp
var group = app.MapGroup("/api/books");
group.MapGet("/{id:int}", GetBookById);
group.MapPut("/{id:int}", UpdateBook);
group.MapDelete("/{id:int}", DeleteBook);
```

В проекте группа находится в `EndPoints/BookEndpoints.cs`.

## 6. Проверка

1. Запустить Docker Desktop и контейнеры:

```powershell
cd WEB_453502_ARESHCHANKA.API
docker compose --env-file postgres.env up -d
```

2. Запустить API и UI.
3. Открыть `https://localhost:7002/api/books`.
4. Проверить:
   - список книг;
   - фильтрацию;
   - пагинацию;
   - изображение `https://localhost:7002/Images/1984.jpg`;
   - каталог UI `/Catalog`.
5. В финальном проекте список книг кэшируется через Redis, а защищённые методы требуют JWT.

## 7. Источники

- Методичка `4_REST API(4).V04.pdf`, разделы 3.1–3.12, контрольные вопросы с. 20.
- Microsoft Learn: Web API — https://learn.microsoft.com/aspnet/core/web-api/
- Microsoft Learn: Minimal APIs — https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis
- Microsoft Learn: Routing — https://learn.microsoft.com/aspnet/core/fundamentals/routing
- Microsoft Learn: EF Core — https://learn.microsoft.com/ef/core/
- Microsoft Learn: Migrations — https://learn.microsoft.com/ef/core/managing-schemas/migrations/
- Npgsql EF Core — https://www.npgsql.org/efcore/
- MediatR README — https://github.com/jbogard/MediatR
- FluentValidation — https://docs.fluentvalidation.net/
- Microsoft Learn: HttpClient factory — https://learn.microsoft.com/dotnet/core/extensions/httpclient-factory

## 8. Связь с другими лабораторными

- ЛР №3 создала `ResponseData`, `ListModel` и сервисный слой.
- ЛР №5 перевела создание/редактирование книг на `multipart/form-data`.
- ЛР №6 защитила API через JWT и Keycloak.
- ЛР №7 добавила AJAX-пагинацию в UI.
- ЛР №8 добавила Redis-кэш и изменила доступ к `GET /api/books/{id}` на «любой авторизованный пользователь».
