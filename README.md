# WEB_453502_ARESHCHANKA

Лабораторные работы №4–8. REST API, Razor Pages, передача файлов, аутентификация, Tag Helpers, AJAX, маршрутизация, кэширование и сессия.

Разделы 1–12 относятся к лабораторной работе №4, раздел 13 — к лабораторной работе №5, раздел 14 — к лабораторной работе №6, раздел 15 — к лабораторной работе №7, раздел 16 — к лабораторной работе №8.

## 1. Цель работы

Познакомиться с принципами построения REST-сервисов, научиться создавать API на ASP.NET Core, подключать его к PostgreSQL через Entity Framework Core и использовать это API из существующего MVC-приложения.

## 2. Что реализовано

В решении три проекта:

| Проект | Назначение |
|---|---|
| `WEB_453502_ARESHCHANKA.Domain` | Сущности `Book`, `Category` и общие модели `ResponseData<T>`, `ListModel<T>` |
| `WEB_453502_ARESHCHANKA.API` | REST API: контроллер категорий, Minimal API книг, PostgreSQL, миграции, заполнение БД, вертикальные срезы |
| `WEB_453502_ARESHCHANKA.UI` | MVC-приложение каталога книг, которое получает данные не из памяти, а из API |

Основные возможности:

- хранение книг и категорий в PostgreSQL;
- автоматическое применение миграций и первичное заполнение базы при старте API;
- REST-контроллер категорий с полным CRUD;
- Minimal API книг с CRUD;
- получение списка книг с фильтрацией по категории и пагинацией;
- ограничение размера страницы (не более 20 записей);
- возврат списка в обёртке `ResponseData<ListModel<Book>>`;
- вертикальные срезы для получения списка и добавления книги;
- валидация добавляемой книги через FluentValidation;
- автоматическая регистрация endpoint-ов через интерфейс `IEndpoint` и рефлексию;
- работа UI с API через типизированные `HttpClient`;
- раздача изображений из `wwwroot/Images` API.

## 3. Архитектура

```text
Браузер
  |
  | HTTPS :7001
  v
WEB_453502_ARESHCHANKA.UI
  |
  | HTTP-запросы через HttpClient
  | https://localhost:7002/api/...
  v
WEB_453502_ARESHCHANKA.API
  |
  | Entity Framework Core, Npgsql
  v
PostgreSQL в Docker :5432
```

UI не обращается к базе напрямую. Он выступает клиентом API. Такое разделение позволяет независимо менять интерфейс и серверную часть, а также использовать одно API несколькими клиентами.

## 4. Теория

### 4.1. REST

REST (Representational State Transfer) — архитектурный стиль взаимодействия клиента и сервера. Основные идеи:

- **Ресурс** — объект предметной области, у которого есть адрес. В работе это книги (`/api/books`) и категории (`/api/categories`).
- **HTTP-метод** описывает операцию над ресурсом:
  - `GET` — получить данные;
  - `POST` — создать объект;
  - `PUT` — полностью обновить объект;
  - `DELETE` — удалить объект.
- **Stateless** — сервер не хранит состояние клиента между запросами. Каждый запрос содержит всё необходимое для его обработки.
- **Единый интерфейс** — данные передаются в стандартном формате, чаще всего JSON.
- **Коды состояния** сообщают результат:
  - `200 OK` — успешное чтение;
  - `201 Created` — объект создан;
  - `204 No Content` — успешно, но тело ответа не нужно (например, после `PUT` или `DELETE`);
  - `400 Bad Request` — некорректные данные;
  - `404 Not Found` — объект не найден;
  - `500 Internal Server Error` — ошибка сервера.

`GET`, `PUT` и `DELETE` являются идемпотентными: повторный запрос с теми же данными не должен менять результат. `POST` идемпотентным не является: повторная отправка создаёт новый объект.

### 4.2. Контроллер API и обычный MVC-контроллер

Обычный MVC-контроллер возвращает представление (`View`) или результат перенаправления. Контроллер API:

- помечается атрибутом `[ApiController]`;
- использует атрибутную маршрутизацию, например `[Route("api/[controller]")]`;
- возвращает данные, а не HTML;
- автоматически форматирует ответ в JSON;
- автоматически возвращает `400`, если модель запроса не прошла валидацию;
- не участвует в стандартном MVC-маршруте `{controller}/{action}/{id?}`.

В проекте контроллер категорий создан по шаблону «API controller with actions, using Entity Framework». Он получает `AppDbContext` через конструктор и выполняет операции через `DbSet<Category>`.

### 4.3. Minimal API

Minimal API позволяет описывать endpoint-ы без контроллеров:

```csharp
app.MapGet("/api/books/{id:int}", Handler);
```

Маршрут, HTTP-метод и обработчик задаются в одном месте. Параметры обработчика автоматически заполняются из:

- сегментов маршрута (`{id:int}`);
- строки запроса (`pageNo`, `pageSize`);
- тела запроса (сложные типы, например `Book`);
- DI-контейнера (`AppDbContext`, `IValidator<T>`).

Группа endpoint-ов создаётся через `MapGroup`:

```csharp
var group = app.MapGroup("/api/books").WithTags(nameof(Book));
group.MapGet("/{id:int}", GetBookById);
group.MapPut("/{id:int}", UpdateBook);
group.MapDelete("/{id:int}", DeleteBook);
```

Группа позволяет задать общий префикс маршрута и общие метаданные, например тег для OpenAPI.

### 4.4. Entity Framework Core, DbContext и миграции

`AppDbContext` — это сессия работы с базой данных. Он содержит `DbSet<T>` для каждой сущности:

```csharp
public DbSet<Book> Books { get; set; }
public DbSet<Category> Categories { get; set; }
```

`DbContext` регистрируется как **Scoped**-сервис: на каждый HTTP-запрос создаётся свой экземпляр. Это важно, потому что `DbContext` не является потокобезопасным.

Связь книг и категорий описана навигационными свойствами:

- `Book.CategoryId` — внешний ключ;
- `Book.Category` — навигация на категорию;
- `Category.Books` — обратная коллекция.

EF Core по соглашениям сам определяет связь «один ко многим» и создаёт внешний ключ.

**Миграция** — это сгенерированное описание изменения схемы базы. Команда

```powershell
dotnet ef migrations add InitialCreate
```

создаёт файлы миграции, а команда

```powershell
dotnet ef database update
```

применяет их к PostgreSQL и создаёт таблицы `Books`, `Categories` и служебную `__EFMigrationsHistory`.

Миграция в проекте: `WEB_453502_ARESHCHANKA.API/Migrations/20261125085910_InitialCreate.cs`.

### 4.5. PostgreSQL в Docker

`compose.yaml` описывает два сервиса:

- `postgres` — сервер базы данных, порт `5432`;
- `pgadmin` — веб-интерфейс администрирования, порт `5454`.

Пароли и имя базы хранятся в `postgres.env`. Этот файл добавлен в `.gitignore`, потому что содержит учётные данные.

Docker создаёт:

- контейнер `postgres`;
- контейнер `pgadmin4`;
- том `postgres_data` для постоянного хранения данных;
- сеть `postgres_network`, через которую pgAdmin обращается к серверу по имени `postgres`.

Важно: внутри Docker-сети сервер доступен по имени `postgres`, а с хоста — по `127.0.0.1:5432`. Поэтому pgAdmin подключается к хосту `postgres`, а строка подключения API — к `127.0.0.1`.

### 4.6. MediatR

MediatR реализует паттерн «запрос — обработчик» (request/handler). Вместо того чтобы размещать логику выборки в endpoint-е, создаётся запрос:

```csharp
public sealed record GetListOfBooks(
    string? CategoryNormalizedName,
    int PageNo = 1,
    int PageSize = 3) : IRequest<ResponseData<ListModel<Book>>>;
```

и обработчик:

```csharp
public class GetListOfBooksHandler(AppDbContext db)
    : IRequestHandler<GetListOfBooks, ResponseData<ListModel<Book>>>
```

Endpoint вызывает `mediator.Send(request)` и получает готовый результат. Это уменьшает связанность: endpoint отвечает только за HTTP, а обработчик — за бизнес-логику.

В проекте обработчик `GetListOfBooks` оставлен как реализация обязательного пункта 3.10. По условию необязательного пункта 3.13 активным маршрутом списка книг является вертикальный срез `GetAllBooks`, поэтому endpoint для MediatR-запроса не регистрируется. Это решение описано в разделе 9.

### 4.7. Вертикальные срезы и FluentValidation

Вертикальный срез (vertical slice) группирует всё, что нужно для одной функции, в одном месте: DTO, валидатор, обработчик и endpoint. В проекте это файлы:

- `Features/GetAllBooks.cs`;
- `Features/AddNewBook.cs`.

Интерфейс `IEndpoint`:

```csharp
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
```

Класс `MapIEndpointsExtensions` через рефлексию находит все неабстрактные классы, реализующие `IEndpoint`, создаёт их экземпляры и вызывает `MapEndpoint`. Благодаря этому в `Program.cs` достаточно одной строки:

```csharp
app.MapIEndpoints();
```

FluentValidation позволяет описать правила валидации отдельно от модели:

```csharp
RuleFor(r => r.Name)
    .NotEmpty()
    .MaximumLength(100);
RuleFor(r => r.Price)
    .GreaterThan(0);
```

Валидаторы регистрируются сканированием сборки:

```csharp
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);
```

В обработчике `AddNewBook` валидатор внедряется через DI и вызывается до записи в базу.

### 4.8. HttpClient и внедрение зависимостей

UI получает данные через типизированные клиенты:

```csharp
builder.Services.AddHttpClient<IBookService, ApiBookService>(options =>
    options.BaseAddress = new Uri(uriData.ApiUri + "books"));
```

`AddHttpClient` регистрирует `HttpClient` с настроенным базовым адресом и создаёт `ApiBookService` при необходимости. Такой клиент называется типизированным: логика запросов инкапсулирована в сервисе, а не размазана по контроллерам.

Сервисы регистрируются по интерфейсам `IBookService` и `ICategoryService`. Контроллер `BookController` не знает, откуда приходят данные — из памяти или из API. Это позволяет заменить реализацию без изменения контроллера.

JSON десериализуется с политикой `JsonNamingPolicy.CamelCase`, потому что ASP.NET Core по умолчанию сериализует свойства в camelCase (`currentPage`, `totalPages`, `errorMessage`).

### 4.9. Пагинация и ResponseData

Список книг возвращается в виде:

```json
{
  "data": {
    "items": [],
    "currentPage": 1,
    "totalPages": 5
  },
  "successfull": true,
  "errorMessage": null
}
```

`ResponseData<T>` позволяет клиенту единообразно обрабатывать успех и ошибку. `ListModel<T>` хранит элементы страницы, текущую страницу и общее количество страниц.

Пагинация реализована через `CountAsync`, `Skip` и `Take`. Сначала вычисляется общее количество записей, затем — количество страниц. Размер страницы ограничивается:

```csharp
const int maxPageSize = 20;
pageSize = Math.Clamp(pageSize, 1, maxPageSize);
```

Если запрошена страница больше последней, возвращается `ResponseData` с `successfull: false` и сообщением `Страница не найдена`.

## 5. Пошаговая реализация

### 5.1. Проект API

Проект `WEB_453502_ARESHCHANKA.API` создан как ASP.NET Core Web API. В `launchSettings.json` заданы порты:

- HTTPS — `7002`;
- HTTP — `5002`.

Для API отключён автоматический запуск браузера (`launchBrowser: false`), потому что API не имеет стартовой HTML-страницы.

В проект добавлены пакеты:

- `Microsoft.EntityFrameworkCore`;
- `Microsoft.EntityFrameworkCore.Tools`;
- `Microsoft.VisualStudio.Web.CodeGeneration.Design`;
- `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` (поставщик PostgreSQL);
- `MediatR`;
- `FluentValidation.DependencyInjectionExtensions`.

Изображения скопированы в `WEB_453502_ARESHCHANKA.API/wwwroot/Images`. Статические файлы подключены в конвейере:

```csharp
app.UseStaticFiles();
```

Поэтому изображение доступно по адресу `https://localhost:7002/Images/1984.jpg`.

Шаблонные файлы `WeatherForecast.cs` и `Controllers/WeatherForecastController.cs` удалены, чтобы в проекте не оставалось кода, не относящегося к предметной области.

### 5.2. Docker Compose

Файл `compose.yaml` находится в папке API. Запуск:

```powershell
cd WEB_453502_ARESHCHANKA.API
docker compose --env-file postgres.env up -d
```

Проверка контейнеров:

```powershell
docker ps
```

Ожидаемые контейнеры: `postgres` и `pgadmin4`.

pgAdmin доступен по адресу `http://localhost:5454`. Логин и пароль берутся из `postgres.env`. При подключении к серверу:

- Host — `postgres`;
- Port — `5432`;
- Database — `MenuDb`;
- Username — `admin`;
- Password — из `postgres.env`.

### 5.3. Контекст базы данных

Файл `Data/AppDbContext.cs`:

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

`null!` сообщает компилятору, что свойства будут заполнены EF Core через рефлексию, а не конструктором.

### 5.4. Строка подключения и регистрация контекста

В `appsettings.json` API добавлены:

```json
"ConnectionStrings": {
  "Postgres": "Server=127.0.0.1; Port=5432; Database=MenuDb; User Id=admin; Password=..."
},
"UriData": {
  "ApiUri": "https://localhost:7002"
}
```

Пароль соответствует значению из `postgres.env`. По условию лабораторной строка подключения хранится в `appsettings.json`.

Регистрация контекста в `Program.cs`:

```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));
```

`builder.Configuration` читает настройки из `appsettings.json` и переменных окружения.

### 5.5. Заполнение базы

Файл `Data/DbInitializer.cs` содержит метод:

```csharp
public static async Task SeedData(WebApplication app)
```

Метод:

