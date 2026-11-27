# Лабораторная работа №7. Tag Helpers и AJAX

Отдельный README по ЛР №7. Основная тема — пользовательский Tag Helper `Pager`, частичные представления и асинхронная пагинация.

## 1. Цель работы

Познакомиться с Tag Helpers, научиться создавать собственные Tag Helpers, строить HTML через `TagBuilder` и обновлять часть страницы без полной перезагрузки с помощью AJAX.

Источник: методичка `7_ТэгХелперы_Ajax(4).V03.pdf`, разделы 3.1–3.3, контрольные вопросы на с. 4.

## 2. Что реализовано

- `TagHelpers/PagerTagHelper.cs` — Tag Helper `Pager`;
- `Views/Book/_ListPartial.cshtml` — карточки книг и пейджер;
- `Extensions/HttpRequestExtensions.cs` — `IsAjaxRequest()`;
- `Controllers/BookController.cs` — возврат `PartialView` при AJAX;
- `wwwroot/js/site.js` — jQuery `.load()`;
- `Areas/Admin/Pages/Books/Index.cshtml` — пейджер админки;
- регистрация Tag Helper в `_ViewImports.cshtml`.

Старый `Views/Book/_PaginationPartial.cshtml` удалён.

## 3. Tag Helper Pager

### 3.1. Использование

Каталог:

```cshtml
<pager current-page="@Model.CurrentPage"
       total-pages="@Model.TotalPages"
       category="@ViewBag.CurrentCategoryNormalizedName"></pager>
```

Админка:

```cshtml
<pager current-page="@Model.CurrentPage"
       total-pages="@Model.TotalPages"
       admin="true"></pager>
```

### 3.2. Класс

```csharp
[HtmlTargetElement("pager")]
public class PagerTagHelper : TagHelper
{
    private const int WindowSize = 3;

    private readonly LinkGenerator _linkGenerator;
    private readonly IHttpContextAccessor _httpContextAccessor;

    [HtmlAttributeName("current-page")]
    public int CurrentPage { get; set; } = 1;

    [HtmlAttributeName("total-pages")]
    public int TotalPages { get; set; } = 1;

    [HtmlAttributeName("category")]
    public string? Category { get; set; }

    [HtmlAttributeName("admin")]
    public bool Admin { get; set; }

    public PagerTagHelper(
        LinkGenerator linkGenerator,
        IHttpContextAccessor httpContextAccessor)
    {
        _linkGenerator = linkGenerator;
        _httpContextAccessor = httpContextAccessor;
    }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
    }
}
```

Внутри:

- `TagBuilder` для `ul`, `li`, `a`, `span`;
- Bootstrap-классы `pagination`, `page-item`, `page-link`, `active`, `disabled`;
- окно из 3 страниц и многоточия;
- `output.TagName = "nav"` заменяет `pager` на `nav`.

### 3.3. Генерация URL

В финальном проекте каталог использует именованный маршрут `catalog`:

```csharp
_linkGenerator.GetPathByName(
    httpContext,
    endpointName: "catalog",
    values: new { category, pageNo });
```

Для админки:

```csharp
_linkGenerator.GetPathByPage(
    httpContext,
    page: "/Books/Index",
    values: new { area = "Admin", pageNo });
```

В ЛР №7 каталог был MVC-контроллером `/Book`; после ЛР №8 используется `/Catalog`.

### 3.4. Регистрация

В `Views/_ViewImports.cshtml` и `Areas/Admin/Pages/_ViewImports.cshtml`:

```cshtml
@addTagHelper *, WEB_453502_ARESHCHANKA.UI
```

## 4. Частичное представление и AJAX

`Views/Book/Index.cshtml`:

```cshtml
<partial name="_CategoryFilterPartial" />

<div id="book-list">
    <partial name="_ListPartial" model="Model" />
</div>
```

`_ListPartial.cshtml` содержит карточки и пейджер.

`BookController.Index`:

```csharp
ViewBag.CurrentCategoryNormalizedName = category;

var listModel = bookResponse.Data ?? new ListModel<Book>();

if (Request.IsAjaxRequest())
{
    return PartialView("_ListPartial", listModel);
}
```

`Extensions/HttpRequestExtensions.cs`:

```csharp
public static bool IsAjaxRequest(this HttpRequest request)
{
    return string.Equals(
        request.Headers["X-Requested-With"].ToString(),
        "XMLHttpRequest",
        StringComparison.OrdinalIgnoreCase);
}
```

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

jQuery `.load()` отправляет GET с заголовком `X-Requested-With: XMLHttpRequest`; контроллер возвращает частичное представление, и заменяется только `#book-list`.

Фильтр категорий остаётся обычными ссылками и перезагружает страницу полностью.

Админский пейджер использует Tag Helper, но не AJAX: ссылки ведут на `/Admin/Books?pageNo=N` и перезагружают страницу.

