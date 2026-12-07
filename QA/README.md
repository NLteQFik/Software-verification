# QA-скрипты и артефакты

Все проверки ЛР №3–5 запускаются против `WEB_453502_ARESHCHANKA.TestHost`
(`http://127.0.0.1:7010`), который использует SQLite и тестовую auth-схему.

## Запуск TestHost

```powershell
dotnet run --project WEB_453502_ARESHCHANKA.TestHost
```

## Скрипты

| Скрипт | Назначение | Отчёт |
|---|---|---|
| `Lab3_api_tests.py` | 30 API-проверок (CRUD, границы, роли, дефекты) | `Docs/Materials/Evidence/Lab3/api-results.json`, `api-report.html` |
| `Lab3_ui_tests.py` | 17 UI-тестов Playwright, Page Object, скриншоты | `Docs/Materials/Evidence/Lab3/ui-results.json`, `ui/*.png` |
| `Lab4_compatibility.py` | 4 браузера × 4 режима, 19 проверок | `Docs/Materials/Evidence/Lab4/compatibility-results.json`, `compat_*.png` |
| `Lab4_security_tests.py` | 401/403, IDOR, утечки, логирование | `Docs/Materials/Evidence/Lab4/security-results.json`, `security-log.txt` |
| `Lab5_Load/locustfile.py` | Профиль нагрузки | CSV в `Docs/Materials/Evidence/Lab5/` |
| `Lab5_Load/analyze.py` | Сводка и график p95/RPS | `load-summary.json`, `load-chart.png` |
| `Postman/BookStore.postman_collection.json` | 25 запросов, 44 assertions | `Docs/Materials/Evidence/Lab4/postman-report.html` |

## Зависимости

```powershell
pip install playwright locust requests matplotlib
python -m playwright install chromium firefox webkit
npm install -g newman newman-reporter-htmlextra
```

## Примеры

```powershell
python QA\Lab3_api_tests.py
python QA\Lab3_ui_tests.py
python QA\Lab4_compatibility.py
python QA\Lab4_security_tests.py

newman run QA\Postman\BookStore.postman_collection.json `
  --reporters cli,htmlextra `
  --reporter-htmlextra-export Docs\Materials\Evidence\Lab4\postman-report.html

locust -f QA\Lab5_Load\locustfile.py --headless -u 50 -r 10 -t 30s `
  --host http://127.0.0.1:7010 --csv Docs\Materials\Evidence\Lab5\load --only-summary
python QA\Lab5_Load\analyze.py
```

## GitHub Actions

- `.github/workflows/ci.yml` – сборка, тесты с покрытием, API/UI/security-проверки
  и Postman/Newman на каждый push/PR.
- `.github/workflows/load-test.yml` – ручной нагрузочный прогон Locust через
  `workflow_dispatch`.

## Ограничения

- Нет реального Keycloak/PostgreSQL/Redis; используется тестовая auth-схема и
  SQLite.
- Locust и TestHost работают на одной машине, поэтому нагрузочные результаты
  ориентировочные.
- Скриншоты UI – доказательство выполнения, а не эталон вёрстки.