1. Создаёт scope через `app.Services.CreateScope()`.
2. Получает `AppDbContext` из DI.
3. Выполняет `await context.Database.MigrateAsync()`.
4. Если категории уже есть, завершает работу.
5. Создаёт 7 категорий и 14 книг.
6. Не задаёт `Id` — идентификаторы назначает PostgreSQL.
7. Устанавливает связь книги с категорией через навигационное свойство `Category`.
8. Формирует абсолютные адреса изображений из `UriData:ApiUri`.
9. Сохраняет данные через `SaveChangesAsync()`.

Использование scope обязательно: `AppDbContext` — Scoped-сервис, а `SeedData` выполняется вне HTTP-запроса, где готового scope нет.

### 5.6. Контроллер категорий

Файл `Controllers/CategoriesController.cs` создан по шаблону API-контроллера с Entity Framework. Маршрут:

```csharp
[Route("api/[controller]")]
```

даёт адрес `/api/Categories`. Контроллер содержит:

- `GET /api/Categories` — список категорий;
- `GET /api/Categories/{id}` — категория по Id;
- `POST /api/Categories` — создание;
- `PUT /api/Categories/{id}` — обновление;
- `DELETE /api/Categories/{id}` — удаление.

Категории возвращаются как обычный JSON-массив. UI-сервис `ApiCategoryService` оборачивает этот массив в `ResponseData<List<Category>>`, потому что интерфейс `ICategoryService` исторически возвращает `ResponseData`.

### 5.7. Minimal API книг

Файл `EndPoints/BookEndpoints.cs` содержит группу `/api/books` и endpoint-ы:

- `GET /api/books/{id:int}`;
- `PUT /api/books/{id:int}`;
- `DELETE /api/books/{id:int}`.

Получение списка и создание книги вынесены в вертикальные срезы. Это соответствует пункту 3.13.7: автоматически созданные в пункте 3.8 endpoint-ы списка и добавления удалены.

### 5.8. MediatR-запрос списка

Файл `Use-Cases/GetListOfBooks.cs` содержит запрос и обработчик, которые реализуют обязательный пункт 3.10. Обработчик:

- фильтрует книги по `Category.NormalizedName`;
- считает общее количество;
- ограничивает `PageSize` значением 20;
- применяет `Skip` и `Take`;
- возвращает `ResponseData<ListModel<Book>>`.

Endpoint для этого запроса не регистрируется, так как активная точка списка реализована вертикальным срезом.

### 5.9. Вертикальный срез получения списка

Файл `Features/GetAllBooks.cs` содержит:

- `Endpoint` — реализацию `IEndpoint`;
- `Handler` — статический метод, который принимает `AppDbContext`, категорию, номер и размер страницы.

Маршрут:

```text
GET /api/books/{category:alpha?}?pageNo=1&pageSize=3
```

Категория передаётся сегментом маршрута, номер и размер страницы — параметрами строки запроса. Ограничение `{category:alpha?}` не конфликтует с `/{id:int}`: числовой сегмент обрабатывается endpoint-ом книги по Id, буквенный — фильтром по категории.

Запрос выполняется с `AsNoTracking()`, потому что данные только читаются. Навигационное свойство `Category` намеренно не загружается через `Include`: фильтрация выполняется SQL-соединением, а ответ не содержит циклическую ссылку `Book → Category → Books`.

### 5.10. Вертикальный срез добавления книги

Файл `Features/AddNewBook.cs` содержит:

- `RequestDTO` — запись с полями `Name`, `Author`, `Description`, `Price`, `CategoryId`;
- `RequestValidator` — правила FluentValidation;
- `Endpoint` — `POST /api/books`;
- `Handler` — проверку валидации, проверку существования категории, создание и сохранение книги.

В отличие от примера из методички, в обработчике явно вызывается:

```csharp
db.Books.Add(book);
await db.SaveChangesAsync();
```

Без `db.Books.Add(book)` объект не попадает в контекст и не сохраняется. Это ошибка в примере методички, которая исправлена в проекте.

Endpoint отключает антифоржери-проверку:

```csharp
.DisableAntiforgery()
```

Это необходимо для Minimal API, принимающего JSON от внешних клиентов.

При некорректных данных возвращается `400 Bad Request` со списком сообщений валидатора. При несуществующей категории также возвращается `400`. При успехе — `201 Created` и созданный объект.

### 5.11. Регистрация вертикальных срезов

Файл `Abstractions/IEndpoint.cs` описывает контракт endpoint-а.

Файл `Extensions/MapIEndpointsExtensions.cs` через рефлексию:

1. Получает все типы сборки API.
2. Отбирает классы, реализующие `IEndpoint`.
3. Исключает интерфейсы и абстрактные классы.
4. Создаёт экземпляры через `Activator.CreateInstance`.
5. Вызывает `MapEndpoint` для каждого.

В `Program.cs` добавлены:

```csharp
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);
app.MapIEndpoints();
```

### 5.12. UI: UriData и настройки

Класс `Models/UriData.cs` хранит адрес API:

```csharp
public class UriData
{
    public string ApiUri { get; set; } = string.Empty;
}
```

В `appsettings.json` UI:

```json
"UriData": {
  "ApiUri": "https://localhost:7002/api/"
}
```

В `Program.cs` настройки читаются через `IConfiguration`:

```csharp
var uriData = builder.Configuration.GetSection(nameof(UriData)).Get<UriData>() ?? new UriData();
builder.RegisterCustomServices(uriData);
```

### 5.13. UI: ApiBookService

`Services/BookService/ApiBookService.cs` реализует `IBookService`:

- `GetBookListAsync` формирует URL с категорией, `pageNo` и `pageSize`;
- `GetBookByIdAsync` запрашивает книгу по Id;
- `CreateBookAsync` отправляет JSON через `POST`;
- `UpdateBookAsync` отправляет JSON через `PUT`;
- `DeleteBookAsync` отправляет `DELETE`.

Сервис обрабатывает:

- успешный ответ;
- ошибочный HTTP-статус;
- ошибку разбора JSON;
- сетевую ошибку.

Размер страницы берётся из `ItemsPerPage` (в проекте — 3). Если размер отличается от 3, он передаётся в query string.

Параметр `formFile` присутствует в интерфейсе `IBookService` с лабораторной работы №3, но в лабораторной работе №4 загрузка файлов не реализуется. Изображения книг задаются при заполнении базы.

### 5.14. UI: ApiCategoryService

`Services/CategoryService/ApiCategoryService.cs` запрашивает `/api/categories`, десериализует массив категорий и возвращает `ResponseData<List<Category>>.Success(...)`. При ошибке возвращается `ResponseData.Error(...)`.

### 5.15. Переключение DI

В `Extensions/HostingExtensions.cs` memory-сервисы заменены на API-сервисы:

```csharp
builder.Services.AddHttpClient<IBookService, ApiBookService>(options =>
    options.BaseAddress = new Uri(uriData.ApiUri + "books"));

builder.Services.AddHttpClient<ICategoryService, ApiCategoryService>(options =>
    options.BaseAddress = new Uri(uriData.ApiUri + "categories"));
```

Классы `MemoryBookService` и `MemoryCategoryService` оставлены в проекте как материал предыдущих лабораторных, но в DI больше не регистрируются.

### 5.16. Представления

Представления каталога уже умели работать с `ListModel<Book>`, поэтому их логика не менялась. Единственное изменение — резервная картинка для книги без изображения теперь ссылается на существующий файл `wwwroot/images/default-profile-picture.png`.

Карточка книги использует абсолютный адрес изображения, полученный из API:

```html
<img src="https://localhost:7002/Images/1984.jpg" ... />
```

## 6. Эндпоинты API

| Метод | Адрес | Назначение | Успешный ответ |
|---|---|---|---|
| GET | `/api/categories` | Список категорий | `200`, JSON-массив |
| GET | `/api/categories/{id}` | Категория по Id | `200` или `404` |
| POST | `/api/categories` | Создать категорию | `201` |
| PUT | `/api/categories/{id}` | Обновить категорию | `204` |
| DELETE | `/api/categories/{id}` | Удалить категорию | `204` |
| GET | `/api/books` | Список книг | `200`, `ResponseData<ListModel<Book>>` |
| GET | `/api/books/{category}` | Книги категории | `200`, `ResponseData<ListModel<Book>>` |
| GET | `/api/books?pageNo=2&pageSize=3` | Страница списка | `200`, `ResponseData<ListModel<Book>>` |
| GET | `/api/books/{id}` | Книга по Id | `200` или `404` |
| POST | `/api/books` | Создать книгу | `201` или `400` |
| PUT | `/api/books/{id}` | Обновить книгу | `204`, `400` или `404` |
| DELETE | `/api/books/{id}` | Удалить книгу | `204` или `404` |

Пример ответа списка:

```json
{
  "data": {
    "items": [
      {
        "id": 1,
        "name": "1984",
        "author": "Джордж Оруэлл",
        "description": "Антиутопический роман о тоталитарном обществе и свободе личности.",
        "price": 15.99,
        "image": "https://localhost:7002/Images/1984.jpg",
        "mimeType": "image/jpeg",
        "categoryId": 1,
        "category": null
      }
    ],
    "currentPage": 1,
    "totalPages": 5
  },
  "successfull": true,
  "errorMessage": null
}
```

Пример создания книги:

```json
{
  "name": "Новая книга",
  "author": "Автор",
  "description": "Описание книги",
  "price": 19.99,
  "categoryId": 1
}
```

## 7. Запуск

### 7.1. Предварительные требования

- Visual Studio 2026 с workload «ASP.NET и веб-разработка»;
- .NET 10 SDK;
- Docker Desktop;
- глобальные инструменты `dotnet-ef` и `dotnet-aspnet-codegenerator`.

Если инструменты не найдены, установить:

```powershell
dotnet tool install --global dotnet-ef
dotnet tool install --global dotnet-aspnet-codegenerator
```

После установки может потребоваться перезапустить терминал или Visual Studio, чтобы обновился `PATH`. Инструменты устанавливаются в `%USERPROFILE%\.dotnet\tools`.

### 7.2. Запуск базы данных

Запустить Docker Desktop, затем:

```powershell
cd WEB_453502_ARESHCHANKA.API
docker compose --env-file postgres.env up -d
```

Проверить:

```powershell
docker ps
```

Если файла `postgres.env` нет, его нужно создать в папке API:

```text
POSTGRES_USER=admin
POSTGRES_PASSWORD=<пароль>
POSTGRES_DB=MenuDb
PGADMIN_DEFAULT_EMAIL=<email>
PGADMIN_DEFAULT_PASSWORD=<пароль>
```

Файл `postgres.env` добавлен в `.gitignore`, потому что содержит учётные данные. Значения должны совпадать со строкой подключения в `appsettings.json` API.

### 7.3. Применение миграций

Из папки решения:

```powershell
dotnet ef database update --project WEB_453502_ARESHCHANKA.API --startup-project WEB_453502_ARESHCHANKA.API
```

В Visual Studio можно использовать Package Manager Console:

```powershell
Update-Database -Project WEB_453502_ARESHCHANKA.API -StartupProject WEB_453502_ARESHCHANKA.API
```

При первом запуске API метод `SeedData` сам применит миграции и заполнит базу, если она пуста. Отдельная команда нужна, если требуется создать базу до запуска приложения.

### 7.4. Запуск проектов

В решении уже настроен запуск двух проектов одновременно (файл `WEB_453502_ARESHCHANKA.slnLaunch.user`). В Visual Studio достаточно нажать F5.

При запуске из консоли открыть два терминала:

```powershell
dotnet run --project WEB_453502_ARESHCHANKA.API --launch-profile https
```

```powershell
dotnet run --project WEB_453502_ARESHCHANKA.UI --launch-profile https
```

Адреса:

- UI — `https://localhost:7001`;
- API — `https://localhost:7002`;
- pgAdmin — `http://localhost:5454`.

### 7.5. Проверка в pgAdmin

1. Открыть `http://localhost:5454`.
2. Войти с данными из `postgres.env`.
3. Добавить сервер:
   - Name — любое, например `MenuDb`;
   - Host — `postgres`;
   - Port — `5432`;
   - Maintenance database — `MenuDb`;
   - Username — `admin`;
   - Password — из `postgres.env`.
4. В базе `MenuDb` должны быть таблицы `Books`, `Categories`, `__EFMigrationsHistory`.
5. В `Categories` — 7 строк, в `Books` — 14 строк.

## 8. Проверка работы

### 8.1. Браузер

- `https://localhost:7002/api/categories` — JSON-массив категорий;
- `https://localhost:7002/api/books` — первые 3 книги и `totalPages: 5`;
- `https://localhost:7002/api/books?pageNo=2` — вторая страница;
- `https://localhost:7002/api/books/fantasy` — книги категории «Фантастика»;
- `https://localhost:7002/Images/1984.jpg` — изображение;
- `https://localhost:7001/Catalog` — каталог с картинками, фильтром и пагинацией.

### 8.2. Postman или Insomnia

Создание книги:

```http
POST https://localhost:7002/api/books
Content-Type: application/json

{
  "name": "Тестовая книга",
  "author": "Тестовый автор",
  "description": "Проверка валидации",
  "price": 19.99,
  "categoryId": 1
}
```

Ожидаемый ответ — `201 Created`.

Невалидные данные:

```json
{
  "name": "",
  "author": "Автор",
  "description": "Описание",
  "price": 0,
  "categoryId": 0
}
```

Ожидаемый ответ — `400 Bad Request` со списком сообщений:

- имя обязательно;
- цена должна быть больше 0;
- категория должна быть больше 0.

Обновление:

```http
PUT https://localhost:7002/api/books/1
Content-Type: application/json

{
  "id": 1,
  "name": "1984",
  "author": "Джордж Оруэлл",
  "description": "Обновлённое описание",
  "price": 17.99,
  "categoryId": 1
}
```

Удаление:

```http
DELETE https://localhost:7002/api/books/15
```

### 8.3. Ограничение размера страницы

Запрос:

```text
GET https://localhost:7002/api/books?pageSize=100
```

Фактически вернёт не более 20 записей, потому что `pageSize` ограничивается в обработчике.

### 8.4. Проверка вертикальных срезов

