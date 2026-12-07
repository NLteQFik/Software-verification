# Лабораторная работа №6. Аутентификация и авторизация

Отдельный README по ЛР №6. Здесь описаны Keycloak, JWT для API, OIDC для UI, регистрация пользователя и связь теории с кодом.

## 1. Цель работы

Познакомиться с аутентификацией и авторизацией в ASP.NET Core, подключить внешний сервер аутентификации Keycloak, защитить REST API с помощью JWT и ограничить доступ к административным страницам.

Источник: методичка `6_Аутентификация(6)V04.pdf`, разделы 3.1–4.9, контрольные вопросы на с. 34.

## 2. Архитектура

```text
Браузер
  |
  | OIDC, login/logout
  v
UI  ----> Keycloak :8080
  |
  | Bearer access_token
  v
API ----> Keycloak :8080
  |
  v
PostgreSQL
```

- Keycloak выдаёт JWT.
- UI хранит сессию в cookie, access token — в authentication properties.
- API проверяет JWT через JwtBearer.
- PostgreSQL хранит данные приложения; Keycloak использует отдельную базу `keycloak`.

## 3. Keycloak

В `compose.yaml` добавлен сервис `keycloak`, база `keycloak` в PostgreSQL.

Параметры:

| Параметр | Значение |
|---|---|
| Realm | `Areshchanka` |
| Client ID | `AreshchankaUiClient` |
| Client Secret | `AreshchankaUiSecret2026` |
| Роль | `POWER-USER` |
| Администратор | `admin@example.com` / `Admin123!` |
| Обычный пользователь | `user@example.com` / `User123!` |

Настроено:

- вход по email;
- User Profile: удалены `firstName` и `lastName`, добавлен `avatar`;
- маппер `avatar` в ID token, access token, UserInfo;
- маппер ролей Realm в claim `role`;
- `manage-users` для service account клиента;
- redirect URI `https://localhost:7001/signin-oidc`;
- post logout URI `https://localhost:7001/signout-callback-oidc`;
- web origin `https://localhost:7001`.

Клиент confidential, с Client Authentication. Для проверки пароля включён Direct Access Grants, для регистрации — Service Accounts.

Настройки Keycloak хранятся в его базе данных, а не в исходниках. После `docker compose down -v` Realm, клиента, роль и пользователей нужно создавать заново.

## 4. API: JWT Bearer

Пакет:

```text
Microsoft.AspNetCore.Authentication.JwtBearer
```

`appsettings.json` API:

```json
"AuthServer": {
  "Host": "http://localhost:8080",
  "Realm": "Areshchanka"
}
```

`Models/AuthServerData.cs`:

```csharp
internal class AuthServerData
{
    public string Host { get; set; }
    public string Realm { get; set; }
}
```

`Program.cs`:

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

Конвейер:

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

### Доступ к endpoint-ам книг

| Endpoint | Доступ |
|---|---|
| `GET /api/books` | анонимно |
| `GET /api/books/{category}` | анонимно |
| `GET /api/books/{id}` | любой авторизованный |
| `POST /api/books` | `POWER-USER` |
| `PUT /api/books/{id}` | `POWER-USER` |
| `DELETE /api/books/{id}` | `POWER-USER` |

После ЛР №8 `GET /api/books/{id}` разрешён любому авторизованному пользователю, чтобы работала корзина. Запись осталась админской.

> После ЛР №12 `GET /api/books` и каталог UI также требуют авторизации. Изменение описано в `Docs/Lab12/README.md`.

Проверка:

```text
GET /api/books без токена       -> 200
GET /api/books/1 без токена     -> 401
GET /api/books/1 с user token   -> 200
GET /api/books/1 с admin token  -> 200
```

## 5. UI: Cookie + OpenID Connect

Пакеты:

- `Microsoft.AspNetCore.Authentication.OpenIdConnect`;
- `Microsoft.AspNetCore.Authentication.JwtBearer`.

`appsettings.json` UI:

```json
"Keycloak": {
  "Host": "http://localhost:8080",
  "Realm": "Areshchanka",
  "ClientId": "AreshchankaUiClient",
  "ClientSecret": "AreshchankaUiSecret2026"
}
```

`HelperClasses/KeycloakData.cs` описывает настройки.

