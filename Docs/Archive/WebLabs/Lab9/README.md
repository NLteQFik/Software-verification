# Лабораторная работа №9. Модульное тестирование

Отдельный README по ЛР №9. Основные темы: xUnit, утверждения `Assert`, `Fact`/`Theory`, NSubstitute, тестирование контроллера и логики API с SQLite in-memory.

## 1. Цель работы

Познакомиться с xUnit и научиться тестировать классы контроллера и сервисный слой приложения с изоляцией внешних зависимостей.

Источник: методичка `9_Модульное тестирование(4).V02.pdf`, разделы 2–3, контрольные вопросы на с. 7.

## 2. Что реализовано

- проект `WEB_453502_ARESHCHANKA.Tests` на xUnit;
- пакеты `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `NSubstitute`, `Microsoft.EntityFrameworkCore.Sqlite`;
- ссылки на `WEB_453502_ARESHCHANKA.UI`, `WEB_453502_ARESHCHANKA.API` и `WEB_453502_ARESHCHANKA.Domain`;
- тесты метода `BookController.Index`;
- тесты обработчика `GetListOfBooksHandler` — логики пагинации и фильтрации списка книг;
- 11 тестов, все проходят.

Методичка использует предметную область «блюда»: `ProductController`, `IProductService`, `ProductService`. В проекте та же роль отведена книгам:

| Методичка | Проект |
|---|---|
| `ProductController` | `BookController` |
| `IProductService` | `IBookService` |
| `GetProductListAsync` | `GetBookListAsync` |
| `ProductService` проекта API | `GetListOfBooksHandler` |
| `Dish` | `Book` |

## 3. Подготовка проекта тестов

Проект создан командой:

```powershell
dotnet new xunit -n WEB_453502_ARESHCHANKA.Tests -f net10.0
dotnet sln WEB_453502_ARESHCHANKA.slnx add WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj
```

Пакеты:

```powershell
dotnet add package NSubstitute
dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.12
```

Ссылки:

```powershell
dotnet add reference ..\WEB_453502_ARESHCHANKA.API\WEB_453502_ARESHCHANKA.API.csproj
dotnet add reference ..\WEB_453502_ARESHCHANKA.UI\WEB_453502_ARESHCHANKA.UI.csproj
dotnet add reference ..\WEB_453502_ARESHCHANKA.Domain\WEB_453502_ARESHCHANKA.Domain.csproj
```

Методичка просит пакет `Microsoft.AspNetCore.Mvc`. В .NET 10 MVC уже входит в общую платформу ASP.NET Core, а отдельный пакет `Microsoft.AspNetCore.Mvc` устарел. Поэтому в проекте тестов подключена ссылка на платформу:

```xml
<ItemGroup>
  <FrameworkReference Include="Microsoft.AspNetCore.App" />
</ItemGroup>
```

Это даёт те же типы `Controller`, `IActionResult`, `ViewResult`, `NotFoundObjectResult`, `DefaultHttpContext`, что и пакет MVC.

Итоговый `WEB_453502_ARESHCHANKA.Tests.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="coverlet.collector" Version="6.0.4" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.12" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="NSubstitute" Version="6.2.0" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\WEB_453502_ARESHCHANKA.API\WEB_453502_ARESHCHANKA.API.csproj" />
    <ProjectReference Include="..\WEB_453502_ARESHCHANKA.UI\WEB_453502_ARESHCHANKA.UI.csproj" />
    <ProjectReference Include="..\WEB_453502_ARESHCHANKA.Domain\WEB_453502_ARESHCHANKA.Domain.csproj" />
  </ItemGroup>