- `GET /api/books` обрабатывается `Features/GetAllBooks.cs`;
- `POST /api/books` обрабатывается `Features/AddNewBook.cs`;
- регистрация выполняется через `app.MapIEndpoints()`;
- валидация выполняется FluentValidation до сохранения.

## 9. Принятые решения и отличия от методички

### 9.1. Противоречие в примерах пагинации

В методичке пример клиента формирует адрес вида `page{pageNo}`, а пример серверного endpoint-а принимает `pageNo` из строки запроса. Эти примеры несовместимы. В проекте выбран единый вариант, явно разрешённый заданием:

```text
GET /api/books/{category?}?pageNo=1&pageSize=3
```

Категория передаётся сегментом маршрута, номер и размер страницы — query-параметрами. Это соответствует тексту задания: «Номер страницы и размер страницы могут передаваться в строке запроса. Имя категории может передаваться как сегмент маршрута».

### 9.2. MediatR и вертикальные срезы

Пункт 3.10 требует MediatR, а пункт 3.13.5 говорит не использовать Mediator для списка и добавлять функцию в вертикальный срез. Пункт 3.13.7 требует удалить ранее созданные endpoint-ы списка и добавления.

Итоговое решение:

- активный `GET /api/books` реализован вертикальным срезом `GetAllBooks`;
- активный `POST /api/books` реализован вертикальным срезом `AddNewBook`;
- файл `Use-Cases/GetListOfBooks.cs` и регистрация MediatR оставлены как реализация обязательного пункта 3.10, но endpoint для него не регистрируется;
- в README явно описано, почему в финальном приложении маршрут списка один.

Такой вариант сохраняет обе реализации в проекте и не создаёт конфликт двух маршрутов на `/api/books`.

### 9.3. Категории и ResponseData

Контроллер категорий возвращает обычный массив, как в шаблоне скаффолдинга. Обёртка `ResponseData` для категорий не требуется заданием. UI-сервис сам оборачивает массив в `ResponseData<List<Category>>`, чтобы сохранить контракт `ICategoryService` из лабораторной работы №3.

### 9.4. Навигационные свойства и JSON

Список книг возвращается без загруженного `Category`. Это сделано осознанно:

- фильтрация по категории выполняется SQL-соединением;
- UI не использует вложенную категорию;
- ответ не содержит циклическую структуру `Book → Category → Books → ...`, которая может вызвать ошибку сериализации.

### 9.5. WithOpenApi

В .NET 10 метод `WithOpenApi()` помечен устаревшим. OpenAPI-документ формируется через `AddOpenApi()` и `MapOpenApi()`, поэтому вызовы `WithOpenApi()` в проекте не используются. Это позволяет собирать проект без предупреждений об устаревшем API.

### 9.6. Ошибка в примере AddNewProduct

В примере методички объект создаётся, но не добавляется в `DbSet` перед `SaveChangesAsync`. В проекте добавлен вызов `db.Books.Add(book)`, иначе запись не сохраняется.

### 9.7. Пароль в appsettings.json

По условию лабораторной строка подключения хранится в `appsettings.json` API. Пароль соответствует `postgres.env`. Для учебного локального проекта это допустимо. При публикации проекта в открытый репозиторий строку подключения следует вынести в переменные окружения или пользовательские секреты.

### 9.8. Служебные комментарии в миграциях

Файлы миграций созданы генератором EF Core. В них остаются стандартные служебные пометки `// <auto-generated />` и `/// <inheritdoc />`. Это часть шаблона генератора, а не авторские пояснения. В коде, написанном вручную, комментариев нет.

### 9.9. Метод расширения для IEndpoint

В методичке приведён пример с extension-блоком C# 14:

```csharp
extension(WebApplication app)
{
    public void MapIEndpoints()
    {
    }
}
```

В проекте использован классический метод расширения:

```csharp
public static void MapIEndpoints(this WebApplication app)
```

Оба варианта дают одинаковый результат. Классический синтаксис выбран как более совместимый и привычный для существующего кода решения.

## 10. Ответы на контрольные вопросы

**1. Чем контроллер API отличается от обычного контроллера?**

Контроллер API помечается `[ApiController]`, использует атрибутную маршрутизацию, возвращает данные (JSON), а не представления, и автоматически обрабатывает ошибки валидации модели. Обычный MVC-контроллер возвращает `ViewResult` и участвует в маршруте `{controller}/{action}/{id?}`.

**2. Как осуществляется выбор метода контроллера API при обработке HTTP-запроса?**

По HTTP-методу и шаблону маршрута. Атрибуты `[HttpGet]`, `[HttpPost]`, `[HttpPut]`, `[HttpDelete]` ограничивают метод; маршрут и ограничения параметров (`{id:int}`) определяют, какой action подходит. Дополнительно учитываются параметры запроса.

**3. Где в запросе и в каком виде передаются данные в контроллер API?**

- В сегменте маршрута — идентификаторы и категория (`/api/books/1`, `/api/books/fantasy`);
- в строке запроса — пагинация (`?pageNo=2&pageSize=3`);
- в теле запроса — JSON для `POST` и `PUT`;
- в заголовках — `Content-Type`, токены авторизации и другие метаданные.

**4. Как в коде получить Scoped-сервис?**

Внутри HTTP-запроса — через конструктор или параметр метода. Вне запроса — создать scope:

```csharp
using var scope = app.Services.CreateScope();
var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
```

**5. Что могут возвращать методы контроллера API?**

`ActionResult<T>`, `IActionResult`, конкретный тип (`Book`, `List<Book>`), `IResult`/`TypedResults` в Minimal API, а также коды `NotFound()`, `BadRequest()`, `NoContent()` и другие результаты.

**6. Что такое Minimal API?**

Способ описания HTTP-endpoint-ов без контроллеров: маршрут и обработчик задаются через `MapGet`, `MapPost`, `MapPut`, `MapDelete`. Поддерживает DI, привязку параметров и возврат типизированных результатов.

**7. Как зарегистрировать конечную точку для Minimal API?**

```csharp
app.MapGet("/api/books", Handler);
```

**8. Как зарегистрировать группу конечных точек для Minimal API?**

```csharp
var group = app.MapGroup("/api/books");
group.MapGet("/", GetList);
group.MapPost("/", Create);
```

## 11. Возможные проблемы

### Docker не запущен

Симптом: `docker ps` завершается ошибкой подключения к демону.

Решение: запустить Docker Desktop и дождаться, пока он перейдёт в состояние Running.

### Порт 5432 занят

Симптом: контейнер `postgres` не стартует.

Решение: остановить локальный PostgreSQL или изменить проброс порта в `compose.yaml` и строку подключения.

### `dotnet ef` не найден

Симптом: `Could not execute because the specified command or file was not found`.

Решение: установить инструмент глобально и перезапустить терминал:

```powershell
dotnet tool install --global dotnet-ef
```

### Ошибка HTTPS-сертификата

Симптом: UI не может обратиться к API по HTTPS.

Решение:

```powershell
dotnet dev-certs https --trust
```

### UI показывает «Книги не найдены»

Причины:

- API не запущен;
- неверный адрес в `UriData:ApiUri`;
- не применены миграции;
- API вернул ошибку.

Проверить API напрямую: `https://localhost:7002/api/books`. При ошибке UI возвращает пустой `ListModel`, поэтому отображается сообщение «Книги не найдены».

### База пустая после запуска

Проверить, что API запускался хотя бы один раз: заполнение выполняется в `DbInitializer.SeedData`. Если категории уже существуют, повторное заполнение не выполняется.

## 12. Состав изменений

### API

- `Data/AppDbContext.cs` — контекст базы данных;
- `Data/DbInitializer.cs` — миграции и начальные данные;
- `Controllers/CategoriesController.cs` — REST-контроллер категорий;
- `EndPoints/BookEndpoints.cs` — CRUD книг, кроме списка и создания;
- `Use-Cases/GetListOfBooks.cs` — MediatR-запрос и обработчик;
- `Features/GetAllBooks.cs` — вертикальный срез списка;
- `Features/AddNewBook.cs` — вертикальный срез добавления и валидатор;
- `Abstractions/IEndpoint.cs` — контракт endpoint-а;
- `Extensions/MapIEndpointsExtensions.cs` — регистрация endpoint-ов через рефлексию;
- `Migrations/` — начальная миграция;
- `Program.cs` — регистрация сервисов, middleware и endpoint-ов;
- `appsettings.json` — строка подключения и адрес API;
- `compose.yaml`, `postgres.env` — PostgreSQL и pgAdmin;
- `wwwroot/Images` — изображения книг;
- `WEB_453502_ARESHCHANKA.API.http` — примеры запросов.

### UI

- `Models/UriData.cs` — адрес API;
- `Services/BookService/ApiBookService.cs` — клиент книг;
- `Services/CategoryService/ApiCategoryService.cs` — клиент категорий;
- `Extensions/HostingExtensions.cs` — регистрация типизированных `HttpClient`;
- `Program.cs` — чтение `UriData`;
- `appsettings.json` — адрес API;
- `Views/Book/_BookCardPartial.cshtml` — существующая резервная картинка.

### Domain

Проект `Domain` не изменялся: сущности и модели `ResponseData<T>`, `ListModel<T>` уже были созданы в предыдущих лабораторных работах.

## 13. Лабораторная работа №5. Razor Pages. Передача файлов

### 13.1. Цель работы

Познакомиться со сценарием построения веб-приложения на Razor Pages, создать страницы администратора в области `Admin`, научиться передавать файлы из браузера в MVC-приложение и из MVC-приложения в REST API.

### 13.2. Что реализовано

- область `Admin` с Razor Pages для CRUD книг;
- страницы `Index`, `Create`, `Edit`, `Details`, `Delete`;
- пагинация административного списка по 3 книги;
- вывод изображений в административном списке и на страницах просмотра/удаления;
- загрузка изображения при создании книги;
- замена изображения при редактировании;
- удаление изображения при удалении книги;
- сохранение файлов в `WEB_453502_ARESHCHANKA.API/wwwroot/Images`;
- случайные имена файлов;
- проверка, что загружается именно изображение;
- передача файла из UI в API через `multipart/form-data`;
- API use-case `SaveImage` и use-case `DeleteImage`;
- автоматическая регистрация Razor Pages через `AddRazorPages()` и `MapRazorPages()`;
- удаление временного `TempDbContext` и временных пакетов после скаффолдинга.

### 13.3. Теория: Razor Pages

Razor Pages — способ организации веб-приложения, при котором страница и её логика находятся рядом:

```text
Areas/Admin/Pages/Books/Edit.cshtml
Areas/Admin/Pages/Books/Edit.cshtml.cs
```

Файл `.cshtml` содержит разметку, а `.cshtml.cs` — модель страницы.

Основные элементы:

- `@page` — делает `.cshtml` самостоятельной страницей и включает маршрутизацию;
- класс, наследующий `PageModel`, — модель страницы;
- `OnGet()` / `OnGetAsync()` — обработчик GET-запроса;
- `OnPost()` / `OnPostAsync()` — обработчик POST-запроса;
- `[BindProperty]` — привязка данных формы к свойству модели;
- `asp-page`, `asp-route-id`, `asp-for` — тег-хелперы Razor.

Маршрут страницы определяется её расположением:

| Файл | URL |
|---|---|
| `Pages/Index.cshtml` | `/` |
| `Pages/Books/Index.cshtml` | `/Books` |
| `Areas/Admin/Pages/Index.cshtml` | `/Admin` |
| `Areas/Admin/Pages/Books/Index.cshtml` | `/Admin/Books` |
| `Areas/Admin/Pages/Books/Edit.cshtml` | `/Admin/Books/Edit/{id}` |

Дополнительный сегмент маршрута задаётся директивой:

```cshtml
@page "{id:int}"
```

Тогда страница ожидает обязательный целочисленный `id`.

#### Отличие Razor Pages от MVC

В MVC запрос обрабатывает контроллер, который выбирает действие и возвращает представление. В Razor Pages запрос обрабатывает сама страница через свою модель. Razor Pages удобнее для страничных сценариев: форма, список, карточка, редактирование. MVC удобнее для больших наборов контроллеров и API-подобных сценариев.

В проекте используются оба подхода:

- MVC-контроллер `BookController` — каталог;
- Razor Pages — административные страницы;
- Minimal API — REST-точки книг.

### 13.4. Теория: передача файлов

Чтобы браузер мог передать файл, форма должна иметь атрибут:

```html
<form method="post" enctype="multipart/form-data">
```

Без `multipart/form-data` браузер передаст только имя файла, а не его содержимое.

На сервере файл представляется объектом `IFormFile`. Основные свойства:

- `FileName` — исходное имя;
- `Length` — размер;
- `ContentType` — MIME-тип;
- `OpenReadStream()` — поток для чтения;
- `CopyToAsync()` — копирование в другой поток.

Файл сохраняется в папку, путь к которой получается через:

```csharp
IWebHostEnvironment env
env.WebRootPath
```

`WebRootPath` указывает на папку `wwwroot`. В проекте файлы сохраняются в `wwwroot/Images`.

Для раздачи сохранённых файлов клиенту используется middleware статических файлов:

```csharp
app.UseStaticFiles();
```

В .NET 9+ также существует `MapStaticAssets()`. В API уже используется `UseStaticFiles()`.

Middlewares статических файлов работает через `IFileProvider`. `IWebHostEnvironment.WebRootFileProvider` — это файловый провайдер папки `wwwroot`. Провайдер абстрагирует физическую файловую систему: файлы могут храниться на диске, в сборке или в другом источнике.

Для формирования абсолютного URL сохранённого изображения используется `IHttpContextAccessor`:

```csharp
httpContextAccessor.HttpContext.Request.Scheme
httpContextAccessor.HttpContext.Request.Host
```

Это позволяет вернуть клиенту адрес вида:

```text
https://localhost:7002/Images/<случайное-имя>.jpg
```

### 13.5. API: use-case SaveImage

Файл `Use-Cases/SaveImage.cs` содержит:

```csharp
public sealed record SaveImage(IFormFile File) : IRequest<string>;
```

