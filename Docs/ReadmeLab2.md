# Лабораторная работа №2. Тестирование проекта

**Проект:** учебный веб-магазин книг `WEB_453502_ARESHCHANKA`.
**Дисциплина:** «Тестирование программного обеспечения».
**Выполнил:** студент группы WEB-453502, Арещенко.
**Дата:** декабрь 2026.

## 1. Цель работы

Написать модульные, интеграционные и сценарные тесты для проекта, проверить
переходы жизненного цикла сущности из ЛР №1 и оценить покрытие тестами с помощью
инструмента анализа покрытия.

## 2. Задачи

1. Написать модульные тесты с моками зависимостей.
2. Написать интеграционные тесты, в том числе на взаимодействие с БД и внешними
   HTTP-сервисами (с заглушками).
3. Написать сценарные тесты переходов состояний сущности `Book`.
4. Соблюсти требования: AAA, понятные имена, параметризация, негативные тесты,
   независимость, моки и HTTP-заглушки.
5. Измерить покрытие и показать результат не ниже 70 % с учётом исключений.

## 3. Что тестируется

| Контур | Что проверяется |
|---|---|
| Domain | `Cart`, `CartItem`, `Book`, `Category`, `ResponseData<T>`, `ListModel<T>` |
| API | EF Core-обработчики, Minimal API, контроллер категорий, валидация, изображения, кэш |
| UI | MVC-контроллеры, Razor Pages админки, HTTP-клиенты API, корзина в сессии, tag helper, middleware, OIDC-токены |
| Инфраструктура тестов | SQLite in-memory, `TestServer`, HTTP-заглушки, тестовая аутентификация |

Не входят в покрытие: миграции, конфигурация запуска, `DbInitializer`,
сгенерированные Razor/OpenAPI-классы, учебные Blazor-проекты.

## 4. Тестовая стратегия

```text
        /\
       /  \      E2E с Keycloak/PostgreSQL — ручная проверка (вне CI)
      /----\
     /      \    Интеграционные и сценарные тесты — 101
    /--------\
   /          \  Модульные тесты — 110
  /------------\
```

| Уровень | Кол-во | Инструменты | Что проверяет |
|---|---:|---|---|
| Модульные | 110 | xUnit, NSubstitute | Классы и методы в изоляции, ветки, границы, исключения |
| Интеграционные | 101 | SQLite in-memory, `StubHttpMessageHandler`, `TestServer` | EF Core, HTTP-клиенты, файловая система, реальный HTTP-контур API |
| Сценарные | 17 | `BookstoreApiHost` + SQLite | Переходы жизненного цикла книги |
| E2E | — | Ручной чек-лист | Полный контур с Keycloak, PostgreSQL, Redis, браузером |

Сценарные тесты входят в число интеграционных. Итого **211 тестов**.

### 4.1. Модульные тесты

- `Domain/CartTests` — добавление, дубликат, удаление, очистка, суммы, переходы
  Empty/Active/Empty.
- `UI/CartControllerTests`, `UI/SessionCartTests` — корзина и сессия.
- `UI/BookControllerAdditionalTests`, `BookControllerTests` — каталог, AJAX,
  пагинация, ошибки.
- `UI/AdminBooksPageTests` — Index/Create/Edit/Delete/Details.
- `UI/AccountControllerTests`, `UI/KeycloakTokenAccessorTests` — регистрация,
  вход/выход, токены.
- `UI/PagerTagHelperTests`, `UI/RequestLoggingMiddlewareTests`,
  `UI/HttpExtensionsTests`, `UI/HomeControllerTests`,
  `UI/CartViewComponentTests` — вспомогательные компоненты UI.
- `UI/MemoryServicesTests` — учебные memory-сервисы.
- `API/ImageFileValidatorTests` — проверка расширений и MIME.
- `API/MapIEndpointsExtensionsTests` — регистрация endpoint-ов.

### 4.2. Интеграционные тесты

- `API/GetAllBooksTests` — пагинация, фильтр, `pageSize` 1..20, пустая БД,
  неизвестная категория, выход за границы.
- `API/AddNewBookTests` — создание, валидация, JSON, категория, изображение,
  MediatR.
- `GetListOfBooksHandlerTests` — MediatR-обработчик на SQLite.
- `API/CategoriesControllerTests` — CRUD категорий, `404`, несовпадение Id,
  каскадное удаление (ISSUE-003).
- `UI/ApiBookServiceTests`, `UI/ApiCategoryServiceTests` — HTTP-заглушки:
  URL, метод, JSON, ошибки статусов, сеть, CRUD, multipart.
- `UI/KeycloakTokenAccessorTests` — HTTP-заглушка Keycloak.
- `UI/LocalFileServiceTests`, `API/ImageUseCaseTests` — файловая система.
- `API/ApiBookLifecycleTests` — сценарные тесты жизненного цикла.

## 5. Соблюдение требований к тестам

