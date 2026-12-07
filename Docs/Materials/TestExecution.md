# Результаты выполнения тест-кейсов – ЛР №3

**Дата выполнения:** 7 декабря 2026.
**Окружение:** TestHost `http://127.0.0.1:7010` (SQLite, тестовая auth-схема),
Playwright Chromium, Python 3.12, Postman/Newman 6.2.3.
**Тестовые данные:** 7+ категорий, 36 книг, включая длинные/короткие названия и
пустую категорию.

## 1. Сводка

| Метрика | Значение |
|---|---|
| Запланировано тест-кейсов | 34 |
| Выполнено | 33 |
| Пройдено | 29 |
| Не пройдено | 4 |
| Заблокировано | 1 (TC-33, Keycloak) |
| Процент выполнения | 33 / 34 = **97,06 %** |
| Процент успешного прохождения | 29 / 33 = **87,88 %** |
| Покрытие требований тест-кейсами | 32 / 32 = **100 %** |
| Покрытие кода (ЛР №2) | **97,34 %** строк |

Не пройдены: TC-20 (ISSUE-007), TC-23 (ISSUE-008), TC-30 (ISSUE-004),
TC-31 (ISSUE-003). Это подтверждённые дефекты, а не ошибки тест-кейсов.

## 2. Результаты по тест-кейсам

| ID | Требование | Статус | Фактический результат / доказательство |
|---|---|---|---|
| TC-01 | FR-01 | ✅ Passed | 3 карточки, 200. `Evidence/Lab3/ui/TC-01.png` |
| TC-02 | FR-01 | ✅ Passed | API без авторизации → 401. `api-results.json` (API-02) |
| TC-03 | FR-02 | ✅ Passed | Страница 2, active=2. `Evidence/Lab3/ui/TC-05.png` |
| TC-04 | FR-04 | ✅ Passed | 200, фрагмент без `<html>`. `Evidence/Lab3/ajax-partial.html` |
| TC-05 | FR-03 | ✅ Passed | URL `/Catalog/fantasy`, только fantasy. `TC-07.png` |
| TC-06 | FR-03 | ✅ Passed | «Книги не найдены». `TC-08.png` |
| TC-07 | FR-05 | ✅ Passed | Поля карточки и изображение. `TC-10.png` |
| TC-08 | FR-05, NFR-06 | ✅ Passed | Длинный текст внутри карточки. `TC-11.png` |
| TC-09 | FR-06 | ✅ Passed | Счётчик `(1)`. `TC-12.png` |
| TC-10 | FR-06 | ✅ Passed | Счётчик `(2)`. `TC-13.png` |
| TC-11 | FR-07 | ✅ Passed | Счётчик `(0)`. `TC-14.png` |
| TC-12 | FR-07 | ✅ Passed | Очистка → `(0)`. `TC-15.png` |
| TC-13 | FR-08 | ✅ Passed | Сумма > 0. `TC-16.png` |
| TC-14 | FR-09 | ✅ Passed | 3 строки в админке. `TC-17.png` |
| TC-15 | FR-10 | ✅ Passed | Книга создана и найдена в API. `TC-18.png` |
| TC-16 | FR-10 | ✅ Passed | Ошибки валидации, книга не создана. `TC-19.png` |
| TC-17 | FR-11 | ✅ Passed | Имя обновлено. `TC-20.png` |
| TC-18 | FR-12 | ✅ Passed | Книга удалена. `TC-21.png` |
| TC-19 | FR-13 | ✅ Passed | 3 / ≤20 / 1 запись. API-01/04/05 |
| TC-20 | FR-13 | ❌ Failed | Ожидался 404/400, факт 200 + `successfull=false` (ISSUE-007) |
| TC-21 | FR-14 | ✅ Passed | 200 / 404. API-07/08 |
| TC-22 | FR-15 | ✅ Passed | 201/200/400. API-09/10/13 |
| TC-23 | FR-16 | ❌ Failed | Пустой `Description` принят: 204 (ISSUE-008) |
| TC-24 | FR-17 | ✅ Passed | 204 / 404 / 404. API-15/16/17 |
| TC-25 | FR-18 | ✅ Passed | CRUD категорий. API-20…25 |
| TC-26 | FR-20 | ✅ Passed | 401/403/200. API-18/19, SEC-01…03 |
| TC-27 | NFR-02 | ✅ Passed | IDOR-попытки → 403, данные целы. SEC-04…07 |
| TC-28 | NFR-04 | ✅ Passed | Нет стека/SQL/путей. SEC-08…12 |
| TC-29 | FR-22 | ✅ Passed | В логе `---> request ... returns 404`. `Evidence/Lab4/security-log.txt` |
| TC-30 | NFR-03 | ❌ Failed | `fake.jpg` с текстом принят: 201 (ISSUE-004) |
| TC-31 | NFR-09 | ❌ Failed | Категория с книгой удалена, книга исчезла (ISSUE-003) |
| TC-32 | NFR-01 | ✅ Passed | 50 users: p95 47 мс, 0 ошибок; деградация на 1600 |
| TC-33 | FR-19 | ⚠️ Blocked | Keycloak недоступен; проверено unit-тестами ЛР №2 |
| TC-34 | FR-21 | ✅ Passed | Кэш инвалидируется; сценарий ЛР №2 |

## 3. Результаты наборов

| Набор | Всего | Passed | Failed | Отчёт |
|---|---:|---:|---:|---|
| UI Playwright (`QA/Lab3_ui_tests.py`) | 17 | 17 | 0 | `Evidence/Lab3/ui-results.json`, `Evidence/Lab3/ui/*.png` |
| API Python (`QA/Lab3_api_tests.py`) | 30 | 25 | 5 | `Evidence/Lab3/api-results.json`, `Evidence/Lab3/api-report.html` |
| Security (`QA/Lab4_security_tests.py`) | 13 | 13 | 0 | `Evidence/Lab4/security-results.json`, `Evidence/Lab4/security-log.txt` |
| Postman/Newman | 25 запросов / 44 assertions | 25 / 44 | 0 | `Evidence/Lab4/postman-report.html` |
| Compatibility | 16 прогонов × 19 проверок | см. Lab4 | 3 замечания (логотип, 360 px, favicon-link) | `Evidence/Lab4/compatibility-results.json` |
| Load | 10 профилей; recovery отдельно | 10 | 0 | `Evidence/Lab5/load-summary.json` |

## 4. Скриншоты (выборочно)

![Каталог](Evidence/Lab3/ui/TC-01.png)

![Корзина](Evidence/Lab3/ui/TC-12.png)

![Админка](Evidence/Lab3/ui/TC-17.png)

![API report](Evidence/Lab3/api-report.png)

![Postman report](Evidence/Lab4/postman-report.png)

![Нагрузка](Evidence/Lab5/load-chart.png)

Полный список файлов – в `Evidence/Lab3/ui/`, `Evidence/Lab4/`, `Evidence/Lab5/`.

## 5. Выводы

- Все высокоприоритетные функциональные требования покрыты тест-кейсами.
- 4 тест-кейса завершились дефектами; они оформлены в [`Defects.md`](Defects.md).
- 1 тест-кейс заблокирован отсутствием Keycloak; это ограничение окружения,
  а не дефект приложения.
- UI-сценарии стабильны: 17/17; API – 25/30, все 5 падений связаны с
  известными дефектами (ISSUE-003/004/007/008).