Обработчик получает:

- `IWebHostEnvironment` — для `WebRootPath`;
- `IHttpContextAccessor` — для схемы и хоста.

Алгоритм:

1. Проверить, что файл является изображением.
2. Получить путь `wwwroot/Images`.
3. Создать папку, если её нет.
4. Сформировать имя `Guid.NewGuid():N` + исходное расширение.
5. Скопировать поток файла в новый файл.
6. Вернуть абсолютный URL.

Случайное имя исключает конфликт файлов с одинаковыми исходными именами.

`IHttpContextAccessor` зарегистрирован в API:

```csharp
builder.Services.AddHttpContextAccessor();
```

### 13.6. API: use-case DeleteImage

Файл `Use-Cases/DeleteImage.cs` принимает URL изображения и удаляет соответствующий файл.

Алгоритм:

1. Если URL пустой — ничего не делать.
2. Получить путь URL.
3. Проверить, что путь начинается с `/Images/`.
4. Извлечь имя файла через `Path.GetFileName`.
5. Удалить файл из `wwwroot/Images`, если он существует.

Проверка `/Images/` защищает от удаления посторонних файлов. `Path.GetFileName` не позволяет выйти за пределы папки через `..`.

### 13.7. API: создание книги с файлом

`Features/AddNewBook.cs` теперь принимает форму:

```csharp
[FromForm] string? book,
[FromForm] IFormFile? file
```

Поле `book` содержит JSON:

```json
{
  "name": "Новая книга",
  "author": "Автор",
  "description": "Описание",
  "price": 19.99,
  "categoryId": 1
}
```

Поле `file` содержит изображение.

Обработчик:

1. Проверяет наличие JSON.
2. Десериализует JSON в `RequestDTO` с `PropertyNameCaseInsensitive = true`.
3. Проверяет файл через `ImageFileValidator`.
4. Выполняет валидацию FluentValidation.
5. Проверяет существование категории.
6. Создаёт книгу.
7. Если файл передан — вызывает `SaveImage` и записывает URL в `Book.Image`.
8. Сохраняет книгу в БД.
9. Возвращает `201 Created`.

`ImageFileValidator` разрешает только:

- `.jpg`;
- `.jpeg`;
- `.png`;
- `.gif`;
- `.webp`.

Если передан другой файл, возвращается `400 Bad Request`.

MIME-тип берётся из `IFormFile.ContentType`. Если браузер его не передал, тип определяется по расширению.

Endpoint отключает antiforgery:

```csharp
.DisableAntiforgery()
```

Это нужно, потому что Minimal API принимает форму от внешнего клиента, а не Razor-страницы с antiforgery-токеном.

### 13.8. API: редактирование и удаление книги

Группа книг:

```csharp
var group = routes.MapGroup("/api/books")
    .WithTags(nameof(Book))
    .DisableAntiforgery();
```

`PUT /api/books/{id}` принимает:

- `book` — JSON с новыми данными;
- `file` — необязательное новое изображение.

Алгоритм обновления:

1. Проверить JSON и файл.
2. Проверить имя, автора, цену и категорию.
3. Найти существующую книгу.
4. Запомнить старый URL изображения.
5. Если передан новый файл — сохранить его и записать новый URL.
6. Обновить остальные поля.
7. Сохранить изменения в БД.
8. Если изображение заменялось — удалить старый файл.

Старый файл удаляется только после успешного `SaveChangesAsync`. Если сохранение в БД не удалось, старое изображение остаётся.

`DELETE /api/books/{id}`:

1. Находит книгу.
2. Запоминает URL изображения.
3. Удаляет запись из БД.
4. Удаляет файл изображения.

### 13.9. UI: ApiBookService и multipart

`ApiBookService.CreateBookAsync` и `UpdateBookAsync` теперь формируют `MultipartFormDataContent`:

```csharp
var content = new MultipartFormDataContent();

if (formFile is not null)
{
    var streamContent = new StreamContent(formFile.OpenReadStream());
    content.Add(streamContent, "file", formFile.FileName);
}

var data = new StringContent(
    JsonSerializer.Serialize(book, _serializerOptions),
    Encoding.UTF8,
    "application/json");

content.Add(data, "book");
```

Имена частей совпадают с параметрами API:

- `book`;
- `file`.

`DeleteBookAsync` остаётся обычным `DELETE`-запросом. Файл изображения удаляет API.

### 13.10. UI: временный контекст и скаффолдинг

Для генерации страниц использовался `TempDbContext`:

```csharp
public class TempDbContext : DbContext
{
    public DbSet<Book> Books { get; set; }
    public DbSet<Category> Categories { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        optionsBuilder.UseSqlite("Data Source=temp.db");
    }
}
```

Временно устанавливались пакеты:

- `Microsoft.EntityFrameworkCore.Sqlite`;
- `Microsoft.EntityFrameworkCore.Design`;
- `Microsoft.EntityFrameworkCore.SqlServer`;
- `Microsoft.EntityFrameworkCore.Tools`;
- `Microsoft.VisualStudio.Web.CodeGeneration.Design`.

Генерация страниц:

```powershell
dotnet aspnet-codegenerator razorpage -m Book -dc TempDbContext -udl -outDir Areas/Admin/Pages/Books --referenceScriptLibraries
```

После генерации:

- модели страниц переписаны на `IBookService` и `ICategoryService`;
- `TempDbContext` удалён;
- временные пакеты удалены из UI;
- в проекте остались только страницы и сервисные вызовы.

Это соответствует требованию методички: контекст нужен только для скаффолдинга, а итоговые страницы работают через сервисы.

### 13.11. UI: страницы администратора

Структура:

```text
Areas/Admin/Pages/
  Index.cshtml
  _ViewImports.cshtml
  _ViewStart.cshtml
  Books/
    Index.cshtml + .cs
    Create.cshtml + .cs
    Edit.cshtml + .cs
    Details.cshtml + .cs
    Delete.cshtml + .cs
```

#### Index

- таблица книг;
- изображение каждой книги;
- название, автор, цена, категория;
- иконки Bootstrap:
  - `bi-eye` — просмотр;
  - `bi-pencil-square` — редактирование;
  - `bi-trash` — удаление;
- кнопка `bi-plus-lg` — добавление;
- пагинация по 3 книги;
- стрелки `bi-chevron-left` / `bi-chevron-right`.

Категории загружаются через `ICategoryService`, чтобы показывать название, а не числовой `CategoryId`.

#### Create

- поля названия, автора, описания, цены;
- выбор категории;
- файл изображения:

```cshtml
<input asp-for="Image" type="file" accept="image/*" class="form-control" />
```

- форма:

```cshtml
<form method="post" enctype="multipart/form-data">
```

- при успехе — переход на `Index`;
- при ошибке API — сообщение в `ModelState`.

#### Edit

- те же поля;
- `@page "{id:int}"`;
- скрытое поле `Book.Id`;
- поле `Image` для нового изображения;
- если файл не выбран, API сохраняет старое изображение;
- если файл выбран, API заменяет изображение и удаляет старый файл.

Необязательный пункт 4.5.1 (показ текущего изображения на странице редактирования) по решению не выполнялся.

#### Details

- изображение книги;
- название, автор, описание, цена, категория;
- переход к редактированию.

#### Delete

- предупреждение об удалении книги и изображения;
- изображение и данные книги;
- подтверждение удаления;
- после удаления — возврат к списку.

#### Область Admin

`Areas/Admin/Pages/Index.cshtml` — простая страница входа в администрирование со ссылкой на управление книгами. Она нужна, потому что существующая ссылка меню ведёт на `/Admin/Index`.

`_ViewImports.cshtml` и `_ViewStart.cshtml` скопированы из `Views` и дополнены пространством имён страниц и доменными моделями.

В `Program.cs` UI добавлены:

```csharp
builder.Services.AddRazorPages();
app.MapRazorPages();
```

### 13.12. Запуск и проверка

1. Запустить Docker Desktop и контейнеры:

```powershell
cd WEB_453502_ARESHCHANKA.API
docker compose --env-file postgres.env up -d
```

2. Запустить API и UI (или нажать F5 в Visual Studio, где настроен запуск обоих проектов).

3. Открыть:

- `https://localhost:7001/Admin` — страница администрирования;
- `https://localhost:7001/Admin/Books` — список книг;
- `https://localhost:7001/Admin/Books/Create` — создание;
- `https://localhost:7001/Admin/Books/Edit/1` — редактирование;
- `https://localhost:7001/Admin/Books/Details/1` — просмотр;
- `https://localhost:7001/Admin/Books/Delete/1` — удаление.

4. Создать книгу с изображением. Проверить:

- книга появилась в списке;
- изображение отображается;
- файл появился в `WEB_453502_ARESHCHANKA.API/wwwroot/Images`;
- имя файла случайное.

5. Отредактировать книгу, выбрать новое изображение. Проверить:

- новое изображение отображается;
- старый файл удалён из `wwwroot/Images`;
- новый файл существует.

6. Отредактировать книгу без выбора файла. Проверить, что изображение не изменилось.

7. Удалить книгу. Проверить, что запись и файл изображения удалены.

8. Попробовать загрузить файл с расширением `.txt`. Ожидается `400 Bad Request`.

9. Проверить пагинацию: на каждой странице административного списка по 3 книги.

10. Проверить каталог UI: `https://localhost:7001/Catalog` продолжает работать, фильтр и пагинация не сломаны.

#### Проверка API через curl

Создание книги с изображением:

```powershell
curl.exe -F "book=<book.json" -F "file=@cover.jpg;type=image/jpeg" https://localhost:7002/api/books
```

Где `book.json`:

```json
{
  "name": "Тестовая книга",
  "author": "Автор",
  "description": "Описание",
  "price": 19.99,
  "categoryId": 1
}
```

Обновление с новым изображением:

```powershell
curl.exe -X PUT -F "book=<book.json" -F "file=@new-cover.jpg;type=image/jpeg" https://localhost:7002/api/books/15
```

Обновление без изображения:

```powershell
curl.exe -X PUT -F "book=<book.json" https://localhost:7002/api/books/15
```

Удаление:

```powershell
curl.exe -X DELETE https://localhost:7002/api/books/15
```

### 13.13. Принятые решения

- Административный список показывает по 3 книги на страницу. Это соответствует `ItemsPerPage` из конфигурации UI и не требует изменения интерфейса `IBookService`.
- Необязательный пункт 4.5.1 не выполнялся: текущее изображение на странице редактирования не выводится.
- Загружаются только изображения с расширениями `.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`.
- Старый файл удаляется после успешного сохранения нового изображения в БД.
- При редактировании без файла изображение сохраняется.
- `MimeType` заполняется из `ContentType`; если браузер его не передал — по расширению.
- Для MediatR выбрана версия 12.4.1 — бесплатная для учебного использования, без предупреждения о лицензии.
- Временный `TempDbContext` и пакеты для скаффолдинга удалены из итогового проекта.
- Аутентификация и авторизация административных страниц реализована в лабораторной работе №6 (раздел 14).
- Ошибки обновления и удаления в `ApiBookService` логируются; интерфейс `IBookService` из ЛР3 возвращает `Task`, поэтому страница Edit не может показать ответ API. Создание возвращает `ResponseData<Book>`, и его ошибка выводится на странице.
- Все изображения, загруженные через админку, сохраняются в API, а не в UI.

### 13.14. Ответы на контрольные вопросы ЛР №5

**1. Чем сценарий Razor Pages отличается от MVC?**

В MVC запрос обрабатывает контроллер, который выбирает действие и возвращает представление. В Razor Pages запрос обрабатывает страница через свою `PageModel`; разметка и обработчики `OnGet`/`OnPost` находятся рядом. Razor Pages лучше подходит для страничных сценариев, MVC — для сложной маршрутизации и большого количества контроллеров.

**2. Что такое модель страницы Razor?**

Класс, наследующий `PageModel`. Он содержит свойства для данных страницы и обработчики `OnGet`, `OnPost` и другие. Файл модели — `.cshtml.cs`.

**3. Как обрабатываются запросы к страницам Razor?**

Маршрутизация сопоставляет URL с `.cshtml`-страницей. В зависимости от HTTP-метода вызывается `OnGet`, `OnPost` или именованный обработчик. Данные формы привязываются к свойствам модели.

**4. Как в разметке страницы Razor получить доступ к свойствам модели страницы?**

Через `@Model`:

```cshtml
@Model.Book.Name
```

или через тег-хелперы:

```cshtml
<input asp-for="Book.Name" />
```

**5. Как привязать данные формы к модели страницы?**

Свойство помечается `[BindProperty]`, а в разметке используется `asp-for`. Имена полей формы должны совпадать с именами свойств. Для GET-привязки используется `[BindProperty(SupportsGet = true)]`.

**6. Для чего используется директива `@page`?**

Она превращает `.cshtml`-файл в Razor Page и включает для него маршрутизацию. Без `@page` файл является представлением или частичным представлением.

**7. Какой URL будет у страницы Register на рисунке?**

Если страница находится в `Pages/Register.cshtml`, URL — `/Register`. Если она в `Areas/Admin/Pages/Register.cshtml`, URL — `/Admin/Register`. Если задан шаблон `@page "{id:int}"`, URL будет `/Register/{id}`.

**8. Чем отличается адрес страницы `/index` от `./index`?**

`/index` — абсолютный путь от корня сайта. `./index` — относительный путь от текущего каталога/страницы. В Razor Pages для ссылок на страницы обычно используются `asp-page` и `asp-route-*`, чтобы не зависеть от текущего URL.

**9. Как указать дополнительный сегмент маршрута к странице?**

Директивой:

```cshtml
@page "{id:int}"
```

и параметром обработчика:

```csharp
public IActionResult OnGet(int id)
```

Ссылка:

```cshtml
<a asp-page="./Edit" asp-route-id="@item.Id">Редактировать</a>
```

**10. Какой Middleware используется для передачи статического контента клиенту?**

`UseStaticFiles()` (в новых версиях также `MapStaticAssets()`).

