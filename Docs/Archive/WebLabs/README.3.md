# Лабораторная работа №3. Работа с данными

Отдельный README по ЛР №3. Он ориентирован на контрольные вопросы, теоретическую часть и привязку к текущему коду проекта.

## 1. Цель работы

Изучить механизмы обмена данными между контроллером и представлением, научиться готовить данные в контроллере, передавать их в представление и организовывать сервисный слой.

Источник: методичка `3_Работа с данными(4).V03.pdf`, разделы 3.1–3.9, контрольные вопросы на с. 16–17.

## 2. Что реализовано в проекте

В решении есть проект `WEB_453502_ARESHCHANKA.Domain` и UI-проект `WEB_453502_ARESHCHANKA.UI`.

### Domain

- `WEB_453502_ARESHCHANKA.Domain/Entities/Book.cs` — книга:
  - `Id`;
  - `Name`;
  - `Author`;
  - `Description`;
  - `Price`;
  - `Image`;
  - `MimeType`;
  - `CategoryId`;
  - `Category`.
- `WEB_453502_ARESHCHANKA.Domain/Entities/Category.cs` — категория:
  - `Id`;
  - `Name`;
  - `NormalizedName`;
  - `Books`.
- `WEB_453502_ARESHCHANKA.Domain/Models/ResponseData.cs` — обёртка результата сервиса:
  - `Data`;
  - `Successfull`;
  - `ErrorMessage`;
  - `Success`;
  - `Error`.
- `WEB_453502_ARESHCHANKA.Domain/Models/ListModel.cs` — страница списка:
  - `Items`;
  - `CurrentPage`;
  - `TotalPages`.

Связь `Book → Category` — «много книг — одна категория». `NormalizedName` используется в URL фильтрации, чтобы адрес был понятнее, чем `categoryId`.

### UI

- `GlobalUsings.cs`:
  - `WEB_453502_ARESHCHANKA.Domain.Entities`;
  - `WEB_453502_ARESHCHANKA.Domain.Models`;
  - `WEB_453502_ARESHCHANKA.UI.Services.BookService`.
- `Services/CategoryService/ICategoryService.cs`;
- `Services/CategoryService/MemoryCategoryService.cs`;
- `Services/BookService/IBookService.cs`;
- `Services/BookService/MemoryBookService.cs`;
- `Services/BookService/ApiBookService.cs`;
- `Extensions/HostingExtensions.cs`;
- `Controllers/BookController.cs`;
- `Views/Book/Index.cshtml`;
- `Views/Book/_ListPartial.cshtml`;
- `Views/Book/_BookCardPartial.cshtml`;
- `Views/Book/_CategoryFilterPartial.cshtml`;
- `Views/_ViewImports.cshtml`;
- `appsettings.json`.

## 3. Как это подключается

### 3.1. Регистрация сервисов

В ЛР №3 сервисы регистрировались как Scoped в `HostingExtensions`:

```csharp
builder.Services.AddScoped<ICategoryService, MemoryCategoryService>();
builder.Services.AddScoped<IBookService, MemoryBookService>();
```

В финальном проекте, после перехода к API в ЛР №4, используются типизированные `HttpClient`:

```csharp
builder.Services.AddHttpClient<IBookService, ApiBookService>(options =>
    options.BaseAddress = new Uri(uriData.ApiUri + "books"));

builder.Services.AddHttpClient<ICategoryService, ApiCategoryService>(options =>
    options.BaseAddress = new Uri(uriData.ApiUri + "categories"));
```

Вызов находится в `WEB_453502_ARESHCHANKA.UI/Extensions/HostingExtensions.cs`, а из `Program.cs` вызывается:

```csharp
builder.RegisterCustomServices(uriData);
```

### 3.2. Контроллер

`BookController` получает сервисы через конструктор:

```csharp
public BookController(IBookService bookService, ICategoryService categoryService)
```

Метод `Index`:

1. Получает список книг через `GetBookListAsync(category, pageNo)`.
2. Проверяет `ResponseData.Successfull`.
3. Формирует `ListModel<Book>`.
4. Загружает категории для фильтра.
5. Передаёт данные в `View`.

В финальном проекте после ЛР №8 маршрут каталога:

```text
/Catalog
/Catalog/{category}
```

В ЛР №3 использовался маршрут контроллера `Book`, а после ЛР №8 он заменён атрибутным маршрутом `catalog`.

### 3.3. Представления

- `Index.cshtml` — контейнер каталога;
- `_ListPartial.cshtml` — карточки книг и пейджер;
- `_BookCardPartial.cshtml` — одна карточка;
- `_CategoryFilterPartial.cshtml` — выпадающий список категорий;
- `PagerTagHelper` — кнопки страниц.

### 3.4. Настройки

В `appsettings.json` UI:

```json
"ItemsPerPage": 3
```

`MemoryBookService` читает размер страницы через `IConfiguration`:

```csharp
_itemsPerPage = config.GetValue<int>("ItemsPerPage", 3);
```

## 4. Теоретическая часть и контрольные вопросы

### 4.1. Как зарегистрировать сервис в ASP.NET Core?

Сервис регистрируется в `IServiceCollection`:

```csharp
builder.Services.AddScoped<ICategoryService, MemoryCategoryService>();
builder.Services.AddScoped<IBookService, MemoryBookService>();
```

Основные времена жизни:

- `AddTransient` — новый экземпляр при каждом разрешении;
- `AddScoped` — один экземпляр на HTTP-запрос;
- `AddSingleton` — один экземпляр на всё приложение.

В текущем проекте `HostingExtensions` регистрирует типизированные клиенты, `IFileService` — Scoped, `Cart` — Scoped.

### 4.2. Чем отличается Transient сервис от Scoped сервиса?

