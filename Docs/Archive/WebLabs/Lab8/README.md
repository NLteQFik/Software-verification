# Лабораторная работа №8. Маршрутизация, кэширование и сессия

Отдельный README по ЛР №8. Основные темы: атрибутная маршрутизация, Redis + Hybrid Cache, корзина в сессии и сервис `Cart`.

> После ЛР №12 `GET /api/books` и страница `/Catalog` требуют авторизации. Изменение описано в `Docs/Lab12/README.md`.

## 1. Цель работы

Познакомиться с системой маршрутизации ASP.NET Core, кэшированием ответов API и механизмом сессии на примере корзины заказов.

Источник: методичка `8_Маршрутизация_передача состояния.V03.pdf`, разделы 3.2–3.5, контрольные вопросы на с. 9.

## 2. Что реализовано

- каталог доступен по `/Catalog` и `/Catalog/{категория}`;
- именованный атрибутный маршрут `catalog`;
- Redis в Docker;
- Hybrid Cache для списка книг;
- сброс кэша по тегу `books` после изменения книг;
- `Cart` и `CartItem` в Domain;
- `SessionCart` — корзина в сессии;
- `CartController` — добавление, удаление, очистка;
- `CartViewComponent` — корзина в меню;
- `GET /api/books/{id}` доступен любому авторизованному пользователю;
- запись книг остаётся только для `POWER-USER`.

## 3. Маршрутизация каталога

`BookController.Index`:

```csharp
[HttpGet("Catalog/{category?}", Name = "catalog")]
public async Task<IActionResult> Index(string? category, int pageNo = 1)
```

Работают:

```text
/Catalog
/Catalog/fantasy
/Catalog/fantasy?pageNo=2
```

Старый `/Book` после этого не используется.

Ссылки:

- `_MenuPartial` — `asp-route="catalog"`;
- `_CategoryFilterPartial` — `asp-route="catalog"`;
- `PagerTagHelper` — `GetPathByName("catalog", ...)`;
- `CartController` fallback — `RedirectToRoute("catalog")`.

Именованные маршруты корзины:

```text
cart-add
cart-remove
cart-clear
```

### Статический сегмент

В маршруте `Catalog/{category?}` сегмент `Catalog` статический, `{category?}` — необязательный параметр.

### Ограничения

Примеры:

```csharp
[HttpGet("Catalog/{category:alpha}")]
[HttpGet("Books/{id:int}")]
```

- `int`;
- `alpha`;
- `min`;
- `max`;
- `range`;
- `length`;
- `regex`;
- пользовательские `IRouteConstraint`.

## 4. Redis и Hybrid Cache

### 4.1. Docker

В `compose.yaml`:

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

Том:

```yaml
redis_data:
  driver: local
```

### 4.2. API

Пакеты:

- `Microsoft.Extensions.Caching.Hybrid`;
- `Microsoft.Extensions.Caching.StackExchangeRedis`.

`appsettings.json`:

```json
"ConnectionStrings": {
  "Postgres": "...",
  "Redis": "localhost:6379"
}
```

`Program.cs`:

```csharp
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.InstanceName = "labs_";
    options.Configuration =
        builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
});

builder.Services.AddHybridCache();
```

### 4.3. Кэширование списка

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

Время жизни:

- 0–30 секунд — локальный кэш;
- 30–60 секунд — Redis;
- после 60 секунд — PostgreSQL.

### 4.4. Инвалидация

После создания, обновления и удаления книги:

```csharp
await cache.RemoveByTagAsync("books", cancellationToken);
```

Кэш сбрасывается в:

- `Features/AddNewBook.cs`;
- `EndPoints/BookEndpoints.cs` — `PUT`;
- `EndPoints/BookEndpoints.cs` — `DELETE`.

## 5. Domain: Cart

`Domain/Entities/CartItem.cs`:

```csharp
public class CartItem
{
    public Book Item { get; set; } = null!;
    public int Count { get; set; }
}
```

`Domain/Entities/Cart.cs`:

```csharp
public class Cart
{
    public Dictionary<int, CartItem> CartItems { get; set; } = new();

    public int Count => CartItems.Sum(item => item.Value.Count);

    public decimal TotalPrice => CartItems.Sum(
        item => item.Value.Item.Price * item.Value.Count);

    public virtual void AddToCart(Book book)
    {
        if (CartItems.TryGetValue(book.Id, out var item))
        {
            item.Count++;
            return;
        }

        CartItems[book.Id] = new CartItem
        {
            Item = book,
            Count = 1
        };
    }

    public virtual void RemoveItems(int id)
    {
        CartItems.Remove(id);
    }

    public virtual void ClearAll()
    {
        CartItems.Clear();
    }
}
```