**11. Какой интерфейс реализует объект, полученный сервером при передаче файла?**

`IFormFile`. В форме может быть несколько файлов — тогда используется `IFormFileCollection` или `Request.Form.Files`.

**12. Что такое поставщики файлов (FileProvider)?**

Абстракция доступа к файлам для статических файлов. Позволяет получать файлы из физической папки, сборки или составного источника. Примеры: `PhysicalFileProvider`, `ManifestEmbeddedFileProvider`, `CompositeFileProvider`.

**13. Как получить путь к папке `wwwroot`?**

Через `IWebHostEnvironment.WebRootPath`:

```csharp
var webRoot = env.WebRootPath;
```

Либо через `env.WebRootFileProvider` для работы с файловым провайдером.

**14. Форма передает файл. В каком виде этот файл будет представлен на сервере?**

В виде `IFormFile` с именем, размером, MIME-типом и потоком. Файл доступен через `Request.Form.Files` или параметр действия/страницы.

**15. Какой атрибут нужно установить в теге `<form>`, чтобы можно было передавать файлы?**

```html
enctype="multipart/form-data"
```

### 13.15. Состав изменений ЛР №5

#### API

- `Use-Cases/SaveImage.cs` — сохранение изображения;
- `Use-Cases/DeleteImage.cs` — удаление изображения;
- `Services/ImageFileValidator.cs` — проверка расширения и MIME-типа;
- `Features/AddNewBook.cs` — приём multipart-формы, сохранение файла;
- `EndPoints/BookEndpoints.cs` — multipart-обновление, удаление старого изображения;
- `Program.cs` — `AddHttpContextAccessor()`;
- `WEB_453502_ARESHCHANKA.API.http` — примеры multipart-запросов.

#### UI

- `Areas/Admin/Pages/Index.cshtml` — страница администрирования;
- `Areas/Admin/Pages/_ViewImports.cshtml`, `_ViewStart.cshtml`;
- `Areas/Admin/Pages/Books/Index.cshtml` и `.cs`;
- `Areas/Admin/Pages/Books/Create.cshtml` и `.cs`;
- `Areas/Admin/Pages/Books/Edit.cshtml` и `.cs`;
- `Areas/Admin/Pages/Books/Details.cshtml` и `.cs`;
- `Areas/Admin/Pages/Books/Delete.cshtml` и `.cs`;
- `Pages/_ValidationScriptsPartial.cshtml` — частичное представление для клиентской валидации;
- `Services/BookService/ApiBookService.cs` — multipart-запросы;
- `Program.cs` — `AddRazorPages()` и `MapRazorPages()`;
- `Views/Shared/_UserInfoPartial.cshtml` — исправлен относительный путь к аватару, из-за которого в области Admin возникала ошибка 404.

#### Удалено после скаффолдинга

- `Data/TempDbContext.cs`;
- временные пакеты EF Core/SQLite/SQL Server/CodeGeneration из UI.

## 14. Лабораторная работа №6. Аутентификация и авторизация

### 14.1. Цель работы

Познакомиться с механизмами аутентификации и авторизации в ASP.NET Core, подключить внешний сервер аутентификации Keycloak, защитить REST API с помощью JWT, ограничить доступ к административным Razor Pages и реализовать регистрацию пользователей с аватаром.

### 14.2. Что реализовано

- Keycloak запущен в Docker и использует отдельную базу `keycloak` в PostgreSQL.
- Создан Realm `Areshchanka`.
- Создан клиент `AreshchankaUiClient` с Client Authentication и Client Secret.
- Настроены redirect URI для входа и выхода.
- Создана роль `POWER-USER`.
- Созданы мапперы:
  - `avatar` — атрибут пользователя в JWT;
  - `role` — роли Realm в JWT.
- Созданы тестовые пользователи:
  - `admin@example.com` с ролью `POWER-USER`;
  - `user@example.com` без административной роли.
- API проверяет JWT через `Microsoft.AspNetCore.Authentication.JwtBearer`.
- Список книг доступен анонимно, остальные операции с книгами требуют роль `POWER-USER`.
- UI использует Cookie + OpenID Connect.
- Все Razor Pages административной области требуют роль `POWER-USER`.
- Реализованы вход, выход и страница `AccessDenied`.
- Меню пользователя показывает разные элементы для гостя и авторизованного пользователя.
- Реализована регистрация через Keycloak Admin API.
- Аватар пользователя сохраняется в `WEB_453502_ARESHCHANKA.UI/wwwroot/images` под случайным именем.
- URL аватара записывается в атрибут `avatar` пользователя Keycloak.
- `ApiBookService` передаёт access token пользователя в защищённые методы API.

### 14.3. Теория: аутентификация и авторизация

**Аутентификация** отвечает на вопрос «кто пользователь». Она проверяет учётные данные и создаёт объект `ClaimsPrincipal`.

**Авторизация** отвечает на вопрос «что пользователю разрешено». Она проверяет роли, claims и политики.

Основные понятия:

- **Claim** — утверждение о пользователе: имя, email, роль, аватар.
- **ClaimsIdentity** — набор claims одного способа аутентификации.
- **ClaimsPrincipal** — пользователь, содержащий одну или несколько identity.
- **JWT** — подписанный токен с claims в полезной нагрузке.
- **Bearer-токен** — токен, передаваемый в заголовке `Authorization: Bearer <token>`.
- **OAuth 2.0** — протокол выдачи токенов.
- **OpenID Connect** — надстройка над OAuth 2.0 для аутентификации и получения данных пользователя.
- **Identity Provider (IdP)** — сервер аутентификации, в работе это Keycloak.
- **Resource Server** — API, который проверяет токен и отдаёт защищённые данные.
- **Client** — приложение, запрашивающее токен, в работе это UI.

Схема взаимодействия:

```text
Браузер -> UI -> Keycloak: вход и получение токена
UI -> API: Authorization: Bearer <access_token>
API -> Keycloak: получение JWKS и метаданных
API -> UI: 200, 401 или 403
```

API проверяет:

- подпись токена по ключам JWKS;
- издателя (`iss`);
- аудиторию (`aud`);
- срок действия (`exp`);
- роль в claim `role`.

Если токен отсутствует или неверен — `401 Unauthorized`. Если токен верен, но роли недостаточно — `403 Forbidden`.

### 14.4. Keycloak в Docker

В `compose.yaml` добавлен сервис:

```yaml
keycloak:
  image: quay.io/keycloak/keycloak:26.0.4
  container_name: keycloak
  command: start-dev
  env_file:
    - postgres.env
  environment:
    KC_DB: postgres
    KC_DB_URL_HOST: postgres
    KC_DB_URL_PORT: 5432
    KC_DB_URL_DATABASE: keycloak
    KC_DB_USERNAME: ${POSTGRES_USER}
    KC_DB_PASSWORD: ${POSTGRES_PASSWORD}
    KEYCLOAK_ADMIN: ${KEYCLOAK_ADMIN}
    KEYCLOAK_ADMIN_PASSWORD: ${KEYCLOAK_ADMIN_PASSWORD}
    KC_HEALTH_ENABLED: true
  ports:
    - "8080:8080"
  networks:
    - postgres_network
  depends_on:
    - postgres
  restart: unless-stopped
```

В `postgres.env` добавлены:

```text
KEYCLOAK_ADMIN=admin
KEYCLOAK_ADMIN_PASSWORD=<пароль>
```

Пароль Keycloak-администратора совпадает с паролем PostgreSQL.

Keycloak использует отдельную базу `keycloak`. Если её нет, создать вручную:

```sql
CREATE DATABASE keycloak OWNER admin;
```

Запуск:

```powershell
cd WEB_453502_ARESHCHANKA.API
docker compose --env-file postgres.env up -d
```

Проверка:

```powershell
docker ps
```

Ожидаемые контейнеры:

- `postgres`;
- `pgadmin4`;
- `keycloak`.

Keycloak доступен по адресу `http://localhost:8080`.

Примечание: при изменении `postgres.env` Docker Compose может пересоздать контейнер `postgres`. Данные сохраняются в томе `postgres_data`, поэтому база `MenuDb` и данные книг не теряются.

Для сервисов `postgres`, `pgadmin` и `keycloak` задана политика:

```yaml
restart: unless-stopped
```

Благодаря ей после перезапуска Docker Desktop контейнеры поднимаются автоматически. Без такой политики PostgreSQL и pgAdmin остаются остановленными, а Keycloak не может подключиться к базе и не запускает страницу входа.

### 14.5. Настройка Realm и клиента

Настройка выполнена через Keycloak Admin REST API. Те же действия можно повторить вручную в веб-интерфейсе Keycloak.

Параметры:

| Параметр | Значение |
|---|---|
| Realm | `Areshchanka` |
| Client ID | `AreshchankaUiClient` |
| Client Secret | `AreshchankaUiSecret2026` |
| Тип клиента | Confidential |
| Standard Flow | включён |
| Implicit Flow | включён по условию лабораторной |
| Direct Access Grants | включён для проверки токена |
| Service Accounts | включены |
| Redirect URI | `https://localhost:7001/signin-oidc` |
| Post Logout Redirect URI | `https://localhost:7001/signout-callback-oidc` |
| Web Origin | `https://localhost:7001` |

Клиенту назначена роль `manage-users` клиента `realm-management`. Она нужна, чтобы приложение могло регистрировать пользователей через Admin API.

В Realm добавлена роль `POWER-USER`.

В User Profile:

- удалены поля `firstName` и `lastName`;
- добавлен необязательный атрибут `avatar`.

Добавлены мапперы клиента:

1. `avatar` — тип `User Attribute`:
   - User Attribute — `avatar`;
   - Token Claim Name — `avatar`;
   - добавляется в ID token, access token и UserInfo.
2. `role` — тип `User Realm Role`:
   - Token Claim Name — `role`;
   - Multivalued — включено;
   - добавляется в ID token, access token и UserInfo.

Созданы пользователи:

| Пользователь | Пароль | Роль |
|---|---|---|
| `admin@example.com` | `Admin123!` | `POWER-USER` |
| `user@example.com` | `User123!` | без административной роли |

Для входа используется email в качестве username.

Проверка токена администратора:

```powershell
$token = Invoke-RestMethod `
  -Uri 'http://localhost:8080/realms/Areshchanka/protocol/openid-connect/token' `
  -Method Post `
  -Body @{
    client_id='AreshchankaUiClient'
    client_secret='AreshchankaUiSecret2026'
    username='admin@example.com'
    password='Admin123!'
    grant_type='password'
    scope='openid'
  } `
  -ContentType 'application/x-www-form-urlencoded'
```

В payload токена должны быть:

- `preferred_username = admin@example.com`;
- `avatar = /images/default-profile-picture.png`;
- `role` содержит `POWER-USER`.

Токен клиента получается через `grant_type=client_credentials`.

### 14.6. Защита API

В API добавлен пакет:

```text
Microsoft.AspNetCore.Authentication.JwtBearer
```

В `appsettings.json` API:

```json
"AuthServer": {
  "Host": "http://localhost:8080",
  "Realm": "Areshchanka"
}
```

Класс `Models/AuthServerData.cs` описывает эти настройки.

Регистрация в `Program.cs`:

```csharp
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.MetadataAddress =
            $"{authServer.Host}/realms/{authServer.Realm}/.well-known/openid-configuration";
        options.Authority = $"{authServer.Host}/realms/{authServer.Realm}";
        options.Audience = "account";
        options.RequireHttpsMetadata = false;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            RoleClaimType = "role",
            NameClaimType = "preferred_username"
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("admin", policy => policy.RequireRole("POWER-USER"));
});
```

В конвейер добавлены:

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

Политика `admin` требует наличие роли `POWER-USER` в claim `role`.

Доступ к endpoint-ам книг:

| Endpoint | Доступ |
|---|---|
| `GET /api/books` | анонимно |
| `GET /api/books/{category}` | анонимно |
| `GET /api/books/{id}` | любой авторизованный пользователь |
| `POST /api/books` | только `POWER-USER` |
| `PUT /api/books/{id}` | только `POWER-USER` |
| `DELETE /api/books/{id}` | только `POWER-USER` |

Категории оставлены анонимными, как указано в задании: ограничение вводится для объектов, а не для категорий.

Проверка:

```text
GET /api/books без токена              -> 200
GET /api/books/1 без токена            -> 401
GET /api/books/1 с токеном user        -> 200
GET /api/books/1 с токеном admin       -> 200
GET /api/categories без токена         -> 200
```

### 14.7. Аутентификация UI через Keycloak

В UI добавлены пакеты:

```text
Microsoft.AspNetCore.Authentication.OpenIdConnect
Microsoft.AspNetCore.Authentication.JwtBearer
```

В `appsettings.json` UI:

```json
"Keycloak": {
  "Host": "http://localhost:8080",
  "Realm": "Areshchanka",
  "ClientId": "AreshchankaUiClient",
  "ClientSecret": "AreshchankaUiSecret2026"
}
```

Класс `HelperClasses/KeycloakData.cs` описывает настройки Keycloak. В методичке класс `internal`, но для использования в публичных конструкторах он сделан `public`, иначе возникает ошибка доступности.

В `Program.cs` зарегистрированы Cookie и OpenID Connect:

```csharp
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = "keycloak";
    })
    .AddCookie(options =>
    {
        options.AccessDeniedPath = "/Account/AccessDenied";
    })
    .AddOpenIdConnect("keycloak", options =>
    {
        options.Authority = $"{keycloakData.Host}/realms/{keycloakData.Realm}";
        options.MetadataAddress =
            $"{keycloakData.Host}/realms/{keycloakData.Realm}/.well-known/openid-configuration";
        options.ClientId = keycloakData.ClientId;
        options.ClientSecret = keycloakData.ClientSecret;
        options.ResponseType = "code";
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");
        options.SaveTokens = true;
        options.RequireHttpsMetadata = false;
        options.GetClaimsFromUserInfoEndpoint = true;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            RoleClaimType = "role",
            NameClaimType = "preferred_username"
        };
    });
```

Политика авторизации:

