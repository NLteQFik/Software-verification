# Тестирование проекта (ЛР №2)

Документ описывает стратегию, набор тестов, результаты запуска и покрытие.
Требования и их идентификаторы – в [`Requirements.md`](Requirements.md),
диаграмма состояний – в [`StateDiagram.md`](StateDiagram.md).

## 1. Что тестируется

Основной контур:

- `WEB_453502_ARESHCHANKA.Domain` – сущности и модели ответа;
- `WEB_453502_ARESHCHANKA.API` – EF Core-обработчики, endpoint-ы, контроллеры,
  валидация, работа с изображениями;
- `WEB_453502_ARESHCHANKA.UI` – MVC-контроллеры, Razor Pages админки, сервисы
  HTTP-клиентов, корзина, tag helper, middleware, OIDC-токены.

Не входят в покрытие (обосновано в разделе 5): миграции, конфигурация запуска
(`Program.cs`, `HostingExtensions`), `DbInitializer`, сгенерированные Razor-представления,
OpenAPI-генератор.

## 2. Тестовая стратегия

Используется пирамида тестирования:

```text
        /\
       /  \      E2E с Keycloak/PostgreSQL – ручная проверка (вне CI)
      /----\
     /      \    Интеграционные и сценарные тесты – 101
    /--------\
   /          \  Модульные тесты – 110
  /------------\
```

| Уровень | Что проверяем | Инструменты | Кол-во |
|---|---|---|---|
| Модульные | Классы и методы в изоляции, ветки, границы, исключения | xUnit, NSubstitute | 110 |
| Интеграционные | EF Core/SQLite, HTTP-клиенты с заглушками, файловая система, контур API на `TestServer` | SQLite in-memory, `StubHttpMessageHandler`, `Microsoft.AspNetCore.TestHost` | 101 |
| Сценарные | Переходы жизненного цикла книги через последовательность HTTP-запросов | `BookstoreApiHost` + SQLite | 17 (входят в 101) |
| E2E | Полный контур с Keycloak, PostgreSQL, Redis, браузером | Ручной чек-лист | не автоматизировано |

**Методы:** модульные тесты – белый ящик; интеграционные – серый ящик; сценарные –
чёрный ящик. Позитивные и негативные сценарии сочетаются.

## 3. Требования к тестам и как они выполнены

| Требование | Реализация |
|---|---|
| Arrange–Act–Assert | Каждый тест структурно разделён на блоки Arrange, Act и Assert. |
| Понятные имена | `Method_Scenario_ExpectedResult`, например `Handler_PageSizeOutOfRange_IsClamped`. |
| Параметризованные тесты | `[Theory]` + `[InlineData]`: размеры страниц, валидация полей, расширения файлов, HTTP-заголовки, количество товаров. |
| Негативные тесты | Невалидный JSON, пустые поля, несуществующая категория/книга, неподходящий файл, `401`, `403`, отсутствие сессии/HttpContext. |
| Независимость | Каждый тест создаёт свою SQLite-БД, свой `BookstoreApiHost`, свои моки; общего изменяемого состояния нет. |
| Моки в unit-тестах | NSubstitute для `IBookService`, `ICategoryService`, `IMediator`, `ITokenAccessor`, `IFileService`, `IHttpClientFactory`, `IWebHostEnvironment`, `ISession`. |
| HTTP-заглушки | `StubHttpMessageHandler` подменяет ответы API и Keycloak; проверяются URL, метод, тело и заголовки запросов. |
| Отсутствие порядка запуска | Нет статических коллекций с данными; кэш создаётся заново на каждый тест; тесты можно запускать по одному и в любом порядке. |

## 4. Состав тестов

### 4.1. Модульные тесты

| Файл | Кол-во | Что покрыто |
|---|---:|---|
| `Domain/CartTests.cs` | 9 | Добавление, дубликат, удаление, очистка, суммы, переходы Empty/Active/Empty |
| `Domain/ResponseDataTests.cs` | 4 | `Success`, `Error`, `ListModel` по умолчанию |
| `UI/BookControllerAdditionalTests.cs` | 5 | AJAX-частичное представление, пагинация, неизвестная категория, ошибка категорий |
| `UI/CartControllerTests.cs` | 9 | Добавление, дубликат, недоступная книга, удаление, очистка, local redirect |
| `UI/SessionCartTests.cs` | 6 | Сохранение/восстановление корзины в сессии, отсутствие сессии |
| `UI/AdminBooksPageTests.cs` | 15 | Index/Create/Edit/Delete/Details: успех, ошибки, NotFound, ModelState |
| `UI/AccountControllerTests.cs` | 10 | Регистрация, аватар, ошибки Keycloak, Login/Logout, AccessDenied |
| `UI/MemoryServicesTests.cs` | 8 | Учебные memory-сервисы: фильтр, пагинация, поиск, CRUD |
| `UI/PagerTagHelperTests.cs` | 9 | Одна/много страниц, первая/последняя, ellipsis, admin/catalog URL, clamp |
| `UI/RequestLoggingMiddlewareTests.cs` | 3 | Логирование 404/500, отсутствие лога для 200 |
| `UI/HomeControllerTests.cs` | 2 | Главная страница и POST |
| `UI/CartViewComponentTests.cs` | 1 | Модель корзины в компоненте |
| `UI/HttpExtensionsTests.cs` | 7 | AJAX-заголовок, сериализация сессии |
| `API/ImageFileValidatorTests.cs` | 16 | Разрешённые/запрещённые расширения, пустой файл, MIME |
| `API/MapIEndpointsExtensionsTests.cs` | 1 | Рефлексивная регистрация endpoint-ов |
| `BookControllerTests.cs` (из ЛР №9) | 5 | Базовые сценарии каталога, сохранены как регрессия |