Методы `virtual` нужны для `SessionCart`.

## 6. Сессия

В `Program.cs` UI:

```csharp
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
```

```csharp
app.UseSession();
```

`Extensions/SessionExtensions.cs`:

```csharp
public static void Set<T>(this ISession session, string key, T value)
{
    session.SetString(key, JsonSerializer.Serialize(value));
}

public static T? Get<T>(this ISession session, string key)
{
    var value = session.GetString(key);

    return value is null ? default : JsonSerializer.Deserialize<T>(value);
}
```

`SessionCart`:

```csharp
public class SessionCart : Cart
{
    private const string CartKey = "cart";
    private readonly ISession _session;

    public SessionCart(ISession session)
    {
        _session = session;
    }

    public override void AddToCart(Book book)
    {
        base.AddToCart(book);
        Save();
    }

    public override void RemoveItems(int id)
    {
        base.RemoveItems(id);
        Save();
    }

    public override void ClearAll()
    {
        base.ClearAll();
        Save();
    }

    public static Cart GetCart(IServiceProvider services)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var session = accessor.HttpContext?.Session
            ?? throw new InvalidOperationException("Session is not available");

        var stored = session.Get<Cart>(CartKey);
        var cart = new SessionCart(session);

        if (stored?.CartItems is not null)
        {
            cart.CartItems = stored.CartItems;
        }

        return cart;
    }

    private void Save()
    {
        _session.Set(CartKey, this);
    }
}
```

Регистрация в `HostingExtensions`:

```csharp
builder.Services.AddScoped<Cart>(sp => SessionCart.GetCart(sp));
```

## 7. CartController

```csharp
[Authorize]
public class CartController : Controller
{
    private readonly IBookService _bookService;
    private readonly Cart _cart;

    public CartController(IBookService bookService, Cart cart)
    {
        _bookService = bookService;
        _cart = cart;
    }

    [Route("[controller]/add/{id:int}", Name = "cart-add")]
    public async Task<IActionResult> Add(int id, string? returnUrl)
    {
        var response = await _bookService.GetBookByIdAsync(id);

        if (response.Successfull && response.Data is not null)
        {
            _cart.AddToCart(response.Data);
        }

        return RedirectToLocal(returnUrl);
    }
}
```

Также есть `Remove` и `Clear`.

`RedirectToLocal`:

- проверяет `Url.IsLocalUrl(returnUrl)`;
- иначе ведёт на маршрут `catalog`.

## 8. CartViewComponent и меню

`ViewComponents/CartViewComponent.cs`:

```csharp
public class CartViewComponent : ViewComponent
{
    private readonly Cart _cart;

    public CartViewComponent(Cart cart)
    {
        _cart = cart;
    }

    public IViewComponentResult Invoke()
    {
        return View(_cart);
    }
}
```

`Views/Shared/Components/Cart/Default.cshtml`:

- кнопка с общей суммой и количеством;
- выпадающий список книг;
- количество и сумма каждой книги;
- удаление;
- очистка;
- «Корзина пуста».

Компонент выводится в `_UserInfoPartial` только для авторизованного пользователя.

## 9. Изменение доступа к книге по Id

В `BookEndpoints`:

```csharp
group.MapGet("/{id:int}", GetBookById)
    .RequireAuthorization();

group.MapPut("/{id:int}", UpdateBook)
    .RequireAuthorization("admin");

group.MapDelete("/{id:int}", DeleteBook)
    .RequireAuthorization("admin");
```

Причина: обычный авторизованный пользователь должен получить книгу по Id, чтобы добавить её в корзину. Запись остаётся админской.

Проверка:

```text
GET /api/books/1 без токена       -> 401
GET /api/books/1 с токеном user   -> 200
GET /api/books/1 с токеном admin  -> 200
```

## 10. Теоретическая часть и контрольные вопросы

### 10.1. Механизмы сохранения состояния

**Вопрос 1. Какие еще механизмы, кроме сессии, есть в ASP.NET Core для сохранения состояний?**

- cookies;
- query string;
- route data;
- скрытые поля формы;
- `ViewData`, `ViewBag`, `TempData`;
- кэш в памяти;
- распределённый кэш;
- база данных;
- файлы;
- JWT claims;
- localStorage/sessionStorage.

### 10.2. Где хранится сессия

**Вопрос 2. Где хранятся данные сессии?**

На сервере — в `IDistributedCache` (память, Redis, SQL Server). В cookie клиента хранится только идентификатор сессии.

### 10.3. Время жизни сессии

**Вопрос 3. Сколько времени хранятся данные в сессии?**

Определяется `IdleTimeout` и cookie. В проекте — 30 минут бездействия.

### 10.4. Cookie: чтение и запись