</Project>
```

## 4. Задание №1. Тестирование контроллера

Тестируется метод `BookController.Index`:

```csharp
[HttpGet("Catalog/{category?}", Name = "catalog")]
public async Task<IActionResult> Index(string? category, int pageNo = 1)
{
    ViewBag.CurrentCategoryNormalizedName = category;
    var isAjaxRequest = Request.IsAjaxRequest();

    if (!isAjaxRequest)
    {
        var categoryResponse = await _categoryService.GetCategoryListAsync();

        if (!categoryResponse.Successfull)
        {
            return NotFound(categoryResponse.ErrorMessage);
        }

        ViewBag.Categories = categoryResponse.Data;

        var currentCategory = category == null
            ? "Все книги"
            : categoryResponse.Data?
                .FirstOrDefault(c => c.NormalizedName == category)?.Name
                ?? "Все книги";

        ViewBag.CurrentCategory = currentCategory;
    }

    var bookResponse = await _bookService.GetBookListAsync(category, pageNo);

    if (!bookResponse.Successfull)
    {
        return NotFound(bookResponse.ErrorMessage);
    }

    var listModel = bookResponse.Data ?? new ListModel<Book>();

    if (isAjaxRequest)
    {
        return PartialView("_ListPartial", listModel);
    }

    return View(listModel);
}
```

Для AJAX-запроса категории не запрашиваются: частичному представлению они не нужны. Тесты контроллера выполняют обычный запрос, поэтому проверяют полный сценарий с категориями.

### 4.1. Создание контроллера с подставными сервисами

В тестах применяется NSubstitute:

```csharp
var bookService = Substitute.For<IBookService>();
var categoryService = Substitute.For<ICategoryService>();
```

Контроллер создаётся с `DefaultHttpContext`, потому что метод обращается к `Request.IsAjaxRequest()`:

```csharp
private static BookController CreateController(
    IBookService bookService,
    ICategoryService categoryService)
{
    return new BookController(bookService, categoryService)
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        }
    };
}
```

`DefaultHttpContext` не содержит заголовка `X-Requested-With`, поэтому `IsAjaxRequest()` возвращает `false` и выполняется полная ветка контроллера.

### 4.2. Тест: ошибка получения категорий

```csharp
categoryService
    .GetCategoryListAsync()
    .Returns(Task.FromResult(
        ResponseData<List<Category>>.Error("Категории недоступны")));

var result = await controller.Index(null);

var notFound = Assert.IsType<NotFoundObjectResult>(result);
Assert.Equal("Категории недоступны", notFound.Value);
await bookService.DidNotReceive().GetBookListAsync(
    Arg.Any<string?>(),
    Arg.Any<int>());
```

Проверяется:

- результат именно `NotFoundObjectResult`;
- в ответ передано сообщение сервиса;
- список книг не запрашивался, потому что выполнение остановилось раньше.

### 4.3. Тест: ошибка получения книг

Категории возвращаются успешно, книги — с ошибкой:

```csharp
bookService
    .GetBookListAsync(Arg.Any<string?>(), Arg.Any<int>())
    .Returns(Task.FromResult(
        ResponseData<ListModel<Book>>.Error("Книги недоступны")));

var result = await controller.Index("fantasy");

var notFound = Assert.IsType<NotFoundObjectResult>(result);
Assert.Equal("Книги недоступны", notFound.Value);
```

### 4.4. Тест: успешный сценарий

Проверяется, что:

- список категорий попал в `ViewData["Categories"]`;
- имя текущей категории попал в `ViewData["CurrentCategory"]`;
- в представление передана модель `ListModel<Book>`.

```csharp
var view = Assert.IsType<ViewResult>(result);

Assert.Same(categories, controller.ViewData["Categories"]);
Assert.Equal("Фантастика", controller.ViewData["CurrentCategory"]);
Assert.Same(listModel, view.Model);
```

`Assert.Same` проверяет, что это тот же объект, а не только равное значение. Для `ViewData` это важно: контроллер не должен создавать копию списка категорий.

### 4.5. Тест: имя текущей категории

Используется `Theory` с двумя наборами данных:

```csharp
[Theory]
[InlineData(null, "Все книги")]
[InlineData("fantasy", "Фантастика")]
public async Task Index_SetsCurrentCategory(
    string? category,
    string expectedCategory)
```

Если категория не указана, выводится `Все книги`. Если указана `fantasy`, контроллер находит категорию по `NormalizedName` и передаёт её русское имя.

`Все книги` — значение, принятое в проекте. Методичка использует `Все`; смысл проверки тот же.

## 5. Задание №2. Тестирование логики API

В методичке тестируется `ProductService` проекта API. В проекте список книг формирует обработчик `GetListOfBooksHandler`:

```csharp
public sealed record GetListOfBooks(
    string? CategoryNormalizedName,
    int PageNo = 1,
    int PageSize = 3) : IRequest<ResponseData<ListModel<Book>>>;