```csharp
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("admin", policy => policy.RequireRole("POWER-USER"));
});
```

Защита Razor Pages:

```csharp
app.MapRazorPages()
    .RequireAuthorization("admin");
```

При переходе на `/Admin` без входа ASP.NET Core перенаправляет браузер на страницу входа Keycloak.

`SaveTokens = true` сохраняет access token в cookie-сессии, чтобы затем передавать его в API.

`MapInboundClaims = false` сохраняет имена claims без преобразования: `preferred_username`, `avatar`, `role`.

### 14.8. Вход и выход

`AccountController` содержит:

- `Login` — вызывает `ChallengeAsync("keycloak")`;
- `Logout` — выполняет `SignOutAsync` для cookie и Keycloak;
- `AccessDenied` — страница отказа в доступе.

Вход:

```csharp
await HttpContext.ChallengeAsync(
    "keycloak",
    new AuthenticationProperties
    {
        RedirectUri = Url.Action("Index", "Home")
    });
```

Выход:

```csharp
await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
await HttpContext.SignOutAsync(
    "keycloak",
    new AuthenticationProperties
    {
        RedirectUri = Url.Action("Index", "Home")
    });
```

### 14.9. Меню пользователя

`Views/Shared/_UserInfoPartial.cshtml` проверяет:

```csharp
User.Identity?.IsAuthenticated
```

Если пользователь не вошёл:

- показываются «Войти» и «Зарегистрироваться»;
- корзина скрыта.

Если пользователь вошёл:

- показывается корзина;
- имя из claim `preferred_username`;
- аватар из claim `avatar`;
- кнопка `Logout`.

Если claim `avatar` отсутствует, используется `/images/default-profile-picture.png`.

### 14.10. Передача токена в API

Интерфейс:

```csharp
public interface ITokenAccessor
{
    Task SetAuthorizationHeaderAsync(HttpClient httpClient, bool isClient);
}
```

`KeycloakTokenAccessor`:

- для пользователя берёт access token из `HttpContext`:
  `await context.GetTokenAsync("keycloak", "access_token")`;
- для клиента запрашивает токен по `client_credentials`;
- устанавливает заголовок:
  `Authorization: Bearer <token>`.

Если пользователь не аутентифицирован, пользовательский токен не добавляется. Это позволяет анонимно загружать каталог, где список книг разрешён.

`ApiBookService` перед защищёнными запросами вызывает:

```csharp
await _tokenAccessor.SetAuthorizationHeaderAsync(_httpClient, false);
```

Это относится к:

- получению книги по Id;
- созданию;
- редактированию;
- удалению.

Список книг остаётся доступен анонимно, но если пользователь вошёл, токен также добавляется.

### 14.11. Регистрация пользователя

Модель:

```csharp
public class RegisterUserViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; }

    [Required]
    [Compare(nameof(Password))]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; }

    public IFormFile? Avatar { get; set; }
}
```

`AccountController.Register`:

1. Проверяет ModelState.
2. Получает токен клиента с ролью `manage-users`.
3. Сохраняет аватар через `IFileService`, если файл передан.
4. Формирует пользователя Keycloak:
   - `username` = email;
   - `email` = email;
   - `emailVerified = true`;
   - `attributes.avatar`;
   - `credentials` с паролем.
5. Отправляет `POST /admin/realms/Areshchanka/users`.
6. При успехе перенаправляет на главную страницу.

Сервис файлов:

```csharp
public interface IFileService
{
    Task<string> SaveFileAsync(IFormFile file);
}
```

`LocalFileService`:

- проверяет расширение изображения;
- создаёт папку `wwwroot/images`;
- формирует имя `Guid.NewGuid():N` + расширение;
- копирует файл;
- возвращает URL `/images/<имя>`.

Если аватар не передан, используется `/images/default-profile-picture.png`.

Важно: в UI используется `app.UseStaticFiles()`. Это необходимо, потому что `MapStaticAssets()` работает по манифесту, собранному при компиляции, и не раздаёт файлы, созданные во время работы приложения. Без `UseStaticFiles()` загруженные аватары могут быть недоступны.

### 14.12. Запуск и проверка

1. Запустить Docker Desktop.
2. Запустить контейнеры:

```powershell
cd WEB_453502_ARESHCHANKA.API
docker compose --env-file postgres.env up -d
```

3. Дождаться Keycloak: `http://localhost:8080`.
4. Запустить API и UI (F5 в Visual Studio или два `dotnet run`).
5. Открыть `https://localhost:7001/Catalog` — каталог доступен без входа.
6. Открыть `https://localhost:7001/Admin` — должен произойти переход на страницу входа Keycloak.
7. Войти как `admin@example.com` / `Admin123!` — доступ к административным страницам открыт.
8. Войти как `user@example.com` / `User123!` — административные страницы показывают «Доступ запрещён».
9. Открыть `https://localhost:7001/Account/Register`, зарегистрировать пользователя с аватаром.
10. Проверить в Keycloak:
    - пользователь появился в Realm;
    - у него заполнен атрибут `avatar`;
    - файл аватара лежит в `WEB_453502_ARESHCHANKA.UI/wwwroot/images`.
11. Войти новым пользователем, проверить имя и аватар в меню.
12. Выполнить выход и убедиться, что меню снова показывает «Войти» и «Зарегистрироваться».

Проверка API через PowerShell:

```powershell
$adminToken = (Invoke-RestMethod `
  -Uri 'http://localhost:8080/realms/Areshchanka/protocol/openid-connect/token' `
  -Method Post `
  -Body @{
    client_id='AreshchankaUiClient'
    client_secret='AreshchankaUiSecret2026'
    username='admin@example.com'
    password='Admin123!'
    grant_type='password'
    scope='openid'
  } `
  -ContentType 'application/x-www-form-urlencoded').access_token
```

Запрос без токена:

```powershell
curl.exe -i https://localhost:7002/api/books/1
```

Ожидается `401`.

Запрос с токеном:

```powershell
curl.exe -i -H "Authorization: Bearer $adminToken" https://localhost:7002/api/books/1
```

Ожидается `200`.

Проверка обычного пользователя:

```powershell
$userToken = (Invoke-RestMethod `
  -Uri 'http://localhost:8080/realms/Areshchanka/protocol/openid-connect/token' `
  -Method Post `
  -Body @{
    client_id='AreshchankaUiClient'
    client_secret='AreshchankaUiSecret2026'
    username='user@example.com'
    password='User123!'
    grant_type='password'
    scope='openid'
  } `
  -ContentType 'application/x-www-form-urlencoded').access_token

curl.exe -i -H "Authorization: Bearer $userToken" https://localhost:7002/api/books/1
```

Ожидается `403`.

### 14.13. Принятые решения

- Realm называется `Areshchanka`, клиент — `AreshchankaUiClient`.
- Используются тестовые пользователи `admin@example.com` и `user@example.com`.
- Клиент confidential, с Client Secret. Это соответствует включённой Client Authentication.
- Роль `POWER-USER` является ролью Realm, а не клиента.
- Для передачи роли используется маппер `User Realm Role` с claim `role`.
- Для аватара используется маппер `User Attribute` с claim `avatar`.
- В User Profile удалены `firstName` и `lastName`, добавлен `avatar`.
- Keycloak настроен автоматически через Admin REST API; ручные шаги описаны в разделе 14.5.
- API разрешает анонимно только список книг и категории. Получение книги по Id доступно любому авторизованному пользователю; изменение данных требуют `POWER-USER`.
- UI защищает Razor Pages политикой `admin`.
- Пользовательский токен берётся из cookie-сессии (`SaveTokens = true`).
- Для регистрации используется токен клиента с ролью `manage-users`.
- Аватары сохраняются в UI, а не в API: это требование ЛР №6.
- Для раздачи аватаров добавлен `UseStaticFiles()`, потому что `MapStaticAssets()` не видит файлы, созданные во время работы.
- Пароль администратора Keycloak хранится в `postgres.env`, Client Secret — в `appsettings.json` UI, как в методичке.
- Коммиты не создавались; комментарии в рукописном коде отсутствуют.

### 14.14. Ответы на контрольные вопросы ЛР №6

**1. Какой механизм аутентификации имеет встроенную поддержку в ASP.NET Core?**

Cookie Authentication, JWT Bearer, OpenID Connect, OAuth 2.0, WS-Federation, а также ASP.NET Core Identity. В проекте используются Cookie + OpenID Connect для UI и JWT Bearer для API.

**2. Что описывают классы ClaimsPrincipal и ClaimsIdentity?**

`ClaimsPrincipal` описывает пользователя и содержит одну или несколько identity. `ClaimsIdentity` содержит набор claims и тип аутентификации. Claim — отдельное утверждение: имя, роль, email, аватар.

**3. Как подключить Middleware аутентификации и авторизации?**

Зарегистрировать сервисы:

```csharp
builder.Services.AddAuthentication(...);
builder.Services.AddAuthorization(...);
```

и добавить в конвейер:

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

Порядок важен: аутентификация должна идти перед авторизацией.

**4. Приведите пример использования свойства HttpContext.User.**

```csharp
if (HttpContext.User.Identity?.IsAuthenticated == true)
{
    var name = HttpContext.User.Identity.Name;
}
```

или:

```csharp
if (User.IsInRole("POWER-USER"))
{
}
```

**5. Как в коде проверить, что пользователь прошёл аутентификацию?**

```csharp
User.Identity?.IsAuthenticated == true
```

**6. Как получить значение Claim пользователя?**

```csharp
var avatar = User.FindFirst("avatar")?.Value;
var roles = User.FindAll("role").Select(c => c.Value);
```

**7. Как получить Id пользователя, прошедшего аутентификацию?**

В Keycloak идентификатор хранится в claim `sub`:

```csharp
var userId = User.FindFirst("sub")?.Value;
```

В ASP.NET Core Identity используется `ClaimTypes.NameIdentifier`.

**8. Как разрешить доступ к контроллеру только для пользователей с ролью «manager»?**

```csharp
[Authorize(Roles = "manager")]
public class ManagerController : Controller
{
}
```

Или через политику:

```csharp
options.AddPolicy("manager", policy => policy.RequireRole("manager"));
```

**9. Как создать политику авторизации с помощью Claim?**

```csharp
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("department", policy =>
        policy.RequireClaim("department", "IT"));
});
```

**10. Как создать куки аутентификации с помощью HttpContext?**

```csharp
var claims = new List<Claim>
{
    new(ClaimTypes.Name, "user@example.com")
};

var identity = new ClaimsIdentity(
    claims,
    CookieAuthenticationDefaults.AuthenticationScheme);

await HttpContext.SignInAsync(
    CookieAuthenticationDefaults.AuthenticationScheme,
    new ClaimsPrincipal(identity));
```

**11. Как добавить в проект использование Microsoft.AspNetCore.Identity?**

Добавить пакеты Identity, создать `DbContext`, наследующий `IdentityDbContext`, зарегистрировать `AddIdentity` или `AddDefaultIdentity`, добавить `UseAuthentication`/`UseAuthorization` и выполнить миграции.

**12. Как с помощью Microsoft.AspNetCore.Identity создать нового пользователя?**

```csharp
var user = new IdentityUser { UserName = email, Email = email };
var result = await userManager.CreateAsync(user, password);
```

**13. Как с помощью Microsoft.AspNetCore.Identity осуществить вход пользователя?**

```csharp
var result = await signInManager.PasswordSignInAsync(
    user,
    password,
    isPersistent: false,
    lockoutOnFailure: false);
```

**14. Как с помощью Microsoft.AspNetCore.Identity добавить Claim пользователю?**

```csharp
await userManager.AddClaimAsync(user, new Claim("avatar", "/images/avatar.jpg"));
```

**15. Какой интерфейс используется в Microsoft.AspNetCore.Identity для доступа к хранилищу пользователей?**

`IUserStore<TUser>` и его специализированные интерфейсы (`IUserPasswordStore<TUser>`, `IUserEmailStore<TUser>` и другие). Работа с ними обычно выполняется через `UserManager<TUser>`.

### 14.15. Состав изменений ЛР №6

#### Docker

- `compose.yaml` — сервис `keycloak`;
- `postgres.env` — `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD`;
- база `keycloak` в PostgreSQL.

#### API

- `Microsoft.AspNetCore.Authentication.JwtBearer`;
- `Models/AuthServerData.cs`;
- `appsettings.json` — секция `AuthServer`;
- `Program.cs` — JWT Bearer, политика `admin`, `UseAuthentication`;
- `Features/GetAllBooks.cs` — `AllowAnonymous`;
- `Features/AddNewBook.cs` — `RequireAuthorization("admin")`;
- `EndPoints/BookEndpoints.cs` — `GET` по Id для авторизованных, `PUT`/`DELETE` — `POWER-USER`.

#### UI

- `Microsoft.AspNetCore.Authentication.OpenIdConnect`;
- `Microsoft.AspNetCore.Authentication.JwtBearer`;
- `HelperClasses/KeycloakData.cs`;
- `appsettings.json` — секция `Keycloak`;
- `Program.cs` — Cookie + OpenID Connect, политика `admin`, `MapRazorPages().RequireAuthorization`, `UseStaticFiles`;
- `Extensions/HostingExtensions.cs` — регистрация KeycloakData, HttpClient, ITokenAccessor, IFileService;
- `Services/Authentication/ITokenAccessor.cs`;
- `Services/Authentication/KeycloakTokenAccessor.cs`;
- `Services/FileService/IFileService.cs`;
- `Services/FileService/LocalFileService.cs`;
- `Models/RegisterUserViewModel.cs`;
- `Controllers/AccountController.cs`;
- `Views/Account/Register.cshtml`;
- `Views/Account/AccessDenied.cshtml`;
- `Views/Shared/_UserInfoPartial.cshtml`;
- `Services/BookService/ApiBookService.cs` — передача Bearer-токена.

## 15. Лабораторная работа №7. Tag Helpers и AJAX

### 15.1. Цель работы

Познакомиться с пользовательскими Tag Helpers и асинхронными HTTP-запросами, научиться строить HTML через `TagBuilder` и обновлять часть страницы без полной перезагрузки.

