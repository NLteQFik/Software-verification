# Лабораторная работа №4. Совместимость, API, безопасность и UI-автоматизация

**Проект:** `WEB_453502_ARESHCHANKA` (BookStore).
**Дисциплина:** «Тестирование программного обеспечения».
**Выполнил:** студент группы WEB-453502, Арещенко.
**Дата:** декабрь 2026.

## 1. Цель работы

Проверить вёрстку и совместимость клиентской части, протестировать API в
Postman, выполнить базовые проверки безопасности и автоматизировать UI-тесты с
помощью Playwright/Page Object.

## 2. Что сделано

1. **Вёрстка и совместимость:** 12 прогонов (Chromium, Firefox, WebKit ×
   360/768/1280 + iPhone 13), 19 проверок на прогон.
2. **API:** Postman-коллекция из 25 запросов и 44 assertions, запуск через Newman
   с HTML-отчётом.
3. **Безопасность:** 13 проверок (401/403, IDOR, утечки, SQL-подобный ввод,
   логирование).
4. **UI-автоматизация:** 17 Playwright-тестов с Page Object, явными ожиданиями и
   скриншотами.

## 3. Совместимость и вёрстка

| Проверка | Результат |
|---|---|
| 3 карточки, сетка Bootstrap | ✅ все браузеры |
| Изображения и пропорции 2:3 | ✅ |
| Длинные/короткие строки | ✅ внутри карточки |
| Пустая категория | ✅ сообщение |
| Пагинация, 12 страниц | ✅ |
| Нет горизонтальной прокрутки на 360 px | ❌ у всех движков (5 px) |
| Ссылка «Каталог» | ✅ |
| Фокус в поле логина | ✅ |
| Логотип ведёт на главную | ❌ `href="#"` |
| Favicon `/favicon.ico` | ✅ 200; явной `<link>` нет |
| Hover на кнопке | ✅ |
| Console errors | 0 |
| Unexpected 404 | 0 |
| Failed requests | 0 |
| Mobile emulation | ✅ (кроме логотипа) |

Подробная матрица — [`Compatibility.md`](Compatibility.md).
Скриншоты — `Evidence/Lab4/compat_*.png`, JSON — `Evidence/Lab4/compatibility-results.json`.

**Найденные дефекты вёрстки:** D-12 (логотип), D-13 (пагинатор на 360 px),
D-14 (favicon-link), D-15 (`<title>Index`).

## 4. API в Postman/Newman

- Коллекция: [`QA/Postman/BookStore.postman_collection.json`](../QA/Postman/BookStore.postman_collection.json).
- 25 запросов, 44 assertions, **0 failed**, среднее время 26 мс.
- Проверены: логин, список/фильтр/пагинация, CRUD книг, CRUD категорий, 401/403/404,
  валидация, связывание токена и `bookId`.
- HTML-отчёт: `Evidence/Lab4/postman-report.html` / `postman-report.png`.

Подробно — [`ApiTesting.md`](ApiTesting.md).

## 5. Безопасность

| Проверка | Результат |
|---|---|
| `/Admin/Books` без авторизации | 401 |
| `/Admin/Books` с ролью USER | 403 |
| `/Admin/Books` с POWER-USER | 200 |
| IDOR: PUT/DELETE чужой книги USER | 403, данные целы |
| Ошибки без стека/SQL/путей | ✅ |
| SQL-подобный ввод | 404, без SQL-ошибки |
| Логирование 404 | ✅ |
| CSRF в корзине | ❌ ISSUE-005 |
| Секрет в appsettings | ❌ ISSUE-011 |

Подробно — [`Security.md`](Security.md).

## 6. UI-автоматизация

- Playwright Python, Page Object (`CatalogPage`, `AdminBooksPage`).
- 17/17 тестов пройдены.
- Каждый тест создаёт свои данные, корзина очищается, используются явные ожидания.
- При падении сохраняется `*_failure.png`.
- Результаты: `Evidence/Lab4/ui-results.json`, скриншоты `Evidence/Lab4/ui/*.png`.

Подробно — [`Automation.md`](Automation.md).

## 7. Итоги

| Набор | Результат |
|---|---|
| Совместимость | 3 замечания (логотип, 360 px, favicon-link) |
| Postman/Newman | 25/25 запросов, 44/44 assertions |
| Безопасность | 13/13 проверок; 2 риска (CSRF, секрет) |
| UI-автоматизация | 17/17 |
| Console/Network | ошибок и неожиданных 404 нет |

## 8. Документы

- [`Compatibility.md`](Compatibility.md) — матрица «проверка × браузер».
- [`ApiTesting.md`](ApiTesting.md) — коллекция и результаты.
- [`Security.md`](Security.md) — проверки безопасности.
- [`Automation.md`](Automation.md) — Page Object и автотесты.
- [`../Lab3/Defects.md`](Defects.md) — дефекты.