- Transient создаётся заново при каждом внедрении. Подходит для лёгких stateless-сервисов.
- Scoped создаётся один раз на HTTP-запрос и переиспользуется в пределах запроса. Подходит для `DbContext`, корзины, сервисов, работающих с данными запроса.

`DbContext` в API регистрируется как Scoped, потому что он не потокобезопасен и должен жить в рамках одного запроса.

### 4.3. Как внедрить сервис в метод (Action) контроллера?

Два способа:

1. Через конструктор контроллера:

```csharp
public BookController(IBookService bookService, ICategoryService categoryService)
```

2. Через параметр действия с `[FromServices]`:

```csharp
public IActionResult Index([FromServices] IBookService bookService)
```

В проекте используется конструктор — это основной способ для контроллеров.

### 4.4. Как передать данные от клиента в метод контроллера?

Источники данных:

- route — `/Catalog/fantasy`;
- query string — `?pageNo=2`;
- форма — `POST` с `application/x-www-form-urlencoded` или `multipart/form-data`;
- тело запроса — JSON;
- заголовки;
- cookies;
- внедрённые сервисы.

Пример:

```csharp
public async Task<IActionResult> Index(string? category, int pageNo = 1)
```

`category` берётся из маршрута, `pageNo` — из query string.

### 4.5. Где механизм привязки (Model binding) ищет значения?

По умолчанию — в route, query string и form. Для явного указания источника используются атрибуты:

- `[FromRoute]`;
- `[FromQuery]`;
- `[FromForm]`;
- `[FromBody]`;
- `[FromHeader]`;
- `[FromServices]`.

В Minimal API формы книги принимаются так:

```csharp
[FromForm] string? book
[FromForm] IFormFile? file
```

### 4.6. Как получить данные из appsettings.json?

Через `IConfiguration`:

```csharp
var pageSize = configuration.GetValue<int>("ItemsPerPage", 3);
var section = configuration.GetSection("UriData");
var apiUri = section["ApiUri"];
```

Через `IOptions`:

```csharp
builder.Services.Configure<KeycloakData>(
    builder.Configuration.GetSection("Keycloak"));

public AccountController(IOptions<KeycloakData> options)
{
    _options = options;
}
```

### 4.7. Как передать данные с помощью IOptions?

1. Описать класс настроек.
2. Зарегистрировать его:

```csharp
builder.Services.Configure<KeycloakData>(
    builder.Configuration.GetSection("Keycloak"));
```

3. Внедрить `IOptions<T>` и использовать `.Value`.

Пример в проекте — `KeycloakData` в `HelperClasses/KeycloakData.cs`.

### 4.8. Как в коде прочитать значение из строки запроса?

Через параметр действия:

```csharp
public IActionResult Index(int pageNo = 1)
```

Через `Request.Query`:

```csharp
var pageNo = Request.Query["pageNo"].ToString();
```

В представлении:
`Context.Request.Query["category"]`.

### 4.9. Как в теге `<a>` передать дополнительные данные с помощью tag-helper?

Через `asp-route-*`:

```cshtml
<a asp-route="catalog"
   asp-route-category="@category"
   asp-route-pageNo="@Model.CurrentPage">
    Каталог
</a>
```

В карточке книги:

```cshtml
<a asp-route="cart-add"
   asp-route-id="@Model.Id"
   asp-route-returnurl="@returnUrl">
    В корзину
</a>
```

Tag helper формирует правильный URL с сегментами маршрута и query string.

### 4.10. Что такое «явное выражение Razor»?

Явное выражение — код в `@(...)`:

```cshtml
@(Model.Price * 1.2)
```

Оно нужно, когда выражение сложнее простого обращения к свойству.

Неявное выражение:

```cshtml
@Model.Name
```

Блок кода:

```cshtml
@{
    var title = "Каталог";
}
```

## 5. Проверка

1. Запустить API и UI.
2. Открыть `/Catalog`.
3. Проверить:
   - карточки книг;
   - фильтр категорий;
   - пагинацию;
   - переход в корзину для авторизованного пользователя.
4. Проверить значение `ItemsPerPage` в `appsettings.json`.

В финальном проекте используется `/Catalog`; адрес `/Book` после ЛР №8 не используется.

## 6. Источники

- Методичка `3_Работа с данными(4).V03.pdf`, разделы 3.1–3.9, контрольные вопросы с. 16–17.
- Microsoft Learn: Dependency injection — https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection
- Microsoft Learn: Configuration — https://learn.microsoft.com/aspnet/core/fundamentals/configuration/
- Microsoft Learn: Options pattern — https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options
- Microsoft Learn: Model binding — https://learn.microsoft.com/aspnet/core/mvc/models/model-binding
- Microsoft Learn: Razor syntax — https://learn.microsoft.com/aspnet/core/mvc/views/razor
- Microsoft Learn: Tag Helpers — https://learn.microsoft.com/aspnet/core/mvc/views/tag-helpers/intro
- Microsoft Learn: Partial views — https://learn.microsoft.com/aspnet/core/mvc/views/partial
- Bootstrap 5.3: Cards — https://getbootstrap.com/docs/5.3/components/card/
- Bootstrap 5.3: Dropdowns — https://getbootstrap.com/docs/5.3/components/dropdowns/
- Bootstrap 5.3: Pagination — https://getbootstrap.com/docs/5.3/components/pagination/
- Официальная документация ASP.NET Core: https://learn.microsoft.com/aspnet/core/

## 7. Связь с другими лабораторными

- ЛР №4 заменила memory-сервисы на REST API-клиенты.
- ЛР №6 добавила аутентификацию и авторизацию.
- ЛР №7 перевела пагинацию на Tag Helper и AJAX.
- ЛР №8 изменила маршрут каталога на `/Catalog` и добавила кэширование и корзину.