`Program.cs`:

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

Защита Razor Pages:

```csharp
app.MapRazorPages()
    .RequireAuthorization("admin");
```

`SaveTokens = true` сохраняет access token в cookie-сессии. `MapInboundClaims = false` сохраняет имена claims `preferred_username`, `avatar`, `role`.

## 6. Токены и ITokenAccessor

`Services/Authentication/ITokenAccessor.cs`:

```csharp
public interface ITokenAccessor
{
    Task SetAuthorizationHeaderAsync(HttpClient httpClient, bool isClient);
}
```

`KeycloakTokenAccessor`:

- пользовательский токен берёт через `HttpContext.GetTokenAsync("keycloak", "access_token")`;
- клиентский токен получает через `client_credentials`;
- устанавливает заголовок `Authorization: Bearer <token>`.

`ApiBookService` перед защищёнными запросами вызывает:

```csharp
await _tokenAccessor.SetAuthorizationHeaderAsync(_httpClient, false);
```

## 7. Вход и выход

`AccountController`:

```csharp
public async Task Login()
{
    await HttpContext.ChallengeAsync(
        "keycloak",
        new AuthenticationProperties
        {
            RedirectUri = Url.Action("Index", "Home")
        });
}

[HttpPost]
public async Task Logout()
{
    await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    await HttpContext.SignOutAsync(
        "keycloak",
        new AuthenticationProperties
        {
            RedirectUri = Url.Action("Index", "Home")
        });
}
```

`AccessDenied` показывает страницу отказа.

## 8. Регистрация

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
2. Получает клиентский токен с ролью `manage-users`.
3. Сохраняет аватар через `IFileService`.
4. Формирует `CreateUserModel`.
5. Отправляет `POST /admin/realms/Areshchanka/users`.
6. При успехе перенаправляет на главную.

`LocalFileService` сохраняет аватар в `UI/wwwroot/images` под случайным именем.

Для раздачи созданных во время работы файлов в UI добавлен `UseStaticFiles()`, потому что `MapStaticAssets()` работает по манифесту сборки.

## 9. Меню пользователя

`Views/Shared/_UserInfoPartial.cshtml`:

- если `User.Identity.IsAuthenticated == false` — «Войти» и «Зарегистрироваться»;
- если вошёл — корзина, имя из `preferred_username`, аватар из `avatar`, кнопка Logout.

Если `avatar` отсутствует, используется `/images/default-profile-picture.png`.

## 10. Теоретическая часть и контрольные вопросы

### 10.1. Встроенные механизмы аутентификации

**Вопрос 1. Какой механизм аутентификации имеет встроенную поддержку в ASP.NET Core?**

Cookie Authentication, JWT Bearer, OpenID Connect, OAuth 2.0, WS-Federation и ASP.NET Core Identity. В проекте: Cookie + OIDC для UI и JWT Bearer для API.

### 10.2. ClaimsPrincipal и ClaimsIdentity

**Вопрос 2. Что описывают классы ClaimsPrincipal и ClaimsIdentity?**

`ClaimsPrincipal` — пользователь, содержит одну или несколько identity. `ClaimsIdentity` — набор claims и способ аутентификации. Claim — утверждение: имя, роль, email, аватар.

### 10.3. Middleware

**Вопрос 3. Как подключить Middleware аутентификации и авторизации?**

```csharp
builder.Services.AddAuthentication(...);
builder.Services.AddAuthorization(...);
```

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

Порядок: аутентификация до авторизации.

### 10.4. HttpContext.User

**Вопрос 4. Приведите пример использования свойства HttpContext.User.**

```csharp
if (HttpContext.User.Identity?.IsAuthenticated == true)
{
    var name = HttpContext.User.Identity.Name;
}
```

### 10.5. Проверка аутентификации

**Вопрос 5. Как в коде проверить, что пользователь прошёл аутентификацию?**

```csharp
User.Identity?.IsAuthenticated == true
```

### 10.6. Получение Claim

**Вопрос 6. Как получить значение Claim пользователя?**

```csharp
var avatar = User.FindFirst("avatar")?.Value;
var roles = User.FindAll("role").Select(c => c.Value);
```

### 10.7. Id пользователя

**Вопрос 7. Как получить Id пользователя, прошедшего аутентификацию?**