### 4.2. Интеграционные тесты (БД, HTTP, файловая система)

| Файл | Кол-во | Что покрыто |
|---|---:|---|
| `API/GetAllBooksTests.cs` | 9 | Пагинация, фильтр, `pageSize` 1..20, пустая БД, неизвестная категория, выход за границы |
| `API/AddNewBookTests.cs` | 11 | Создание, валидация, JSON, категория, изображение, MediatR |
| `GetListOfBooksHandlerTests.cs` | 10 | MediatR-обработчик на SQLite: страницы, фильтр, границы, пустая БД |
| `API/CategoriesControllerTests.cs` | 9 | CRUD категорий, 404, несовпадение Id, каскадное удаление (ISSUE-003) |
| `API/ApiBookLifecycleTests.cs` | 17 | Реальный HTTP-контур API и жизненный цикл книги (см. 4.3) |
| `UI/ApiBookServiceTests.cs` | 24 | HTTP-заглушка: список, фильтр, страницы, ошибки статусов, JSON, сеть, CRUD, multipart, токен |
| `UI/ApiCategoryServiceTests.cs` | 4 | HTTP-заглушка: успех, ошибка статуса, битый JSON, сеть |
| `UI/KeycloakTokenAccessorTests.cs` | 5 | HTTP-заглушка Keycloak: client credentials, user token, ошибки, аноним |
| `UI/LocalFileServiceTests.cs` | 4 | Файловая система: сохранение аватара, пустой/недопустимый файл |
| `API/ImageUseCaseTests.cs` | 8 | Файловая система: сохранение/удаление изображений, невалидный файл, отсутствие HttpContext |

### 4.3. Сценарные тесты жизненного цикла

`ApiBookLifecycleTests` использует `BookstoreApiHost`: реальные endpoint-ы,
middleware, маршрутизация и SQLite вместо PostgreSQL. Авторизация заменена
тестовой схемой (`POWER-USER` / пользователь без прав / аноним).

| Переход | Тест |
|---|---|
| T1 Создание | `CreateBook_ReturnsCreatedAndPersistsBook` |
| T2 Появление в каталоге | `CreatedBook_AppearsInCatalogAndInvalidatesCache` |
| T3, T5 Обновление и чтение | `UpdateBook_ChangesFieldsAndKeepsBookReadable` |
| T4 Повторное обновление | `UpdateBook_Twice_KeepsLatestValues` |
| T6, T7, T8 Удаление и 404 | `DeleteBook_RemovesBookAndReturnsNotFound` |
| T9 Повторное удаление | `DeleteMissingBook_ReturnsNotFound` |
| Негативные | `CreateBook_WithInvalidData_ReturnsBadRequest`, `CreateBook_WithInvalidJson_ReturnsBadRequest`, `CreateBook_WithUnknownCategory_ReturnsBadRequest`, `CreateBook_WithInvalidFile_ReturnsBadRequest`, `UpdateMissingBook_ReturnsNotFound` |
| Безопасность | `AnonymousRequest_ToBooks_ReturnsUnauthorized`, `UserWithoutAdminRole_CreateBook_ReturnsForbidden` |
| Кэш | `CreatedBook_AppearsInCatalogAndInvalidatesCache` |
| Ограничения списка | `GetList_PageSizeAboveTwenty_IsClampedToTwenty`, `GetList_FilterByCategory_ReturnsOnlyThatCategory` |

## 5. Покрытие

### 5.1. Результат

Команда:

```powershell
dotnet test WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj `
  --settings coverlet.runsettings `
  --collect:"XPlat Code Coverage"
```

Итог последнего запуска (211 тестов, все пройдены):

