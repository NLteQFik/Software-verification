# BookStore — WEB_453502_ARESHCHANKA

Учебный веб-магазин книг: каталог с фильтрацией и пагинацией, корзина покупателя,
административная панель и REST API. Проект используется как основа для лабораторных
работ по дисциплине «Тестирование программного обеспечения» (ЛР №1–5).

## 1. Назначение и пользователи

**Назначение.** Дать небольшому книжному магазину единую витрину и API: покупатель
просматривает каталог, фильтрует книги по категориям, складывает их в корзину;
администратор управляет карточками книг и изображениями. REST API позволяет
подключить дополнительные клиенты (Blazor WebAssembly, мобильное приложение).

**Проблема, которую решает система.**

- каталог и корзина не должны требовать ручной работы с БД;
- администратору нужен понятный интерфейс CRUD без прямого доступа к PostgreSQL;
- одни и те же данные должны использоваться несколькими клиентами через API;
- изображения книг должны храниться и раздаваться централизованно.

**Целевые пользователи.**

| Пользователь | Что делает |
|---|---|
| Покупатель (авторизованный) | Просматривает каталог, фильтрует книги, открывает карточки, управляет корзиной |
| Администратор (`POWER-USER`) | Создаёт, редактирует и удаляет книги, загружает изображения, работает с категориями |
| Внешний клиент API | Blazor WASM, мобильное приложение, интеграция, автоматизация — получает книги и категории по HTTP |
| Разработчик / преподаватель | Запускает приложение, проверяет тесты, изучает архитектуру и документацию |

## 2. Стек технологий

| Уровень | Технологии |
|---|---|
| Язык и платформа | C# 14, .NET 10 (ASP.NET Core 10) |
| Серверная часть | ASP.NET Core Minimal API, MVC-контроллеры, MediatR, FluentValidation, вертикальные срезы |
| Клиентская часть | ASP.NET Core MVC + Razor Views, Razor Pages (area `Admin`), Bootstrap, jQuery, AJAX |
| Дополнительные клиенты | Blazor Web App (SSR) и Blazor WebAssembly (учебные проекты) |
| СУБД | PostgreSQL 17.5 в Docker, Entity Framework Core 10, Npgsql |
| Кэш | Redis 7.2 + `HybridCache` (локальный и распределённый кэш) |
| Аутентификация | Keycloak 26 (OIDC для UI, JWT Bearer для API) |
| Логирование | Serilog (консоль + файлы `Logs/log-*.txt`) |
| Тестирование | xUnit, NSubstitute, Microsoft.EntityFrameworkCore.Sqlite, Coverlet, `Microsoft.AspNetCore.TestHost` |
| Инфраструктура | Docker Compose, pgAdmin 4 |

## 3. Архитектура

```mermaid
flowchart LR
    U[Браузер] -->|HTTPS :7001| UI[UI: ASP.NET Core MVC<br/>Razor Views + Razor Pages Admin]
    W[Blazor WASM] -->|HTTPS :7002/api| API[API: ASP.NET Core<br/>Minimal API + Controllers]
    UI -->|HttpClient + JWT<br/>HTTPS :7002/api| API
    UI -->|OIDC| KC[Keycloak :8080]
    API -->|JWT validation| KC
    API -->|EF Core / Npgsql| PG[(PostgreSQL :5432<br/>MenuDb)]
    API -->|HybridCache| RD[(Redis :6379)]
    API -->|файлы| FS[(wwwroot/Images)]
    PG --> PGA[pgAdmin :5454]
    UI -->|сессия| MEM[(In-memory session)]
```

**Ключевые решения.**

- UI не обращается к PostgreSQL напрямую: он клиент API. Это позволяет независимо
  развивать интерфейс и серверную часть.
- API — единственная точка записи в БД. Категории обслуживаются MVC-контроллером,
  книги — Minimal API и вертикальными срезами.