## 5. Теоретическая часть и контрольные вопросы

### 5.1. Что такое Tag Helper?

**Вопрос 1. Что такое tag-helper?**

Серверный компонент Razor, который обрабатывает HTML-тег при рендеринге: меняет имя тега, атрибуты, содержимое или подавляет вывод. В проекте `pager` превращается в `nav` с Bootstrap-пагинацией.

### 5.2. Tag Helpers формы

**Вопрос 2. Какие tag-helpers тега `<form>` вы знаете?**

- `asp-action`;
- `asp-controller`;
- `asp-area`;
- `asp-route-*`;
- `asp-page`;
- `asp-page-handler`;
- `asp-antiforgery`;
- `asp-fragment`.

### 5.3. Tag Helpers ссылки

**Вопрос 3. Какие tag-helpers тега `<a>` вы знаете?**

- `asp-action`;
- `asp-controller`;
- `asp-area`;
- `asp-route`;
- `asp-route-*`;
- `asp-page`;
- `asp-page-handler`;
- `asp-protocol`;
- `asp-host`;
- `asp-fragment`.

### 5.4. Регистрация

**Вопрос 4. Как зарегистрировать использование Tag-helper в проекте?**

В `_ViewImports.cshtml`:

```cshtml
@addTagHelper *, WEB_453502_ARESHCHANKA.UI
```

`*` означает все Tag Helpers из сборки.

### 5.5. Определение AJAX

**Вопрос 5. Как определить, что запрос был выполнен по технологии Ajax?**

По заголовку:

```text
X-Requested-With: XMLHttpRequest
```

В проекте — `Request.IsAjaxRequest()`.

### 5.6. Частичное представление из контроллера

**Вопрос 6. Может ли MVC контроллер вернуть частичное представление?**

Да:

```csharp
return PartialView("_ListPartial", model);
```

### 5.7. Ответ без тела

**Вопрос 7. Может ли MVC контроллер вернуть ответ без тела сообщения?**

Да:

```csharp
return NoContent();
```

или:

```csharp
return StatusCode(204);
```

Также существует `EmptyResult`.

### 5.8. Ответ, не являющийся представлением

**Вопрос 8. Приведите пример, когда контроллер возвращает ответ, не являющийся представлением.**

```csharp
return Json(new { name = "Book" });
```

```csharp
return File(bytes, "image/jpeg");
```

```csharp
return RedirectToAction("Index");
```

### 5.9. Смена тега

**Вопрос 9. Можно ли с помощью tag-helper поменять тег элемента?**

Да:

```csharp
output.TagName = "nav";
```

В `PagerTagHelper` исходный `<pager>` заменяется на `<nav>`.

### 5.10. URL конечной точки

**Вопрос 10. Как в tag-helper получить Url конечной точки?**

Через `LinkGenerator`:

```csharp
_linkGenerator.GetPathByAction(...);
_linkGenerator.GetPathByPage(...);
_linkGenerator.GetPathByName(...);
```

Либо через `IUrlHelper`/`Url.Action`.

## 6. Проверка

1. Открыть `/Catalog`.
2. Убедиться, что пейджер отображается.
3. Открыть `GET /Catalog?pageNo=2` с заголовком `X-Requested-With: XMLHttpRequest`.
4. Убедиться, что ответ не содержит `<html>`.
5. В браузере нажать страницу 2:
   - URL не меняется;
   - заменяется только `#book-list`;
   - карточки и пейджер обновляются.
6. Проверить фильтр `fantasy`:
   - ссылки пейджера сохраняют категорию;
   - AJAX страницы 2 показывает «Дюна».
7. Открыть `/Admin/Books`:
   - пейджер ведёт на `/Admin/Books?pageNo=2`;
   - работает полная перезагрузка.

## 7. Источники

- Методичка `7_ТэгХелперы_Ajax(4).V03.pdf`, разделы 3.1–3.3, контрольные вопросы с. 4.
- Microsoft Learn: Tag Helpers — https://learn.microsoft.com/aspnet/core/mvc/views/tag-helpers/intro
- Microsoft Learn: Authoring Tag Helpers — https://learn.microsoft.com/aspnet/core/mvc/views/tag-helpers/authoring
- TagBuilder API — https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.mvc.rendering.tagbuilder
- LinkGenerator API — https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.routing.linkgenerator
- Microsoft Learn: Partial views — https://learn.microsoft.com/aspnet/core/mvc/views/partial
- jQuery `.load()` — https://api.jquery.com/load/
- Bootstrap 5.3: Pagination — https://getbootstrap.com/docs/5.3/components/pagination/

## 8. Связь с другими лабораторными

- ЛР №3 создала каталог и пагинацию.
- ЛР №4 создала API.
- ЛР №6 добавила авторизацию.
- ЛР №8 изменила маршрут каталога на `/Catalog` и добавила корзину.
