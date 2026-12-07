# Лабораторная работа №5. Razor Pages. Передача файлов

Отдельный README по ЛР №5. Основной упор — Razor Pages, область `Admin`, скаффолдинг, загрузка файлов в API и удаление изображений.

## 1. Цель работы

Познакомиться со страницами Razor, создать страницы администратора в области `Admin`, научиться передавать файлы из браузера в MVC-приложение и из MVC-приложения в REST API.

Источник: методичка `5_Razor Pages. Передача файлов(4).V03.pdf`, разделы 3.1–4.5, контрольные вопросы на с. 7.

## 2. Что реализовано

### Страницы администратора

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

- `Areas/Admin/Pages/Index.cshtml` — вход в администрирование;
- `Books/Index` — список книг с изображениями, иконками и пагинацией;
- `Books/Create` — создание книги с изображением;
- `Books/Edit` — редактирование и замена изображения;
- `Books/Details` — карточка книги;
- `Books/Delete` — подтверждение удаления.

В финальном проекте все Razor Pages административной области защищены политикой `admin` (ЛР №6).

### API для файлов

- `Use-Cases/SaveImage.cs`;
- `Use-Cases/DeleteImage.cs`;
- `Services/ImageFileValidator.cs`;
- `Features/AddNewBook.cs`;
- `EndPoints/BookEndpoints.cs`.

`SaveImage`:

- получает `IFormFile`;
- проверяет расширение;
- сохраняет файл в `wwwroot/Images`;
- генерирует имя `Guid.NewGuid():N` + расширение;
- возвращает абсолютный URL.

`DeleteImage`:

- принимает URL;
- проверяет, что путь начинается с `/Images/`;
- извлекает имя файла;
- удаляет файл из `wwwroot/Images`.

### UI

- `Services/BookService/ApiBookService.cs` — отправляет `MultipartFormDataContent`;
- `Views/Shared/_UserInfoPartial.cshtml` — меню пользователя;
- `Services/FileService/LocalFileService.cs` — сохранение аватара пользователя (добавлено в ЛР №6).

## 3. Как это подключается

### 3.1. Регистрация Razor Pages

В `Program.cs` UI:

```csharp
builder.Services.AddRazorPages();
```

В конвейере:

```csharp
app.MapRazorPages();
```

В финальном проекте:

```csharp
app.MapRazorPages()
    .RequireAuthorization("admin");
```

### 3.2. Область Admin

Файлы в `Areas/Admin/Pages` автоматически получают URL с префиксом `/Admin`.

Примеры:

```text
/Admin
/Admin/Books
/Admin/Books/Create
/Admin/Books/Edit/1
```

`_ViewImports.cshtml` и `_ViewStart.cshtml` лежат в `Areas/Admin/Pages`, поэтому применяются ко всем страницам области.

### 3.3. Скаффолдинг

Использовался временный `TempDbContext` с SQLite:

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

Команда:

```powershell
dotnet aspnet-codegenerator razorpage -m Book -dc TempDbContext -udl -outDir Areas/Admin/Pages/Books --referenceScriptLibraries
```

После генерации:

- модели страниц переписаны на `IBookService` и `ICategoryService`;
- `TempDbContext` удалён;
- временные EF-пакеты удалены из UI.

### 3.4. Передача файла в API

`ApiBookService.CreateBookAsync` и `UpdateBookAsync`:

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

API принимает:

```csharp
[FromForm] string? book
[FromForm] IFormFile? file
```

Группа и endpoint используют `.DisableAntiforgery()`.

### 3.5. Страницы Create/Edit

Модель страницы:

```csharp
[BindProperty]
public Book Book { get; set; } = new();

[BindProperty]
public IFormFile? Image { get; set; }
```

Разметка:

```cshtml
<form method="post" enctype="multipart/form-data">
    <input asp-for="Image" type="file" accept="image/*" class="form-control" />
</form>
```

Необязательный пункт 4.5.1 (показ текущего изображения на странице редактирования) не реализован по решению.

## 4. Теоретическая часть и контрольные вопросы

### 4.1. Что такое Razor Pages?

Razor Pages — сценарий, где страница и её модель лежат рядом:

```text
Edit.cshtml
Edit.cshtml.cs
```

`@page` делает файл страницей, `PageModel` содержит обработчики `OnGet`/`OnPost`.

### 4.2. Чем сценарий Razor Pages отличается от MVC?

**Вопрос 1. Чем сценарий Razor Pages отличается от MVC?**

В MVC запрос обрабатывает контроллер и возвращает представление. В Razor Pages запрос обрабатывает страница через `PageModel`; маршрут определяется расположением файла и директивой `@page`. Razor Pages удобнее для страничных CRUD-сценариев.

### 4.3. Модель страницы

**Вопрос 2. Что такое модель страницы Razor?**

Класс, наследующий `PageModel`. Он содержит свойства данных и обработчики `OnGet`, `OnPost`, `OnGetAsync`, `OnPostAsync`.

Примеры:

- `Areas/Admin/Pages/Books/Index.cshtml.cs`;
- `Create.cshtml.cs`;
- `Edit.cshtml.cs`.

### 4.4. Обработка запросов

**Вопрос 3. Как обрабатываются запросы к страницам Razor?**

Маршрутизация сопоставляет URL с `.cshtml`-файлом, затем вызывается обработчик по HTTP-методу (`OnGet` или `OnPost`). Модель страницы активируется через DI, данные формы привязываются к свойствам.

### 4.5. Доступ к свойствам модели

**Вопрос 4. Как в разметке страницы Razor получить доступ к свойствам модели страницы?**

Через `@Model`:

```cshtml
@Model.Book.Name
```

или через tag-helpers:

```cshtml
<input asp-for="Book.Name" />
```

### 4.6. Привязка формы

**Вопрос 5. Как привязать данные формы к модели страницы?**

Свойство помечается `[BindProperty]`, поля формы создаются через `asp-for`. Имена полей должны совпадать со свойствами модели. Для GET-привязки используется `[BindProperty(SupportsGet = true)]`.

### 4.7. Директива @page

**Вопрос 6. Для чего используется директива @page?**

Превращает `.cshtml` в Razor Page, включает маршрутизацию. Может содержать шаблон:

```cshtml
@page "{id:int}"
```

### 4.8. URL страницы Register

**Вопрос 7. Какой URL будет у страницы Register?**

- `Pages/Register.cshtml` → `/Register`;
- `Areas/Admin/Pages/Register.cshtml` → `/Admin/Register`;
- `@page "{id:int}"` → `/Register/{id}`.

### 4.9. Абсолютный и относительный адрес

**Вопрос 8. Чем отличается адрес страницы `/index` от `./index`?**

`/index` — абсолютный путь от корня сайта. `./index` — относительный путь от текущей страницы/каталога. В Razor Pages для ссылок используются `asp-page` и `asp-route-*`.

### 4.10. Дополнительный сегмент маршрута

**Вопрос 9. Как указать дополнительный сегмент маршрута к странице?**

```cshtml
@page "{id:int}"
```

и параметр обработчика:

```csharp
public IActionResult OnGet(int id)
```

Ссылка:

```cshtml
<a asp-page="./Edit" asp-route-id="@item.Id">Редактировать</a>
```

### 4.11. Статические файлы

**Вопрос 10. Какой Middleware используется для передачи статического контента клиенту?**

`UseStaticFiles()` или `MapStaticAssets()`.

В API используется `UseStaticFiles()`. В UI также добавлен `UseStaticFiles()`, потому что `MapStaticAssets()` не раздаёт файлы, созданные во время работы (аватары).

### 4.12. IFormFile

**Вопрос 11. Какой интерфейс реализует объект, полученный сервером при передаче файла?**

`IFormFile`:

- `FileName`;
- `Length`;
- `ContentType`;
- `OpenReadStream()`;
- `CopyToAsync()`.

### 4.13. FileProvider

**Вопрос 12. Что такое поставщики файлов (FileProvider)?**

Абстракция доступа к файлам для статических файлов. Примеры:

- `PhysicalFileProvider`;
- `ManifestEmbeddedFileProvider`;
- `CompositeFileProvider`.

`IWebHostEnvironment.WebRootFileProvider` — провайдер `wwwroot`.

### 4.14. WebRootPath

**Вопрос 13. Как получить путь к папке `wwwroot`?**

```csharp
var webRoot = env.WebRootPath;
```

Либо `env.WebRootFileProvider`.

В `SaveImageHandler`:

```csharp
var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
var imagesPath = Path.Combine(webRoot, "Images");
```

### 4.15. Представление файла на сервере

**Вопрос 14. Форма передает файл. В каком виде этот файл будет представлен на сервере?**

В виде `IFormFile` с именем, размером, MIME-типом и потоком. Доступен через `Request.Form.Files` или параметр действия/страницы.

### 4.16. enctype

**Вопрос 15. Какой атрибут нужно установить в теге `<form>`, чтобы можно было передавать файлы?**

```html
enctype="multipart/form-data"
```

## 5. Оформление и файлы

- изображения книг сохраняются в API `wwwroot/Images`;
- имена случайные;
- старый файл удаляется при замене и удалении книги;
- `Index` использует `<img src="@book.Image" />`;
- создание/редактирование использует `accept="image/*"` и Bootstrap `form-control`;
- пагинация админки — 3 книги на страницу.

## 6. Проверка

1. Запустить API и UI.
2. Войти администратором.
3. Открыть `/Admin/Books`.
4. Создать книгу с изображением.
5. Проверить файл в `WEB_453502_ARESHCHANKA.API/wwwroot/Images`.
6. Отредактировать книгу с новым изображением.
7. Проверить, что старый файл удалён.
8. Отредактировать без файла — изображение сохраняется.
9. Удалить книгу — файл удаляется.
10. Попробовать загрузить `.txt` — ожидается `400`.

## 7. Источники

- Методичка `5_Razor Pages. Передача файлов(4).V03.pdf`, разделы 3.1–4.5, контрольные вопросы с. 7.
- Microsoft Learn: Razor Pages — https://learn.microsoft.com/aspnet/core/razor-pages/
- Microsoft Learn: Areas — https://learn.microsoft.com/aspnet/core/mvc/controllers/areas
- Microsoft Learn: File uploads — https://learn.microsoft.com/aspnet/core/mvc/models/file-uploads
- Microsoft Learn: Static files — https://learn.microsoft.com/aspnet/core/fundamentals/static-files
- Microsoft Learn: Tag Helpers — https://learn.microsoft.com/aspnet/core/mvc/views/tag-helpers/intro
- Microsoft Learn: dotnet-aspnet-codegenerator — https://learn.microsoft.com/aspnet/core/fundamentals/tools/dotnet-aspnet-codegenerator
- IFormFile API — https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.http.iformfile
- Bootstrap 5.3: Form controls и file input — https://getbootstrap.com/docs/5.3/forms/form-control/#file-input
- Bootstrap 5.3: Cards — https://getbootstrap.com/docs/5.3/components/card/

## 8. Связь с другими лабораторными

- ЛР №4 создала API и сервисы.
- ЛР №6 защитила Razor Pages через Keycloak и добавила аватар пользователя.
- ЛР №7 заменила ручную пагинацию на Tag Helper.
- ЛР №8 изменила маршрут каталога и добавила корзину.
