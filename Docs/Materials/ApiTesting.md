# Тестирование API в Postman/Newman – ЛР №4

**Коллекция:** [`QA/Postman/BookStore.postman_collection.json`](../../QA/Postman/BookStore.postman_collection.json).
**Отчёт:** `Evidence/Lab4/postman-report.html`, `Evidence/Lab4/postman-report.png`.
**Инструмент:** Postman-коллекция + Newman 6.2.3 (`newman-reporter-htmlextra`).
**Окружение:** TestHost `http://127.0.0.1:7010`.

> В TestHost нет реального Keycloak, поэтому используется тестовый endpoint
> `POST /api/test-auth/login`, который выдаёт `admin-token` или `user-token`.
> Коллекция демонстрирует связывание запросов: токен сохраняется в переменную и
> используется в последующих запросах.

## 1. Состав коллекции

| Папка | Запросы | Что проверяется |
|---|---|---|
| 01. Auth | 3 | Login admin/user, неверный пароль, выдача токена |
| 02. Books | 13 | Список, фильтр, пагинация, CRUD, негативные, 404 |
| 03. Categories | 6 | Список, создание, чтение, обновление, удаление, 404 |
| 04. Security | 3 | 403 без роли, 401 без токена, 404 неизвестного endpoint |

Всего **25 запросов**, **44 assertions**; все прошли.

## 2. Связывание запросов и переменные

Коллекция использует переменные:

- `baseUrl` – адрес TestHost;
- `token` – токен администратора (из Login admin);
- `userToken` – токен пользователя (из Login user);
- `bookId` – id созданной книги (из Create book);
- `categoryId` – id созданной категории.

Пример test-script после Login admin:

```javascript
const body = pm.response.json();
pm.collectionVariables.set('token', body.token);
```

Далее коллекционный auth `Bearer {{token}}` автоматически подставляет токен.

## 3. Позитивные проверки

| Запрос | Ожидание | Проверки |
|---|---|---|
| Login admin | 200 | token – строка, role = POWER-USER |
| Login user | 200 | role = USER |
| Get book list | 200 | `successfull=true`, 3 items, поля id/name/author/price |
| Get fantasy books | 200 | непустой список, все `categoryId=1` |
| Get book by id | 200 | id = 1 |
| Create book | 201 | id > 0, name совпадает, `bookId` сохранён |
| Get created book | 200 | имя из Create |
| Update book | 204 | – |
| Get updated book | 200 | name/price обновлены |
| Delete created book | 204 | – |
| Categories CRUD | 200/201/204 | создание, чтение, update, delete |
| User cannot create | 403 | роль не позволяет |
| Anonymous cannot create | 401 | нет токена |

## 4. Негативные проверки

| Запрос | Ожидание | Результат |
|---|---|---|
| Login invalid password | 401 | ✅ |
| Get books without auth | 401 | ✅ |
| Get missing book | 404 | ✅ |
| Create invalid book | 400 | ✅ |
| Update missing book | 404 | ✅ |
| Get deleted book | 404 | ✅ |
| Get missing category | 404 | ✅ |
| Unknown endpoint | 404 | ✅ |

## 5. Результаты Newman

```text
requests: 25, failed: 0
test-scripts: 25, failed: 0
assertions: 44, failed: 0
total run duration: 2.7 s
average response time: 26 ms
```

Полный HTML-отчёт: `Evidence/Lab4/postman-report.html`.

## 6. Как запустить

```powershell
# TestHost должен быть запущен
dotnet run --project WEB_453502_ARESHCHANKA.TestHost

# Newman
newman run QA\Postman\BookStore.postman_collection.json `
  --reporters cli,htmlextra `
  --reporter-htmlextra-export Docs\Materials\Evidence\Lab4\postman-report.html
```

## 7. Замечания

- В реальном приложении логин выполняет Keycloak; коллекция использует тестовый
  endpoint, чтобы проверять API без Docker.
- `GET /api/books?pageNo=999` возвращает 200 + `successfull=false` – это
  зафиксировано в ISSUE-007, но не ломает коллекцию (проверка структуры).
- Для multipart-запросов используется поле `book` (JSON-строка) и необязательное
  поле `file`.