**Вопрос 4. Как прочитать/записать данные Cookie?**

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

### 10.5. Время жизни Cookie

**Вопрос 5. Сколько времени хранятся данные Cookie?**

Зависит от `Expires`/`Max-Age`. Без них cookie сессионная — до закрытия браузера. Cookie аутентификации имеют свой срок.

### 10.6. Распределённый кэш

**Вопрос 6. Какие преимущества дает распределенный кэш?**

- общий кэш для нескольких экземпляров приложения;
- масштабирование;
- сохранение данных между перезапусками процесса;
- единые данные для всех экземпляров.

### 10.7. Статический сегмент

**Вопрос 7. Что такое «Статический сегмент маршрута»?**

Постоянная часть URL, например `Catalog` в `Catalog/{category?}`.

### 10.8. Сегмент в контроллере

**Вопрос 8. Как в контроллере получить значение сегмента маршрута?**

Через параметр:

```csharp
public IActionResult Index(string? category)
```

или:

```csharp
var category = RouteData.Values["category"]?.ToString();
```

или `[FromRoute]`.

### 10.9. Сегмент в `<a>`

**Вопрос 9. Как в теге `<a>` с помощью tag-helper указать значение сегмента маршрута?**

```cshtml
<a asp-route="catalog"
   asp-route-category="@category"
   asp-route-pageNo="@pageNo">Страница</a>
```

### 10.10. Регистрация маршрута в Program

**Вопрос 10. Как зарегистрировать маршрут в классе Program?**

```csharp
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
```

Атрибутные маршруты регистрируются автоматически через `MapControllers()`.

### 10.11. Атрибутный маршрут

**Вопрос 11. Как зарегистрировать маршрут с помощью атрибутов?**

```csharp
[HttpGet("Catalog/{category?}", Name = "catalog")]
public IActionResult Index(string? category)
```

### 10.12. Ограничения маршрута

**Вопрос 12. Что такое ограничения (constraints) маршрута?**

Правила соответствия сегмента:

- `{id:int}`;
- `{category:alpha}`;
- `{id:min(1)}`;
- `{id:range(1,100)}`;
- `{slug:regex(...)}`.

### 10.13. Получение адреса endpoint

**Вопрос 13. Как получить адрес конечной точки в коде контроллера или в представлении?**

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

В представлении — tag-helpers `asp-route`, `asp-controller`, `asp-action`, `asp-page`.

## 11. Проверка

1. Запустить Redis, PostgreSQL, Keycloak, API и UI.
2. Открыть `/Catalog` и `/Catalog/fantasy`.
3. Проверить ссылки меню и пейджера.
4. Проверить Redis:

```powershell
docker exec redis redis-cli ping
docker exec redis redis-cli keys "*"
```

5. Создать/обновить/удалить книгу и убедиться, что список сразу обновляется.
6. Войти пользователем.
7. Добавить книгу в корзину.
8. Проверить сумму/количество в меню.
9. Удалить книгу и очистить корзину.
10. Проверить, что анонимный пользователь перенаправляется на Keycloak.
11. Проверить API:

```text
GET /api/books/1 без токена -> 401
GET /api/books/1 с user     -> 200
GET /api/books/1 с admin    -> 200
```

## 12. Источники

- Методичка `8_Маршрутизация_передача состояния.V03.pdf`, разделы 3.2–3.5, контрольные вопросы с. 9.
- Microsoft Learn: Routing — https://learn.microsoft.com/aspnet/core/fundamentals/routing
- Microsoft Learn: Attribute routing — https://learn.microsoft.com/aspnet/core/mvc/controllers/routing
- Microsoft Learn: Route constraints — https://learn.microsoft.com/aspnet/core/fundamentals/routing#route-constraints
- Microsoft Learn: Hybrid Cache — https://learn.microsoft.com/aspnet/core/performance/caching/hybrid
- Microsoft Learn: Distributed caching — https://learn.microsoft.com/aspnet/core/performance/caching/distributed
- Microsoft Learn: Session and app state — https://learn.microsoft.com/aspnet/core/fundamentals/app-state
- Redis documentation — https://redis.io/docs/latest/
- LinkGenerator API — https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.routing.linkgenerator
- Dependency injection — https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection
- Bootstrap 5.3: Dropdowns — https://getbootstrap.com/docs/5.3/components/dropdowns/

## 13. Связь с другими лабораторными

- ЛР №3 создала `ResponseData`, `ListModel` и сервисы.
- ЛР №4 создала API и PostgreSQL.
- ЛР №5 добавила файлы.
- ЛР №6 добавила аутентификацию и `[Authorize]`.
- ЛР №7 добавила Tag Helper и AJAX.
- ЛР №8 связала маршрутизацию, кэш и сессию в единый сценарий.