### 15.2. Что реализовано

- пользовательский Tag Helper `Pager`;
- пагинация каталога и административного списка переведена на `Pager`;
- для каталога сделана AJAX-пагинация;
- список книг и пейджер вынесены в `_ListPartial.cshtml`;
- контроллер каталога возвращает частичное представление для AJAX-запроса;
- добавлен `HttpRequestExtensions.IsAjaxRequest()`;
- в `site.js` добавлена загрузка страницы через jQuery `.load()`;
- старый `_PaginationPartial.cshtml` удалён;
- административный пейджер работает обычной перезагрузкой страницы;
- фильтр категорий оставлен обычными ссылками.

### 15.3. Теория: Tag Helpers

Tag Helper — серверный компонент Razor, который участвует в формировании HTML. Он может:

- изменить имя тега;
- добавить, удалить или изменить атрибуты;
- сформировать содержимое;
- полностью подавить вывод элемента.

Основные элементы:

- `[HtmlTargetElement("pager")]` — указывает, к какому тегу применяется helper;
- свойства с `[HtmlAttributeName("current-page")]` — привязка атрибутов;
- метод `Process` — синхронная обработка;
- `TagHelperContext` — контекст обработки;
- `TagHelperOutput` — результат: имя тега, атрибуты, содержимое;
- `TagBuilder` — безопасное построение HTML-элементов.

Пользовательские Tag Helpers регистрируются в `_ViewImports.cshtml`:

```cshtml
@addTagHelper *, WEB_453502_ARESHCHANKA.UI
```

`*` означает, что подключаются все Tag Helpers из сборки `WEB_453502_ARESHCHANKA.UI`.

### 15.4. Tag Helper Pager

Файл:

```text
TagHelpers/PagerTagHelper.cs
```

Атрибуты:

```cshtml
<pager current-page="@Model.CurrentPage"
       total-pages="@Model.TotalPages"
       category="@ViewBag.CurrentCategoryNormalizedName"></pager>
```

и для Razor Page администратора:

```cshtml
<pager current-page="@Model.CurrentPage"
       total-pages="@Model.TotalPages"
       admin="true"></pager>
```

В конструктор внедрены:

- `LinkGenerator` — для построения URL;
- `IHttpContextAccessor` — для получения `HttpContext`.

Логика:

1. Если `TotalPages <= 1`, helper ничего не выводит.
2. Текущая страница ограничивается диапазоном.
3. Строится окно из 3 страниц.
4. Добавляются предыдущая/следующая страницы и многоточия.
5. Все элементы `ul`, `li`, `a`, `span` создаются через `TagBuilder`.
6. Итоговый тег `pager` заменяется на `nav`.

Для каталога ссылка строится через:

```csharp
_linkGenerator.GetPathByName(
    httpContext,
    endpointName: "catalog",
    values: new { category, pageNo });
```

Для административной Razor Page:

```csharp
_linkGenerator.GetPathByPage(
    httpContext,
    page: "/Books/Index",
    values: new { area = "Admin", pageNo });
```

Пример результата:

```html
<nav aria-label="Навигация по страницам">
  <ul class="pagination justify-content-center">
    <li class="page-item disabled">
      <span class="page-link">« Предыдущая</span>
    </li>
    <li class="page-item active">
      <a class="page-link" href="/Catalog?pageNo=1">1</a>
    </li>
    <li class="page-item">
      <a class="page-link" href="/Catalog?pageNo=2">2</a>
    </li>
    <li class="page-item disabled">
      <span class="page-link">…</span>
    </li>
    <li class="page-item">
      <a class="page-link" href="/Catalog?pageNo=2">Следующая »</a>
    </li>
  </ul>
</nav>
```

### 15.5. Регистрация Tag Helper

В `Views/_ViewImports.cshtml` и `Areas/Admin/Pages/_ViewImports.cshtml` добавлено:

```cshtml
@addTagHelper *, WEB_453502_ARESHCHANKA.UI
```

Без этой строки Razor воспринимает `<pager>` как неизвестный HTML-тег и не вызывает helper.

### 15.6. Частичное представление каталога

Создан `Views/Book/_ListPartial.cshtml`:

- карточки книг;
- пейджер;
- сообщение «Книги не найдены».

`Views/Book/Index.cshtml`:

```cshtml
<partial name="_CategoryFilterPartial" />

<div id="book-list">
    <partial name="_ListPartial" model="Model" />
</div>
```

Фильтр категорий находится вне `#book-list`, поэтому при AJAX он не перезагружается.

Старый `Views/Book/_PaginationPartial.cshtml` удалён: его заменил `PagerTagHelper`.

### 15.7. AJAX в контроллере

`BookController.Index`:

- получает список книг;
- записывает текущую категорию в `ViewBag`;
- если `Request.IsAjaxRequest()` — возвращает:
  `PartialView("_ListPartial", listModel)`;
- иначе загружает категории и возвращает полное `View`.

Фрагмент:

```csharp
ViewBag.CurrentCategoryNormalizedName = category;

var listModel = bookResponse.Data ?? new ListModel<Book>();

if (Request.IsAjaxRequest())
{
    return PartialView("_ListPartial", listModel);
}

var categoryResponse = await _categoryService.GetCategoryListAsync();
```

Для AJAX-ошибки также возвращается частичное представление с пустым списком.

### 15.8. Расширение HttpRequest

Файл `Extensions/HttpRequestExtensions.cs`:

```csharp
public static class HttpRequestExtensions
{
    public static bool IsAjaxRequest(this HttpRequest request)
    {
        return string.Equals(
            request.Headers["X-Requested-With"].ToString(),
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase);
    }
}
```

jQuery автоматически добавляет этот заголовок для асинхронных запросов.

### 15.9. JavaScript

`wwwroot/js/site.js`:

```javascript
$(function () {
    $(document).on('click', '#book-list a.page-link', function (event) {
        event.preventDefault();

        var url = $(this).attr('href');

        if (!url) {
            return;
        }

        $('#book-list').load(url);
    });
});
```

Особенности:

- используется делегирование события, поэтому новые ссылки пейджера после AJAX тоже работают;
- `preventDefault()` отменяет полную перезагрузку;
- jQuery `.load()` отправляет GET-запрос с `X-Requested-With: XMLHttpRequest`;
- ответ вставляется в `#book-list`;
- URL страницы в адресной строке не меняется, потому что используется `.load()`;
- без JavaScript ссылки пейджера работают как обычные.

### 15.10. Административный пейджер

В `Areas/Admin/Pages/Books/Index.cshtml` ручной блок пагинации заменён на:

```cshtml
<pager current-page="@Model.CurrentPage"
       total-pages="@Model.TotalPages"
       admin="true"></pager>
```

Пейджер формирует ссылки:

```text
/Admin/Books?pageNo=2
```

Административная страница — Razor Page, а не MVC-контроллер, поэтому для неё используется `GetPathByPage` с областью `Admin`.

AJAX-пагинация в админке не включена: страница перезагружается полностью, как было решено при согласовании.

### 15.11. Проверка

Проверено:

- `GET /Catalog` возвращает полную страницу с пейджером;
- `GET /Catalog?pageNo=2` с заголовком `X-Requested-With: XMLHttpRequest` возвращает только частичное представление без `<html>`;
- в AJAX-ответе есть карточки книг и новый пейджер;
- в браузере клик по странице 2 не меняет URL, но заменяет содержимое `#book-list`;
- после AJAX на странице 2 отображаются «Дюна», «Убийство в Восточном экспрессе», «Шерлок Холмс»;
- для категории `fantasy` AJAX-запрос страницы 2 возвращает одну книгу «Дюна», ссылки пейджера сохраняют `category=fantasy`;
- административный пейджер ведёт на `/Admin/Books?pageNo=2` и выполняет полную перезагрузку;
- старый `_PaginationPartial` не используется;
- каталог, авторизация и административные страницы не сломаны.

Пример проверки AJAX через PowerShell:

```powershell
$partial = Invoke-WebRequest `
  -Uri 'https://localhost:7001/Catalog?pageNo=2' `
  -Headers @{ 'X-Requested-With' = 'XMLHttpRequest' }
```

В ответе не должно быть тега `<html>`.

### 15.12. Принятые решения

- AJAX-пагинация реализована только в каталоге книг.
- Административный пейджер работает полной перезагрузкой.
- Вид пейджера сохранён: предыдущая/следующая, окно из 3 страниц, многоточия.
- Фильтр категорий оставлен обычными ссылками.
- Все элементы пейджера строятся через `TagBuilder`.
- Tag Helper заменяет тег `pager` на `nav`.
- Для каталога используется `GetPathByName("catalog")`, для админки — `GetPathByPage`.
- Ссылки пейджера работают без JavaScript как обычные ссылки.
- API и Keycloak не изменялись.

### 15.13. Ответы на контрольные вопросы ЛР №7

**1. Что такое tag-helper?**

Серверный компонент Razor, который обрабатывает HTML-тег при рендеринге страницы: может изменить тег, атрибуты и содержимое или полностью убрать элемент.

**2. Какие tag-helpers тега `<form>` вы знаете?**

`asp-action`, `asp-controller`, `asp-area`, `asp-route-*`, `asp-page`, `asp-page-handler`, `asp-antiforgery`, `asp-fragment`.

**3. Какие tag-helpers тега `<a>` вы знаете?**

`asp-action`, `asp-controller`, `asp-area`, `asp-route-*`, `asp-page`, `asp-page-handler`, `asp-protocol`, `asp-host`, `asp-fragment`.

**4. Как зарегистрировать использование Tag-helper в проекте?**

Добавить в `_ViewImports.cshtml`:

```cshtml
@addTagHelper *, AssemblyName
```

Например:

```cshtml
@addTagHelper *, WEB_453502_ARESHCHANKA.UI
```

**5. Как определить, что запрос был выполнен по технологии Ajax?**

Проверить заголовок:

```text
X-Requested-With: XMLHttpRequest
```

В проекте это делает `Request.IsAjaxRequest()`.

**6. Может ли MVC контроллер вернуть частичное представление?**

Да:

```csharp
return PartialView("_ListPartial", model);
```

**7. Может ли MVC контроллер вернуть ответ без тела сообщения? Если да, приведите пример.**

Да:

```csharp
return NoContent();
```

или:

```csharp
return StatusCode(204);
```

Также можно использовать `EmptyResult`.

**8. Приведите пример, когда контроллер возвращает ответ, не являющийся представлением.**

```csharp
return Json(new { name = "Book" });
```

или:

```csharp
return File(bytes, "image/jpeg");
```

или:

```csharp
return RedirectToAction("Index");
```

**9. Можно ли с помощью tag-helper поменять тег элемента?**

Да. В `PagerTagHelper` тег `pager` заменяется на `nav`:

```csharp
output.TagName = "nav";
```

**10. Как в tag-helper получить Url конечной точки?**

Через `LinkGenerator`:

```csharp
_linkGenerator.GetPathByAction(...);
_linkGenerator.GetPathByPage(...);
_linkGenerator.GetPathByName(...);
```

Либо через `IUrlHelper`/`Url.Action`.

### 15.14. Состав изменений ЛР №7

#### Новые файлы

- `TagHelpers/PagerTagHelper.cs`;
- `Extensions/HttpRequestExtensions.cs`;
- `Views/Book/_ListPartial.cshtml`.

#### Изменённые файлы

- `Controllers/BookController.cs` — возврат `PartialView` для AJAX;
- `Views/Book/Index.cshtml` — контейнер `#book-list`;
- `Views/_ViewImports.cshtml` — регистрация Tag Helper;
- `Areas/Admin/Pages/_ViewImports.cshtml` — регистрация Tag Helper;
- `Areas/Admin/Pages/Books/Index.cshtml` — использование `<pager admin="true">`;
- `wwwroot/js/site.js` — AJAX-загрузка страниц;
- `README.md` — раздел ЛР №7.

#### Удалённый файл

- `Views/Book/_PaginationPartial.cshtml`.

## 16. Лабораторная работа №8. Маршрутизация, кэширование и сессия

### 16.1. Цель работы

Познакомиться с атрибутной маршрутизацией ASP.NET Core, кэшированием ответов API через Hybrid Cache и Redis, а также сохранением состояния корзины в сессии.

### 16.2. Что реализовано

- каталог доступен по адресам `/Catalog` и `/Catalog/{категория}`;
- используется именованный атрибутный маршрут `catalog`;
- API кэширует список книг через Hybrid Cache;
- распределённый кэш хранится в Redis;
- локальный кэш — 30 секунд, распределённый — 1 минута;
- при создании, редактировании и удалении книги кэш списка сбрасывается по тегу `books`;
- добавлены `Cart` и `CartItem` в Domain;
- корзина хранится в сессии;
- `SessionCart` автоматически сохраняет изменения в сессию;
- `CartController` и `CartViewComponent` получают `Cart` через DI;
- корзина доступна только авторизованным пользователям;
- в меню отображаются сумма, количество и список книг;
- можно удалить книгу из корзины и очистить корзину;
- `GET /api/books/{id}` теперь доступен любому авторизованному пользователю;
- запись книг по-прежнему требует роль `POWER-USER`.

### 16.3. Теория: маршрутизация

Атрибутная маршрутизация задаёт шаблон URL прямо на методе контроллера:

```csharp
[HttpGet("Catalog/{category?}", Name = "catalog")]
public async Task<IActionResult> Index(string? category, int pageNo = 1)
```

- `Catalog` — статический сегмент маршрута;
- `{category?}` — необязательный параметр;
- `pageNo` не входит в маршрут и передаётся в query string;
- `Name = "catalog"` задаёт имя маршрута для `LinkGenerator`.

Работают адреса:

```text
/Catalog
/Catalog/fantasy
/Catalog/fantasy?pageNo=2
```

Так как маршрут задан атрибутом, старый `/Book` больше не используется.

Именованный маршрут позволяет гарантированно строить ссылки:

```csharp
_linkGenerator.GetPathByName(
    httpContext,
    endpointName: "catalog",
    values: new { category, pageNo });
```