- Аутентификация разделена: UI использует cookie + OIDC-код, API — JWT Bearer.
- Список книг кэшируется в `HybridCache`; после создания, изменения или удаления
  книги кэш инвалидируется по тегу `books`.
- Изображения хранятся в файловой системе API и раздаются как статические файлы.

## 4. Модули и ответственность

| Модуль / проект | Ответственность |
|---|---|
| `WEB_453502_ARESHCHANKA.Domain` | Сущности `Book`, `Category`, `Cart`, `CartItem`; модели ответа `ResponseData<T>`, `ListModel<T>`. Не зависит от инфраструктуры. |
| `WEB_453502_ARESHCHANKA.API` | REST API, EF Core `AppDbContext`, миграции, начальное заполнение БД, JWT-аутентификация, кэш, загрузка/удаление изображений, логика выборки и валидации книг. |
| `...API/Controllers/CategoriesController.cs` | CRUD категорий через `DbSet<Category>`. |
| `...API/Features/GetAllBooks.cs` | Вертикальный срез списка книг: фильтр по категории, пагинация, кэширование. |
| `...API/Features/AddNewBook.cs` | Вертикальный срез создания книги: DTO, FluentValidation, загрузка изображения, проверка категории. |
| `...API/EndPoints/BookEndpoints.cs` | Minimal API: получение, обновление и удаление книги по Id. |
| `...API/Use-Cases/` | MediatR-обработчики: `GetListOfBooks`, `SaveImage`, `DeleteImage`. |
| `...API/Data/` | `AppDbContext`, миграции, `DbInitializer` (миграции + демо-данные). |
| `...API/Services/ImageFileValidator.cs` | Проверка расширения и MIME-типа загружаемого изображения. |
| `WEB_453502_ARESHCHANKA.UI` | MVC-витрина, Razor Pages администратора, клиенты API, корзина в сессии, OIDC-вход, логирование запросов. |
| `...UI/Controllers/BookController.cs` | Каталог: категории, фильтр, пагинация, AJAX-частичное представление. |
| `...UI/Controllers/CartController.cs` | Добавление, удаление и очистка корзины; перенаправление на локальный URL. |
| `...UI/Controllers/AccountController.cs` | Регистрация пользователя в Keycloak, вход/выход, страница отказа в доступе. |
| `...UI/Services/BookService/` | `ApiBookService` (HTTP-клиент книг), `MemoryBookService` (учебная реализация), интерфейс `IBookService`. |
| `...UI/Services/CategoryService/` | `ApiCategoryService`, `MemoryCategoryService`, интерфейс `ICategoryService`. |
| `...UI/Services/CartService/SessionCart.cs` | Корзина, сохраняемая в `ISession`. |
| `...UI/Services/FileService/` | Сохранение аватара пользователя в `wwwroot/images`. |
| `...UI/Services/Authentication/` | Получение токена Keycloak и установка заголовка `Authorization`. |
| `...UI/Areas/Admin/Pages/Books/` | Razor Pages CRUD книг: список, создание, просмотр, редактирование, удаление. |
| `...UI/ViewComponents/CartViewComponent.cs` | Отображение количества и суммы корзины в layout. |
| `...UI/TagHelpers/PagerTagHelper.cs` | Постраничная навигация для каталога и админки. |
| `...UI/Middleware/RequestLoggingMiddleware.cs` | Логирование запросов с не-2xx статусом. |
| `WEB_453502_ARESHCHANKA.Tests` | Модульные, интеграционные и сценарные тесты, проверка покрытия. |
| `WEB_453502_ARESHCHANKA.Blazor.SSR`, `...BlazorWasm` | Учебные Blazor-клиенты (ЛР №11–12), не входят в основной контур тестируемого приложения. |

## 5. Точки интеграции

