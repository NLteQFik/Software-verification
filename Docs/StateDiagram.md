# Диаграмма состояний: жизненный цикл карточки книги

В системе нет отдельного заказа или заявки с явным полем `Status`, поэтому для
демонстрации жизненного цикла выбрана **карточка книги** — сущность `Book`, которая
проходит полный путь от создания до удаления. Состояния наблюдаемы через API и UI:
их можно определить по ответам `POST/GET/PUT/DELETE /api/books`.

## 1. Диаграмма

```mermaid
stateDiagram-v2
    [*] --> Created: POST /api/books\n[роль POWER-USER, данные валидны,\nкатегория существует]

    Created --> Published: книга сохранена\nи впервые возвращена в GET /api/books
    Published --> Updated: PUT /api/books/{id}\n[роль POWER-USER, данные валидны]
    Updated --> Updated: PUT /api/books/{id}\n[повторное изменение]
    Published --> Published: GET /api/books/{id}\n[чтение без изменений]

    Published --> Deleted: DELETE /api/books/{id}\n[роль POWER-USER, книга существует]
    Updated --> Deleted: DELETE /api/books/{id}\n[роль POWER-USER, книга существует]

    Deleted --> [*]

    note right of Created
        HTTP 201 Created
        Запись есть в PostgreSQL,
        изображение (если было) сохранено
    end note

    note right of Published
        Книга доступна в каталоге
        GET /api/books и /Catalog
    end note

    note right of Updated
        HTTP 204 No Content
        Новые поля и изображение
        заменяют предыдущие
    end note

    note right of Deleted
        HTTP 204 No Content
        Повторный DELETE → 404
        GET по Id → 404
    end note
```

## 2. Таблица переходов

| № | Текущее состояние | Событие | Условие / guard | Действие | Новое состояние | HTTP-ответ |
|---|---|---|---|---|---|---|
| T1 | `[*]` (начальное) | `POST /api/books` | Пользователь имеет роль `POWER-USER`; `Name`, `Author`, `Description` не пусты; `Price > 0`; `CategoryId` существует; файл (если есть) — изображение | Создание `Book`, сохранение изображения, инвалидация кэша `books` | `Created` | `201 Created` |
| T2 | `Created` | Первое успешное чтение `GET /api/books` | Книга есть в БД; запрос авторизован | Книга попадает в выдачу каталога | `Published` | `200 OK` |
| T3 | `Published` | `PUT /api/books/{id}` | Роль `POWER-USER`; данные валидны; категория существует; книга существует | Обновление полей; при новом файле — замена и удаление старого изображения; инвалидация кэша | `Updated` | `204 No Content` |
| T4 | `Updated` | `PUT /api/books/{id}` | Те же условия, что в T3 | Повторное обновление | `Updated` | `204 No Content` |
| T5 | `Published` | `GET /api/books/{id}` | Книга существует; запрос авторизован | Чтение без изменения состояния | `Published` | `200 OK` |
| T6 | `Published` | `DELETE /api/books/{id}` | Роль `POWER-USER`; книга существует | Удаление записи и изображения; инвалидация кэша | `Deleted` | `204 No Content` |
| T7 | `Updated` | `DELETE /api/books/{id}` | Роль `POWER-USER`; книга существует | Удаление записи и изображения; инвалидация кэша | `Deleted` | `204 No Content` |
| T8 | `Deleted` | `GET /api/books/{id}` | — | Книга не найдена | `Deleted` | `404 Not Found` |
| T9 | `Deleted` | `DELETE /api/books/{id}` | — | Книга не найдена | `Deleted` | `404 Not Found` |

**Начальное состояние:** `[*]` → `Created` (создание книги).
**Конечное состояние:** `Deleted` → `[*]` (удаление книги).

## 3. Негативные сценарии (перехода нет)

| Событие | Условие нарушения | Результат | Состояние |
|---|---|---|---|
| `POST /api/books` | Пустое имя/автор/описание, `Price ≤ 0` | `400 Bad Request` со списком ошибок | Остаётся `[*]`, запись не создаётся |
| `POST /api/books` | Несуществующая категория | `400 Bad Request` | Остаётся `[*]` |
| `POST /api/books` | Файл не изображение | `400 Bad Request` | Остаётся `[*]` |
| `PUT /api/books/{id}` | Невалидные данные | `400 Bad Request` | Остаётся `Published`/`Updated` |
| `PUT /api/books/{id}` | Книга не найдена | `404 Not Found` | Состояние не меняется |
| `DELETE /api/books/{id}` | Книга не найдена | `404 Not Found` | Состояние не меняется |
| Любой запрос | Нет JWT | `401 Unauthorized` | Состояние не меняется |
| `POST/PUT/DELETE` | Нет роли `POWER-USER` | `403 Forbidden` | Состояние не меняется |

## 4. Обоснование выбора сущности

- `Book` имеет полный и уже реализованный жизненный цикл: создание, чтение,
  изменение, удаление.
- Переходы можно проверить через реальные HTTP-методы, а не через внутренние поля.
- Для сущности есть начальное (`[*]`) и конечное (`Deleted`) состояния.
- Сценарий хорошо ложится на сценарные тесты ЛР №2: последовательность
  `POST → GET → PUT → GET → DELETE → GET` переводит сущность по состояниям.

## 5. Связь со сценарными тестами

| Переход | Тест |
|---|---|
| T1 | `ApiBookLifecycleTests.CreateBook_ReturnsCreatedAndPersistsBook` |
| T2 | `ApiBookLifecycleTests.CreatedBook_AppearsInCatalog` |
| T3, T5 | `ApiBookLifecycleTests.UpdateBook_ChangesFieldsAndKeepsBookReadable` |
| T4 | `ApiBookLifecycleTests.UpdateBook_Twice_KeepsLatestValues` |
| T6, T8 | `ApiBookLifecycleTests.DeleteBook_RemovesBookAndReturnsNotFound` |
| Негативные | `ApiBookLifecycleTests.CreateBook_WithInvalidData_ReturnsBadRequest`, `UpdateMissingBook_ReturnsNotFound` |