В Keycloak — claim `sub`:

```csharp
var userId = User.FindFirst("sub")?.Value;
```

В ASP.NET Core Identity — `ClaimTypes.NameIdentifier`.

### 10.8. Роль manager

**Вопрос 8. Как разрешить доступ к контроллеру только для пользователей с ролью «manager»?**

```csharp
[Authorize(Roles = "manager")]
public class ManagerController : Controller
{
}
```

Или политикой:

```csharp
options.AddPolicy("manager", policy => policy.RequireRole("manager"));
```

### 10.9. Политика по Claim

**Вопрос 9. Как создать политику авторизации с помощью Claim?**

```csharp
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("department", policy =>
        policy.RequireClaim("department", "IT"));
});
```

### 10.10. Куки аутентификации

**Вопрос 10. Как создать куки аутентификации с помощью HttpContext?**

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

### 10.11. ASP.NET Core Identity

**Вопрос 11. Как добавить в проект использование Microsoft.AspNetCore.Identity?**

Добавить пакеты Identity, создать `DbContext`, наследующий `IdentityDbContext`, зарегистрировать `AddIdentity` или `AddDefaultIdentity`, добавить `UseAuthentication`/`UseAuthorization`, выполнить миграции.

### 10.12. Создание пользователя Identity

**Вопрос 12. Как с помощью Identity создать нового пользователя?**

```csharp
var user = new IdentityUser { UserName = email, Email = email };
var result = await userManager.CreateAsync(user, password);
```

### 10.13. Вход Identity

**Вопрос 13. Как с помощью Identity осуществить вход пользователя?**

```csharp
var result = await signInManager.PasswordSignInAsync(
    user,
    password,
    isPersistent: false,
    lockoutOnFailure: false);
```

### 10.14. Claim в Identity

**Вопрос 14. Как с помощью Identity добавить Claim пользователю?**

```csharp
await userManager.AddClaimAsync(user, new Claim("avatar", "/images/avatar.jpg"));
```

### 10.15. Хранилище пользователей Identity

**Вопрос 15. Какой интерфейс используется в Identity для доступа к хранилищу пользователей?**

`IUserStore<TUser>` и специализированные интерфейсы: `IUserPasswordStore<TUser>`, `IUserEmailStore<TUser>` и другие. Работа обычно идёт через `UserManager<TUser>`.

## 11. Проверка

1. Запустить Keycloak, API и UI.
2. Открыть `/Admin` без входа — переход на Keycloak.
3. Войти `admin@example.com` / `Admin123!` — админка доступна.
4. Войти `user@example.com` / `User123!` — `/Account/AccessDenied`.
5. Проверить API:

```text
GET /api/books/1 без токена -> 401
GET /api/books/1 с user     -> 200
GET /api/books/1 с admin    -> 200
```

6. Открыть `/Account/Register`, создать пользователя с аватаром.
7. Проверить пользователя и атрибут `avatar` в Keycloak.
8. Войти новым пользователем, проверить меню и аватар.

## 12. Источники

- Методичка `6_Аутентификация(6)V04.pdf`, разделы 3.1–4.9, контрольные вопросы с. 34.
- Microsoft Learn: Authentication — https://learn.microsoft.com/aspnet/core/security/authentication/
- Microsoft Learn: JWT Bearer — https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication
- Microsoft Learn: Authorization policies — https://learn.microsoft.com/aspnet/core/security/authorization/policies
- Microsoft Learn: ClaimsPrincipal — https://learn.microsoft.com/dotnet/api/system.security.claims.claimsprincipal
- Microsoft Learn: ASP.NET Core Identity — https://learn.microsoft.com/aspnet/core/security/authentication/identity
- Keycloak Server Administration Guide — https://www.keycloak.org/docs/latest/server_admin/
- Keycloak Securing Applications and Services — https://www.keycloak.org/securing-apps/oidc-layers
- Keycloak Admin REST API — https://www.keycloak.org/docs-api/latest/rest-api/

## 13. Связь с другими лабораторными

- ЛР №4 создала API.
- ЛР №5 создала административные Razor Pages.
- ЛР №8 изменила `GET /api/books/{id}` на доступ для любого авторизованного пользователя и добавила корзину.