| Точка | Где используется | Что важно |
|---|---|---|
| PostgreSQL `MenuDb` | API, EF Core, миграции, `DbInitializer` | Строка подключения — `ConnectionStrings:Postgres`; при старте API применяются миграции. |
| Redis | API, `HybridCache` | Строка `ConnectionStrings:Redis`, по умолчанию `localhost:6379`. |
| Keycloak | UI (OIDC) и API (JWT) | Realm `Areshchanka`, клиенты `AreshchankaUiClient` и API; роли `POWER-USER`. |
| Файловая система | API `wwwroot/Images`, UI `wwwroot/images` | Загрузка изображений книг и аватаров; имена файлов генерируются. |
| Внешний HTTP | UI → Keycloak Admin API, UI → API | Токены, регистрация пользователя, CRUD книг. |
| Браузерная сессия | UI `ISession` | Корзина хранится в памяти процесса UI; после перезапуска теряется. |
| Docker Compose | `WEB_453502_ARESHCHANKA.API/compose.yaml` | PostgreSQL, pgAdmin, Keycloak, Redis. |

## 6. Сборка и запуск

### 6.1. Требования

- .NET 10 SDK (проект собирается и на .NET 11 SDK);
- Docker Desktop;
- свободные порты `7001`, `7002`, `5432`, `5454`, `6379`, `8080`.

### 6.2. Инфраструктура

Создайте `WEB_453502_ARESHCHANKA.API/postgres.env` (файл в `.gitignore`):

```text
POSTGRES_USER=admin
POSTGRES_PASSWORD=<пароль>
POSTGRES_DB=MenuDb
PGADMIN_DEFAULT_EMAIL=<email>
PGADMIN_DEFAULT_PASSWORD=<пароль>
KEYCLOAK_ADMIN=<admin>
KEYCLOAK_ADMIN_PASSWORD=<пароль>
```

Затем:

```powershell
cd WEB_453502_ARESHCHANKA.API
docker compose --env-file postgres.env up -d
```

Проверка: `docker ps` — контейнеры `postgres`, `pgadmin4`, `keycloak`, `redis`.
В Keycloak нужно создать realm `Areshchanka`, клиентов `AreshchankaUiClient` и
`AreshchankaApiClient`, пользователя с ролью `POWER-USER` (для администратора).

### 6.3. Запуск приложения

Из корня решения, в двух терминалах:

```powershell
dotnet run --project WEB_453502_ARESHCHANKA.API --launch-profile https
```

```powershell
dotnet run --project WEB_453502_ARESHCHANKA.UI --launch-profile https
```

- UI: <https://localhost:7001>
- API: <https://localhost:7002> (Swagger/OpenAPI — `/openapi/v1.json` в Development)
- pgAdmin: <http://localhost:5454>
- Keycloak: <http://localhost:8080>

При первом запуске API применяет миграции и заполняет БД демо-книгами.
Если Docker недоступен, для проверки логики используйте тесты на SQLite.

### 6.4. Тесты и покрытие

```powershell
dotnet test WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj
```

С отчётом покрытия:

```powershell
dotnet test WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj `
  --settings coverlet.runsettings `
  --collect:"XPlat Code Coverage"
```

Результат — `TestResults/<guid>/coverage.cobertura.xml`; сводка и методика
описаны в [`Docs/Testing.md`](Docs/Testing.md).

### 6.5. TestHost для QA-проверок

Для UI/API/нагрузочных проверок без Docker используется
`WEB_453502_ARESHCHANKA.TestHost`: те же контроллеры и endpoint-ы, но SQLite,
тестовая auth-схема и тестовые данные.

```powershell
dotnet run --project WEB_453502_ARESHCHANKA.TestHost
# http://127.0.0.1:7010
```

Проверки ЛР №3–5:

```powershell
python QA\Lab3_api_tests.py
python QA\Lab3_ui_tests.py
python QA\Lab4_compatibility.py
python QA\Lab4_security_tests.py
python QA\Lab5_Load\analyze.py
```

Postman/Newman:

```powershell
newman run QA\Postman\BookStore.postman_collection.json `
  --reporters cli,htmlextra `
  --reporter-htmlextra-export Docs\Evidence\Lab4\postman-report.html
```

### 6.6. Быстрая проверка API