| Требование | Как выполнено |
|---|---|
| Arrange–Act–Assert | Каждый тест разделён комментариями `// Arrange`, `// Act`, `// Assert`. |
| Понятные имена | `Method_Scenario_ExpectedResult`, например `Handler_PageSizeOutOfRange_IsClamped`. |
| Параметризованные тесты | `[Theory]` + `[InlineData]`: размеры страниц, поля книги, расширения файлов, HTTP-заголовки, количество товаров. |
| Негативные тесты | Невалидный JSON, пустые поля, несуществующая категория/книга, неподходящий файл, `401`, `403`, отсутствие сессии/HttpContext. |
| Независимость | Каждый тест создаёт свою SQLite-БД, свой `BookstoreApiHost`, свои моки; общего изменяемого состояния нет. |
| Моки в unit-тестах | NSubstitute для `IBookService`, `ICategoryService`, `IMediator`, `ITokenAccessor`, `IFileService`, `IHttpClientFactory`, `IWebHostEnvironment`, `ISession`. |
| HTTP-заглушки | `StubHttpMessageHandler` подменяет API и Keycloak; проверяются URL, метод, тело, заголовки. |
| Независимость от порядка | Нет статических коллекций с данными; кэш и БД создаются заново на каждый тест. |

## 6. Сценарные тесты жизненного цикла

`ApiBookLifecycleTests` использует `BookstoreApiHost`: реальные endpoint-ы,
middleware, маршрутизация и SQLite вместо PostgreSQL. Аутентификация заменена
тестовой схемой: аноним / пользователь без прав / `POWER-USER`.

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

## 7. Покрытие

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

Исключены: миграции, `Program.cs`, конфигурационные POCO/DI, `DbInitializer`,
сгенерированные Razor/OpenAPI-классы, Blazor, тестовый проект. Правила —
в [`../../coverlet.runsettings`](../coverlet.runsettings).

Подробный отчёт и трассировка — в
[`../Testing/Testing.md`](Testing.md).

## 8. Трассировка к требованиям

| Требования | Основные тесты |
|---|---|
| FR-02, FR-03, FR-04 | `GetAllBooksTests`, `BookControllerAdditionalTests`, `PagerTagHelperTests` |
| FR-05 | `AdminBooksPageTests.Details_*` |
| FR-06, FR-07, FR-08 | `CartTests`, `CartControllerTests`, `SessionCartTests`, `CartViewComponentTests` |
| FR-09–FR-12 | `AdminBooksPageTests`, `AddNewBookTests`, `ApiBookLifecycleTests` |
| FR-13–FR-17 | `GetAllBooksTests`, `AddNewBookTests`, `ApiBookLifecycleTests` |
| FR-18 | `ApiCategoryServiceTests`, `CategoriesControllerTests` |
| FR-19 | `AccountControllerTests`, `KeycloakTokenAccessorTests`, `LocalFileServiceTests` |
| FR-20 | `ApiBookLifecycleTests` (401/403) |
| FR-21 | `CreatedBook_AppearsInCatalogAndInvalidatesCache` |
| FR-22 | `RequestLoggingMiddlewareTests` |
| NFR-03 | `ImageFileValidatorTests`, `ImageUseCaseTests` |
| NFR-08 | `RequestLoggingMiddlewareTests` |
| NFR-09 | `CategoriesControllerTests.DeleteCategory_WithBooks_*` (ISSUE-003) |
| NFR-10 | Отчёт Coverlet (раздел 7) |

## 9. Дефекты, подтверждённые тестами

| Дефект | Тест, фиксирующий текущее поведение |
|---|---|
| ISSUE-001 | `CartControllerTests.Add_UnavailableBook_DoesNotChangeCart` |
| ISSUE-003 | `CategoriesControllerTests.DeleteCategory_WithBooks_CurrentlyCascadeDeletesBooks` |
| ISSUE-004/006 | `ImageFileValidatorTests` (только расширение; размер не ограничен) |
| ISSUE-008 | `ApiBookLifecycleTests.UpdateBook_*` (описание не валидируется) |

Тесты фиксируют **текущее** поведение и не падают до исправления дефектов.
После исправления ожидания нужно обновить и добавить проверку нового поведения
(например, `409 Conflict` для ISSUE-003).

## 10. Как запустить

```powershell
# все тесты
dotnet test WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj

# только сценарные тесты
dotnet test WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj `
  --filter "FullyQualifiedName~ApiBookLifecycleTests"

# покрытие
dotnet test WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj `
  --settings coverlet.runsettings --collect:"XPlat Code Coverage"
```

Отчёт Coverlet появится в `TestResults/<guid>/coverage.cobertura.xml`.

## 11. Ограничения

- Полный E2E с Keycloak/PostgreSQL/Redis в CI не запускается: требуется Docker
  и настроенный realm. Используется `TestServer` + SQLite + тестовая
  аутентификация; это проверяет HTTP-контур, но не реальную интеграцию с Keycloak.
- Нагрузочное тестирование (NFR-01) не автоматизировано.
- UI-тесты проверяют контроллеры и Razor Pages, но не рендеринг в браузере;
  для вёрстки/адаптивности нужен ручной или Playwright-тест.

## 12. Выводы

- Написано 211 тестов: 110 модульных, 101 интеграционный, 17 сценарных.
- Покрытие строк — 97,34 %, ветвей — 85,18 %, что выше требуемых 70 %.
- Сценарные тесты покрывают переходы T1–T9 жизненного цикла книги.
- Тесты независимы, используют AAA, параметризацию, негативные сценарии, моки
  и HTTP-заглушки.
- Выявленные ранее дефекты подтверждены тестами и зарегистрированы в
  [`../../ISSUES.md`](../ISSUES.md).

## 13. Документы

- [`README.md`](../README.md) — описание проекта.
- [`../Testing/Testing.md`](Testing.md) — полная стратегия и отчёт.
- [`../Testing/Requirements.md`](Requirements.md) — требования.
- [`../Testing/StateDiagram.md`](StateDiagram.md) — жизненный цикл.
