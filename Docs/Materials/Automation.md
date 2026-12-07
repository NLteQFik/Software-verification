# Автоматизация UI-тестов – ЛР №4

**Инструмент:** Playwright for Python (Chromium, Firefox, WebKit).
**Скрипт:** [`QA/Lab3_ui_tests.py`](../../QA/Lab3_ui_tests.py) +
[`QA/Lab4_compatibility.py`](../../QA/Lab4_compatibility.py).
**Результаты:** `Evidence/Lab4/ui-results.json`, `Evidence/Lab4/ui/*.png`.

## 1. Page Object

В скрипте реализованы Page Object-классы:

```python
class CatalogPage:
    def open(self, category=None, page_no=1): ...
    def cards(self): ...
    def add_first(self): ...
    def open_cart(self): ...
    def remove_first(self): ...
    def clear_cart(self): ...

class AdminBooksPage:
    def open(self, page_no=1): ...
    def rows(self): ...
    def open_create(self): ...
    def fill_book(self, name, ...): ...
    def submit(self): ...
```

Тесты не обращаются к CSS-селекторам напрямую – только через методы страницы.
Это упрощает поддержку при изменении вёрстки.

## 2. Независимость тестов

- Перед каждым UI-тестом корзина очищается (`ensure_cart_empty`).
- Книги для create/edit/delete создаются через API с уникальным именем
  (`UI test book <timestamp>`, `UI edit book <timestamp>`), затем удаляются.
- Каждый тест начинается с навигации на нужную страницу; состояние предыдущего
  теста не используется.
- Для проверки ролей создаётся отдельный browser context с `X-Role: user`.

## 3. Явные ожидания

Используются:

- `page.wait_for_selector(...)`;
- `page.wait_for_load_state("networkidle")`;
- `expect(locator).to_have_count(...)`;
- `expect(locator).to_contain_text(...)`;
- `expect(page).to_have_url(re.compile(...))`.

Фиксированных `sleep` нет, кроме короткой паузы после клика по пагинации, где
проверяется обновлённый DOM.

## 4. Скриншоты при падении

`run_case` оборачивает каждый тест в `try/except`:

```python
try:
    page = action()
    page.screenshot(path=f".../{case_id}.png", full_page=True)
except Exception as exc:
    page.screenshot(path=f".../{case_id}_failure.png", full_page=True)
```

Даже успешные тесты сохраняют скриншот – это доказательство выполнения.

## 5. Набор тестов

| Тест | Сценарий |
|---|---|
| TC-01 | Каталог и 3 карточки |
| TC-05 | Пагинация |
| TC-07 | Фильтр по категории |
| TC-08 | Пустая категория |
| TC-10 | Карточка и изображение |
| TC-11 | Длинный текст |
| TC-12 | Добавление в корзину |
| TC-13 | Повторное добавление |
| TC-14 | Удаление позиции |
| TC-15 | Очистка корзины |
| TC-16 | Сумма корзины |
| TC-17 | Админский список |
| TC-18 | Создание книги |
| TC-19 | Валидация пустой формы |
| TC-20 | Редактирование |
| TC-21 | Удаление |
| TC-31 | Пользователь без роли не попадает в админку |

Итог: **17/17 passed**.

## 6. Плюсы и ограничения автоматизации

**Плюсы:** быстрый регресс, воспроизводимость, скриншоты, запуск в CI, экономия
времени на повторных проверках.

**Ограничения:** нет реального Keycloak/PostgreSQL, тестовый auth-заголовок,
скриншоты не заменяют визуальную экспертную оценку, браузерные движки могут
отличаться.

## 7. Запуск

```powershell
# TestHost
dotnet run --project WEB_453502_ARESHCHANKA.TestHost

# UI-тесты
python QA\Lab3_ui_tests.py

# Совместимость
python QA\Lab4_compatibility.py
```