```http
GET https://localhost:7002/api/categories
GET https://localhost:7002/api/books?pageNo=1&pageSize=3
GET https://localhost:7002/api/books/1
POST https://localhost:7002/api/books
DELETE https://localhost:7002/api/books/1
```

`GET /api/books`, `GET /api/books/{id}`, `POST/PUT/DELETE /api/books` требуют JWT.
`POST/PUT/DELETE` дополнительно требуют роль `POWER-USER`.

## 7. Документация лабораторных работ

| Документ | Содержание |
|---|---|
| [`Docs/ReadmeLab1.md`](Docs/ReadmeLab1.md) | Официальный отчёт по ЛР №1: требования, верификация, дефекты, состояния |
| [`Docs/ReadmeLab2.md`](Docs/ReadmeLab2.md) | Официальный отчёт по ЛР №2: тесты, покрытие, трассировка |
| [`Docs/ReadmeLab3.md`](Docs/ReadmeLab3.md) | ЛР №3: план, чек-лист, 34 тест-кейса, дефекты |
| [`Docs/ReadmeLab4.md`](Docs/ReadmeLab4.md) | ЛР №4: совместимость, API/Postman, безопасность, Playwright |
| [`Docs/ReadmeLab5.md`](Docs/ReadmeLab5.md) | ЛР №5: нагрузка, статический анализ, трассируемость |
| [`Docs/Requirements.md`](Docs/Requirements.md) | Полная спецификация требований, верификация, трассировка |
| [`Docs/UseCases.puml`](Docs/UseCases.puml) | Use case диаграмма (PlantUML) |
| [`Docs/StateDiagram.md`](Docs/StateDiagram.md) | Диаграмма состояний жизненного цикла карточки книги |
| [`Docs/Testing.md`](Docs/Testing.md) | Стратегия тестирования, наборы тестов, покрытие |
| [`Docs/TestPlan.md`](Docs/TestPlan.md) | План тестирования ЛР №3 |
| [`Docs/Checklist.md`](Docs/Checklist.md) | Чек-лист по 22 FR |
| [`Docs/TestCases.md`](Docs/TestCases.md) | 34 тест-кейса |
| [`Docs/TestExecution.md`](Docs/TestExecution.md) | Результаты выполнения тест-кейсов |
| [`Docs/Defects.md`](Docs/Defects.md) | Подробные отчёты о дефектах |
| [`Docs/Compatibility.md`](Docs/Compatibility.md) | Матрица «проверка × браузер» |
| [`Docs/ApiTesting.md`](Docs/ApiTesting.md) | Postman/Newman и API-проверки |
| [`Docs/Security.md`](Docs/Security.md) | Проверки безопасности |
| [`Docs/Automation.md`](Docs/Automation.md) | Playwright и Page Object |
| [`Docs/LoadTesting.md`](Docs/LoadTesting.md) | План и результаты нагрузки |
| [`Docs/StaticAnalysis.md`](Docs/StaticAnalysis.md) | Статический анализ кода |
| [`Docs/Traceability.md`](Docs/Traceability.md) | Матрица трассируемости |
| [`QA/README.md`](QA/README.md) | QA-скрипты, TestHost, Postman, Playwright, Locust |
| [`ISSUES.md`](ISSUES.md) | Дефекты, выявленные при верификации требований |

## 8. Известные ограничения

- Приложение рассчитано на локальный учебный запуск: секреты Keycloak и пароль
  PostgreSQL находятся в `appsettings.json`/`postgres.env` и не предназначены для
  публичного развёртывания.
- Корзина хранится в сессии UI и не переживает перезапуск процесса.
- Оформление заказа и оплата в текущей версии не реализованы; жизненный цикл
  описан для карточки книги (создание → публикация → обновление → удаление).
- Blazor-проекты являются учебными клиентами и в покрытие основного контура не входят.
- Актуальные дефекты и расхождения требований с реализацией перечислены в
  [`ISSUES.md`](ISSUES.md).