| Метрика | Значение |
|---|---|
| Покрытие строк | **97,34 %** (1469 из 1509) |
| Покрытие ветвей | **85,18 %** (276 из 324) |
| API | 91,39 % строк |
| Domain | 100 % строк |
| UI | 99,26 % строк |

Отчёт: [`Evidence/Lab2/coverage.cobertura.xml`](Evidence/Lab2/coverage.cobertura.xml),
краткая сводка – [`Evidence/Lab2/coverage-summary.md`](Evidence/Lab2/coverage-summary.md).

### 5.2. Что исключено и почему

| Исключение | Причина |
|---|---|
| `WEB_453502_ARESHCHANKA.API/Migrations/**` | Сгенерированный код миграций |
| `Program.cs` (API и UI) | Конфигурация запуска и DI, не бизнес-логика |
| `HostingExtensions`, `AuthServerData`, `UriData`, `KeycloakData`, `ErrorViewModel` | Конфигурационные POCO/регистрация |
| `DbInitializer` | Заполнение демо-данными при старте, требует PostgreSQL |
| `AspNetCoreGeneratedDocument.*` | Сгенерированные Razor-представления |
| `Microsoft.AspNetCore.OpenApi.Generated.*`, `System.Runtime.CompilerServices.*` | Сгенерированный код |

| `WEB_453502_ARESHCHANKA.Tests` | Сам тестовый проект |

Правила зафиксированы в [`coverlet.runsettings`](../../coverlet.runsettings).

### 5.3. Как воспроизвести

```powershell
# все тесты
dotnet test WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj

# только один класс
dotnet test WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj `
  --filter "FullyQualifiedName~ApiBookLifecycleTests"

# покрытие
dotnet test WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj `
  --settings coverlet.runsettings --collect:"XPlat Code Coverage"
```

## 6. Трассировка тестов к требованиям

| Требование | Основные тесты |
|---|---|
| FR-02, FR-03, FR-04 | `GetAllBooksTests`, `BookControllerAdditionalTests`, `PagerTagHelperTests` |
| FR-05 | `AdminBooksPageTests.Details_*`, `_BookCardPartial.cshtml` (код-ревью) |
| FR-06, FR-07, FR-08 | `CartTests`, `CartControllerTests`, `SessionCartTests`, `CartViewComponentTests` |
| FR-09–FR-12 | `AdminBooksPageTests`, `AddNewBookTests`, `ApiBookLifecycleTests` |
| FR-13–FR-17 | `GetAllBooksTests`, `AddNewBookTests`, `ApiBookLifecycleTests` |
| FR-18 | `ApiCategoryServiceTests`, `CategoriesControllerTests` |
| FR-19 | `AccountControllerTests`, `KeycloakTokenAccessorTests`, `LocalFileServiceTests` |
| FR-20 | `ApiBookLifecycleTests.UserWithoutAdminRole_*`, `AnonymousRequest_*` |
| FR-21 | `ApiBookLifecycleTests.CreatedBook_AppearsInCatalogAndInvalidatesCache` |
| FR-22 | `RequestLoggingMiddlewareTests` |
| NFR-03 | `ImageFileValidatorTests`, `ImageUseCaseTests`, `AddNewBookTests` |
| NFR-08 | `RequestLoggingMiddlewareTests` |
| NFR-09 | `CategoriesControllerTests.DeleteCategory_WithBooks_*` (фиксирует ISSUE-003) |
| NFR-10 | Отчёт Coverlet (раздел 5) |

## 7. Дефекты, подтверждённые тестами

| Дефект | Тест, фиксирующий текущее поведение |
|---|---|
| ISSUE-001 | `CartControllerTests.Add_UnavailableBook_DoesNotChangeCart` |
| ISSUE-003 | `CategoriesControllerTests.DeleteCategory_WithBooks_CurrentlyCascadeDeletesBooks` |
| ISSUE-004/006 | `ImageFileValidatorTests` (проверяется только расширение; размер не ограничен) |
| ISSUE-008 | `ApiBookLifecycleTests.UpdateBook_*` (описание не валидируется) |

Тесты написаны так, чтобы фиксировать **текущее** поведение и не падать до
исправления дефекта. После исправления ожидания тестов нужно обновить и добавить
проверку нового поведения (например, `409 Conflict` для ISSUE-003).

## 8. Ограничения

- Полный E2E с Keycloak/PostgreSQL/Redis в CI не запускается: требуется Docker и
  настроенный realm. Вместо него используется тестовый хост с SQLite и тестовой
  аутентификацией; это проверяет HTTP-контур, но не реальную интеграцию с Keycloak.
- Нагрузочное тестирование (NFR-01) не автоматизировано; в отчёте указаны только
  функциональные замеры.
- UI-тесты проверяют контроллеры и Razor Pages, но не рендеринг в браузере;
  для вёрстки/адаптивности нужен ручной или Playwright-тест.