Ограничения маршрутов:

- `{id:int}` — только целое число;
- `{category:alpha}` — только буквы;
- `{id:min(1)}` — минимальное значение;
- `{id:range(1,100)}` — диапазон;
- `{slug:regex(...)}` — регулярное выражение;
- пользовательские ограничения через `IRouteConstraint`.

### 16.4. Маршрут каталога

`BookController.Index`:

```csharp
[HttpGet("Catalog/{category?}", Name = "catalog")]
public async Task<IActionResult> Index(string? category, int pageNo = 1)
```

Ссылки обновлены:

- `_MenuPartial` — `asp-route="catalog"`;
- `_CategoryFilterPartial` — `asp-route="catalog"` и `asp-route-category`;
- `PagerTagHelper` — `GetPathByName("catalog", ...)`;
- `CartController` fallback — `RedirectToRoute("catalog")`.

Ссылки корзины используют именованные маршруты:

```text
cart-add
cart-remove
cart-clear
```

Это исключает ситуацию, когда tag-helper сгенерирует старый URL.

### 16.5. Redis и Hybrid Cache

В `compose.yaml` добавлен сервис:

```yaml
redis:
  image: redis:7.2-alpine
  container_name: redis
  ports:
    - "6379:6379"
  volumes:
    - redis_data:/data
  networks:
    - postgres_network
  restart: unless-stopped
```

И том:

```yaml
redis_data:
  driver: local
```

В API добавлены пакеты:

- `Microsoft.Extensions.Caching.Hybrid`;
- `Microsoft.Extensions.Caching.StackExchangeRedis`.

В `appsettings.json`:

```json
"ConnectionStrings": {
  "Postgres": "...",
  "Redis": "localhost:6379"
}
```

В `Program.cs`:

```csharp
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.InstanceName = "labs_";
    options.Configuration =
        builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
});

builder.Services.AddHybridCache();
```

### 16.6. Кэширование списка книг

`Features/GetAllBooks.cs`:

```csharp
var cacheKey = $"books_{category ?? "all"}_{pageNo}_{pageSize}";

var response = await cache.GetOrCreateAsync(
    cacheKey,
    async token => await GetBooksAsync(db, category, pageNo, pageSize, token),
    options: new HybridCacheEntryOptions
    {
        Expiration = TimeSpan.FromMinutes(1),
        LocalCacheExpiration = TimeSpan.FromSeconds(30)
    },
    tags: new[] { "books" },
    cancellationToken: cancellationToken);
```

Логика:

- первые 30 секунд ответ берётся из локального кэша;
- от 30 секунд до 1 минуты — из Redis;
- после минуты — из PostgreSQL.

Ключ включает категорию, номер страницы и размер страницы, поэтому разные страницы не перепутываются.

После создания, редактирования и удаления книги выполняется:

```csharp
await cache.RemoveByTagAsync("books", cancellationToken);
```

Кэш сбрасывается во всех трёх местах:

- `Features/AddNewBook.cs`;
- `EndPoints/BookEndpoints.cs` — обновление;
- `EndPoints/BookEndpoints.cs` — удаление.

### 16.7. Domain: корзина

Добавлены:

```text
Domain/Entities/CartItem.cs
Domain/Entities/Cart.cs
```

`CartItem`:

- `Book Item`;
- `int Count`.

`Cart`:

- `Dictionary<int, CartItem> CartItems`;
- `AddToCart(Book)`;
- `RemoveItems(int)`;
- `ClearAll()`;
- `Count`;
- `TotalPrice`.

Методы изменения сделаны `virtual`, чтобы `SessionCart` мог сохранять изменения в сессию.

Для книг суммарная характеристика — общая стоимость:

```csharp
public decimal TotalPrice => CartItems.Sum(
    item => item.Value.Item.Price * item.Value.Count);
```

### 16.8. Сессия

В UI:

```csharp
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
```

В конвейере:

```csharp
app.UseSession();
```

Добавлены расширения:

```csharp
public static void Set<T>(this ISession session, string key, T value);
public static T? Get<T>(this ISession session, string key);
```

Данные сериализуются в JSON.

### 16.9. SessionCart

`SessionCart` наследует `Cart`:

- получает `ISession`;
- переопределяет `AddToCart`, `RemoveItems`, `ClearAll`;
- после изменения вызывает `Save()`;
- `Save()` записывает корзину по ключу `cart` в сессию.

Статический `GetCart`:

- получает `HttpContext` через `IHttpContextAccessor`;
- читает `Cart` из сессии;
- создаёт `SessionCart`;
- переносит в него `CartItems`.

Регистрация:

```csharp
builder.Services.AddScoped<Cart>(sp => SessionCart.GetCart(sp));
```

`CartController` и `CartViewComponent` получают один и тот же Scoped-объект в пределах запроса и не работают с сессией напрямую.

### 16.10. CartController

Контроллер помечен `[Authorize]`:

- `Cart/add/{id:int}` — получить книгу через API и добавить в корзину;
- `Cart/remove/{id:int}` — удалить книгу;
- `Cart/clear` — очистить корзину.

Маршруты именованные:

```csharp
[Route("[controller]/add/{id:int}", Name = "cart-add")]
[Route("[controller]/remove/{id:int}", Name = "cart-remove")]
[Route("[controller]/clear", Name = "cart-clear")]
```

Редирект:

- если `returnUrl` локальный — вернуться на него;
- иначе — на маршрут `catalog`.

### 16.11. CartViewComponent и меню

`CartViewComponent`:

```csharp
public CartViewComponent(Cart cart) { _cart = cart; }
public IViewComponentResult Invoke() => View(_cart);
```

`Default.cshtml`:

- кнопка с общей стоимостью и количеством;
- выпадающий список книг;
- количество и сумма каждой книги;
- ссылка удаления;
- очистка корзины;
- сообщение «Корзина пуста».

Компонент выводится в `_UserInfoPartial` только для авторизованного пользователя.

### 16.12. Изменение доступа к книге по Id

Чтобы обычный пользователь мог добавить книгу в корзину, изменена политика:

```csharp
group.MapGet("/{id:int}", GetBookById)
    .RequireAuthorization();

group.MapPut("/{id:int}", UpdateBook)
    .RequireAuthorization("admin");

group.MapDelete("/{id:int}", DeleteBook)
    .RequireAuthorization("admin");
```

Проверка:

```text
GET /api/books/1 без токена       -> 401
GET /api/books/1 с токеном user   -> 200
GET /api/books/1 с токеном admin  -> 200
```

Запись книг по-прежнему доступна только `POWER-USER`.

### 16.13. Проверка

Проверено:

- `/Catalog` — 200;
- `/Catalog/fantasy` — 200;
- `/Book` — 404, старый маршрут больше не используется;
- ссылки меню, фильтра и пейджера ведут на `/Catalog/...`;
- пейджер: `/Catalog?pageNo=2`, `/Catalog/fantasy?pageNo=2`;
- Redis отвечает `PONG`;
- в Redis появились ключи:
  - `labs_books_all_1_3`;
  - `labs_books_all_1_20`;
  - `labs_books_fantasy_1_3`;
  - служебный ключ тега `books`;
- создание книги сбрасывает кэш: после `POST` список сразу содержит новую книгу;
- обновление книги сбрасывает кэш: после `PUT` возвращается новая цена;
- удаление книги сбрасывает кэш: после `DELETE` книга исчезает из списка;
- анонимный `GET /api/books/1` — 401;
- пользовательский токен — 200;
- административный токен — 200;
- анонимный `Cart/add` перенаправляет на Keycloak;
- пользователь добавляет книгу: в меню `15,99 Br (1)`;
- добавление второй книги: `34,39 Br (2)`;
- удаление книги из корзины: `0,00 Br (0)`;
- очистка корзины работает;
- корзина сохраняется между запросами;
- в БД осталось 14 книг после тестовых операций.

### 16.14. Принятые решения

- Каталог переведён на атрибутный маршрут `Catalog/{category?}`.
- Для ссылок используется именованный маршрут `catalog`.
- `GET /api/books/{id}` разрешён любому авторизованному пользователю.
- Запись книг остаётся только для `POWER-USER`.
- Hybrid Cache использует Redis как distributed-хранилище.
- Ключ кэша включает `pageSize`, чтобы страницы с разным размером не конфликтовали.
- Кэш списка сбрасывается по тегу `books`.
- Корзина хранится в сессии UI, а не в БД.
- Для сессии используется `AddDistributedMemoryCache`, как в методичке.
- Итог корзины — общая стоимость книг.
- `CartController` и `CartViewComponent` работают через внедрённый `Cart`.
- `SessionCart` инкапсулирует работу с сессией.
- Добавление в корзину требует авторизации.
- Для PostgreSQL, pgAdmin, Keycloak и Redis задана политика `restart: unless-stopped`.

### 16.15. Ответы на контрольные вопросы ЛР №8

**1. Какие еще механизмы, кроме сессии, есть в ASP.NET Core для сохранения состояний?**

- cookies;
- query string;
- route data;
- скрытые поля формы;
- `ViewData`, `ViewBag`, `TempData`;
- кэш в памяти и распределённый кэш;
- база данных;
- файлы;
- JWT claims;
- localStorage/sessionStorage на клиенте.

**2. Где хранятся данные сессии?**

На сервере — в `IDistributedCache`: в памяти процесса, Redis, SQL Server или другом хранилище. В cookie клиента хранится только идентификатор сессии.

**3. Сколько времени хранятся данные в сессии?**

Определяется `IdleTimeout` и настройками cookie. В проекте — 30 минут бездействия. После истечения сессия удаляется.

**4. Как прочитать/записать данные Cookie?**

```csharp
var value = Request.Cookies["key"];

Response.Cookies.Append("key", "value", new CookieOptions
{
    HttpOnly = true,
    Secure = true,
    SameSite = SameSiteMode.Lax,
    Expires = DateTimeOffset.UtcNow.AddDays(7)
});
```

Удаление:

```csharp
Response.Cookies.Delete("key");
```

**5. Сколько времени хранятся данные Cookie?**

Зависит от `Expires`/`Max-Age`. Без них cookie является сессионной и хранится до закрытия браузера. Cookie аутентификации имеют собственный срок действия.

**6. Какие преимущества дает распределенный (Distributed) кэш?**

- общий кэш для нескольких экземпляров приложения;
- масштабирование и балансировка нагрузки;
- сохранение данных между перезапусками процесса;
- единообразные данные для всех экземпляров.

**7. Что такое «Статический сегмент маршрута»? Приведите пример.**

Постоянная часть URL, не являющаяся параметром. Например, `Catalog` в маршруте:

```text
Catalog/{category?}
```

**8. Как в контроллере получить значение сегмента маршрута?**

Через параметр действия:

```csharp
public IActionResult Index(string? category)
```

или через `RouteData`:

```csharp
var category = RouteData.Values["category"]?.ToString();
```

или через `[FromRoute]`.

**9. Как в теге `<a>` с помощью tag-helper указать значение сегмента маршрута?**

```cshtml
<a asp-route="catalog"
   asp-route-category="@category"
   asp-route-pageNo="@pageNo">Страница</a>
```

**10. Как зарегистрировать маршрут в классе Program?**

Обычный маршрут:

```csharp
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
```

Атрибутные маршруты регистрируются автоматически через `MapControllers()`.

**11. Как зарегистрировать маршрут с помощью атрибутов?**

```csharp
[HttpGet("Catalog/{category?}", Name = "catalog")]
public IActionResult Index(string? category)
```

**12. Что такое ограничения (constraints) маршрута?**

Правила, которым должен соответствовать сегмент. Примеры:

- `{id:int}`;
- `{category:alpha}`;
- `{id:min(1)}`;
- `{id:range(1,100)}`;
- `{slug:regex(...)}`.

**13. Как получить адрес конечной точки в коде контроллера или в представлении?**

В контроллере:

```csharp
Url.Action("Index", "Book");
Url.RouteUrl("catalog", new { category = "fantasy" });
```

Через `LinkGenerator`:

```csharp
_linkGenerator.GetPathByAction(...);
_linkGenerator.GetPathByPage(...);
_linkGenerator.GetPathByName("catalog", ...);
```

В представлении — через tag-helpers `asp-route`, `asp-controller`, `asp-action`, `asp-page`.

### 16.16. Состав изменений ЛР №8

#### Docker

- `compose.yaml` — сервис `redis` и том `redis_data`;
- политика `restart: unless-stopped` для PostgreSQL, pgAdmin, Keycloak и Redis.

#### API

- `Microsoft.Extensions.Caching.Hybrid`;
- `Microsoft.Extensions.Caching.StackExchangeRedis`;
- `appsettings.json` — `ConnectionStrings:Redis`;
- `Program.cs` — Redis и Hybrid Cache;
- `Features/GetAllBooks.cs` — кэширование списка;
- `Features/AddNewBook.cs` — сброс кэша;
- `EndPoints/BookEndpoints.cs` — доступ по Id для авторизованных, сброс кэша при изменении и удалении.

#### Domain

- `Entities/Cart.cs`;
- `Entities/CartItem.cs`.

#### UI

- `Program.cs` — сессия;
- `Extensions/HostingExtensions.cs` — регистрация `Cart`;
- `Extensions/SessionExtensions.cs`;
- `Services/CartService/SessionCart.cs`;
- `Controllers/CartController.cs`;
- `Controllers/BookController.cs` — маршрут `/Catalog`;
- `TagHelpers/PagerTagHelper.cs` — именованный маршрут;
- `Views/Shared/_MenuPartial.cshtml`;
- `Views/Book/_CategoryFilterPartial.cshtml`;
- `ViewComponents/CartViewComponent.cs`;
- `Views/Shared/Components/Cart/Default.cshtml`;
- `Views/Book/_BookCardPartial.cshtml`;
- `Views/_ViewImports.cshtml` — подключение Domain.Entities.

#### README

- раздел ЛР №8;
- корректировка проверки ЛР №6 для `GET /api/books/{id}`;
- обновление адресов каталога на `/Catalog`.