public class GetListOfBooksHandler(AppDbContext db)
    : IRequestHandler<GetListOfBooks, ResponseData<ListModel<Book>>>
{
    private readonly int _maxPageSize = 20;

    public async Task<ResponseData<ListModel<Book>>> Handle(
        GetListOfBooks request,
        CancellationToken cancellationToken)
    {
        var pageSize = Math.Clamp(request.PageSize, 1, _maxPageSize);
        var pageNo = Math.Max(request.PageNo, 1);

        var query = db.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.CategoryNormalizedName))
        {
            query = query.Where(b => b.Category != null
                && b.Category.NormalizedName == request.CategoryNormalizedName);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        if (totalPages > 0 && pageNo > totalPages)
        {
            return ResponseData<ListModel<Book>>.Error("Страница не найдена");
        }

        var items = await query
            .OrderBy(b => b.Id)
            .Skip((pageNo - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var listModel = new ListModel<Book>
        {
            Items = items,
            CurrentPage = pageNo,
            TotalPages = totalPages
        };

        return ResponseData<ListModel<Book>>.Success(listModel);
    }
}
```

В проекте есть две реализации списка. Активный endpoint `GET /api/books/{category?}` в `Features/GetAllBooks.cs` использует собственную функцию `GetBooksAsync`, потому что ЛР №4 (п. 3.13.5) требует не применять Mediator в вертикальном срезе списка. Обработчик `GetListOfBooksHandler` реализует обязательный п. 3.10 ЛР №4 и является сервисным слоем API; именно он тестируется в этой работе.

Обе реализации используют одинаковые правила: страница по умолчанию 1, размер страницы 3, максимум 20, фильтр по `NormalizedName`, ошибка при номере страницы больше общего количества. Поэтому тесты обработчика проверяют ту же логику пагинации, что и активный endpoint.

### 5.1. SQLite in-memory

Контекст создаётся на соединении `Data Source=:memory:`:

```csharp
var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlite(connection)
    .Options;

var context = new AppDbContext(options);
context.Database.EnsureCreated();
```

Соединение остаётся открытым на время теста: база SQLite in-memory существует, пока живо соединение. Контекст и соединение освобождаются через `using`.

Тестовые данные:

- 7 книг;
- 4 из них относятся к категории `fantasy`;
- 3 — к категории `detective`;
- у каждой книги уникальное имя `Book 0`, `Book 1` и т. д.

### 5.2. Первая страница по умолчанию

```csharp
var result = await handler.Handle(
    new GetListOfBooks(null),
    CancellationToken.None);

Assert.True(result.Successfull);
Assert.Equal(1, result.Data.CurrentPage);
Assert.Equal(3, result.Data.Items.Count);
Assert.Equal(3, result.Data.TotalPages);
Assert.Equal("Book 0", result.Data.Items[0].Name);
```

По умолчанию `PageNo = 1`, `PageSize = 3`. Для 7 книг получается 3 страницы. Первым элементом идёт `Book 0`, потому что сортировка выполняется по `Id`.

### 5.3. Выбор заданной страницы

```csharp
var result = await handler.Handle(
    new GetListOfBooks(null, 2, 3),
    CancellationToken.None);

Assert.Equal(2, result.Data.CurrentPage);
Assert.Equal(3, result.Data.Items.Count);
Assert.Equal("Book 3", result.Data.Items[0].Name);
```

На второй странице первым идёт `Book 3`, потому что сортировка выполняется по `Id`, а нумерация тестовых книг начинается с нуля.

### 5.4. Фильтрация по категории

```csharp
var result = await handler.Handle(
    new GetListOfBooks("fantasy", 1, 3),
    CancellationToken.None);

Assert.Equal(2, result.Data.TotalPages);
Assert.All(result.Data.Items, book => Assert.Equal(1, book.CategoryId));
```

В категории `fantasy` четыре книги, поэтому при размере страницы 3 получается 2 страницы, а все элементы принадлежат категории с `Id = 1`.

### 5.5. Ограничение размера страницы

```csharp
[Theory]
[InlineData(3, 3)]
[InlineData(100, 20)]
public async Task Handler_LimitsPageSize(int requestedPageSize, int expectedCount)
```

Даже если клиент передал `pageSize=100`, обработчик возвращает не больше 20 книг. Ограничение задано в `_maxPageSize = 20`, как и в ЛР №4.

### 5.6. Номер страницы больше общего количества

```csharp
var result = await handler.Handle(
    new GetListOfBooks(null, 99, 3),
    CancellationToken.None);

Assert.False(result.Successfull);
Assert.NotNull(result.ErrorMessage);
```

При 7 книгах и размере страницы 3 существует только 3 страницы. Запрос страницы 99 возвращает `Successfull = false` и сообщение `Страница не найдена`.

Endpoint API при этом отвечает `200 OK` с объектом `ResponseData`, у которого `successfull = false`. UI-контроллер видит `Successfull = false` и возвращает `404`. Такое поведение соответствует требованию методички.

## 6. xUnit: Fact, Theory и Assert

### 6.1. Fact и Theory

`[Fact]` — тест без параметров, который всегда проверяет один сценарий.

`[Theory]` — тест с набором данных. В проекте используются `[InlineData]`:

```csharp
[Theory]
[InlineData(null, "Все книги")]
[InlineData("fantasy", "Фантастика")]
```

Другие источники данных:

- `[ClassData(typeof(DataSource))]` — класс реализует `IEnumerable<object[]>`;
- `[MemberData(nameof(DataSource.GetTestData), MemberType = typeof(DataSource))]` — метод возвращает `IEnumerable<object[]>`.

### 6.2. Использованные утверждения

- `Assert.IsType<T>(result)` — проверяет точный тип результата;
- `Assert.Equal(expected, actual)` — проверяет равенство;
- `Assert.NotEqual` — проверяет неравенство;
- `Assert.True` / `Assert.False` — проверяют логическое условие;
- `Assert.NotNull` / `Assert.Null` — проверяют ссылку;
- `Assert.Same` / `Assert.NotSame` — проверяют идентичность объектов;
- `Assert.All` — применяет утверждение ко всем элементам коллекции;
- `Assert.Contains` / `Assert.DoesNotContain` — проверяют наличие элемента или подстроки;
- `Assert.InRange` / `Assert.NotInRange` — проверяют диапазон;
- `Assert.Throws<T>` / `Assert.ThrowsAsync<T>` — проверяют исключение;
- `Assert.IsAssignableFrom<T>` — проверяет тип с учётом наследования;
- `Assert.Empty` / `Assert.NotEmpty` — проверяют коллекцию.

## 7. NSubstitute

### 7.1. Создание имитации

```csharp
var bookService = Substitute.For<IBookService>();
var categoryService = Substitute.For<ICategoryService>();
```

Для интерфейсов создаётся прокси-объект, который реализует интерфейс. Для классов NSubstitute может создать имитацию, если методы виртуальные.

### 7.2. Настройка возвращаемого значения

```csharp
categoryService
    .GetCategoryListAsync()
    .Returns(Task.FromResult(
        ResponseData<List<Category>>.Success(categories)));
```

### 7.3. Проверка вызова

```csharp
await bookService.DidNotReceive().GetBookListAsync(
    Arg.Any<string?>(),
    Arg.Any<int>());
```

`Arg.Any<T>()` означает «любое значение». Проверяется, что метод не вызывался.

Другие варианты:

```csharp
await bookService.Received(1).GetBookListAsync("fantasy", 1);
bookService.DidNotReceive().GetBookByIdAsync(Arg.Any<int>());
```

## 8. Запуск тестов

Через CLI:

```powershell
dotnet test WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj
```

Через Visual Studio:

1. Открыть `Test` → `Test Explorer`.
2. Собрать решение.
3. Нажать `Run All Tests`.

Ожидаемый результат:

```text
Пройден! : не пройдено 0, пройдено 11, пропущено 0, всего 11
```

## 9. Контрольные вопросы

### 9.1. Для чего используют модульные тесты?

Модульные тесты проверяют отдельные классы и методы изолированно от базы данных, сети и других внешних систем. Они нужны, чтобы:

- быстро находить регрессии при изменении кода;
- фиксировать ожидаемое поведение;
- безопасно выполнять рефакторинг;
- документировать правила работы метода;
- уменьшать количество ручных проверок.

### 9.2. Что означает шаблон AAA?

AAA — Arrange, Act, Assert:

- **Arrange** — подготовка объектов, имитаций и входных данных;
- **Act** — вызов тестируемого метода;
- **Assert** — проверка результата утверждениями.

В тестах проекта эти три части разделены пустыми строками.

### 9.3. Для чего используется библиотека NSubstitute?

NSubstitute создаёт имитации интерфейсов и классов. С её помощью можно:

- подменить реальный сервис;
- задать возвращаемое значение;
- проверить, вызывался ли метод и с какими аргументами.

Это позволяет тестировать контроллер без реального API, базы данных и Keycloak.

### 9.4. Как в xUnit проверить, что значение типа int верно?

```csharp
Assert.Equal(3, result.Data.Items.Count);
Assert.True(result.Successfull);
Assert.InRange(result.Data.CurrentPage, 1, 3);
```

Для сообщения об ошибке можно добавить третий параметр:

```csharp
Assert.Equal(3, actual, "Ожидалось три элемента");
```

### 9.5. Как протестировать значение, передаваемое во ViewData?

`ViewData` — словарь. Значение получается по ключу:

```csharp
Assert.Equal("Фантастика", controller.ViewData["CurrentCategory"]);
Assert.Same(categories, controller.ViewData["Categories"]);
```

Если значение должно быть объектом конкретного типа:

```csharp
var model = Assert.IsType<ListModel<Book>>(controller.ViewData["Model"]);
```

`ViewBag` — динамическая обёртка над `ViewData`, поэтому проверка выполняется через `ViewData`.

### 9.6. Как в xUnit проверить, что метод генерирует исключение?

Синхронный код:

```csharp
Assert.Throws<InvalidOperationException>(() => service.Method());
```

Асинхронный код:

```csharp
await Assert.ThrowsAsync<InvalidOperationException>(
    async () => await service.MethodAsync());
```

Если исключение не должно возникать:

```csharp
Assert.DoesNotThrow(() => service.Method());
```

### 9.7. Как в NSubstitute создать имитацию метода класса?

Для класса методы должны быть виртуальными:

```csharp
public class PriceCalculator
{
    public virtual decimal Calculate(decimal price)
    {
        return price;
    }
}

var calculator = Substitute.For<PriceCalculator>();
calculator.Calculate(100).Returns(90m);
```

Для интерфейса:

```csharp
var service = Substitute.For<IBookService>();
service.GetBookListAsync(null, 1)
    .Returns(Task.FromResult(ResponseData<ListModel<Book>>.Success(model)));
```

## 10. Источники

- Методичка `9_Модульное тестирование(4).V02.pdf`, разделы 2–3, контрольные вопросы с. 7.
- Microsoft Learn: Unit testing C# with xUnit — https://learn.microsoft.com/dotnet/core/testing/unit-testing-with-dotnet-test
- xUnit documentation — https://xunit.net/
- NSubstitute documentation — https://nsubstitute.github.io/help/getting-started/
- Microsoft Learn: EF Core testing without the database — https://learn.microsoft.com/ef/core/testing/testing-without-the-database
- Microsoft Learn: SQLite in-memory testing — https://learn.microsoft.com/ef/core/testing/testing-without-the-database#sqlite-in-memory
- Metanit: Модульное тестирование ASP.NET Core — https://metanit.com/sharp/aspnet5/22.2.php

## 11. Связь с другими лабораторными

- ЛР №3 создала `ResponseData`, `ListModel` и сервисы каталога.
- ЛР №4 создала API, PostgreSQL и пагинацию.
- ЛР №8 добавила Hybrid Cache и изменила маршрут каталога на `/Catalog`.
- ЛР №9 добавила проект тестов и проверки контроллера и обработчика списка книг.
- ЛР №10 использует этот же проект как исходный и добавляет Serilog и Middleware.
