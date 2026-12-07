# Статический анализ кода – ЛР №5

**Инструмент:** `dotnet format` (Roslyn analyzers + whitespace/style), SDK 11.0.100.
**Команды и логи:** `Evidence/Lab5/format-*.log`, `Evidence/Lab5/format-final-*.log`.

## 1. Что проверялось

- форматирование (пробелы, переносы, отступы);
- стиль кода (анализаторы .NET);
- ссылки на анализаторы;
- сборка проектов API, UI, Domain, Tests, TestHost.

## 2. Первый прогон

```powershell
dotnet format <project>.csproj --verify-no-changes --severity warn
```

Нарушения:

| Проект | Нарушение | Файл |
|---|---|---|
| UI | WHITESPACE: неверные пробелы/переносы | `Services/CategoryService/MemoryCategoryService.cs` (много строк) |
| Domain | WHITESPACE: лишний символ | `Models/ResponseData.cs` |
| API | нарушений нет (exit 0) | – |
| Tests | нарушений нет (exit 0) | – |
| TestHost | нарушений нет (exit 0) | – |

Это были именно форматирующие нарушения, а не логические ошибки.

## 3. Исправление

```powershell
dotnet format WEB_453502_ARESHCHANKA.UI\... --severity warn
dotnet format WEB_453502_ARESHCHANKA.Domain\... --severity warn
```

Изменения – только форматирование (`MemoryCategoryService`, `ResponseData`),
логика не менялась. После исправления все проекты проходят проверку:

| Проект | `--verify-no-changes` |
|---|---|
| API | exit 0 |
| UI | exit 0 |
| Domain | exit 0 |
| Tests | exit 0 |
| TestHost | exit 0 |

Логи: `Evidence/Lab5/format-final-WEB_453502_ARESHCHANKA.*.log`.

## 4. Что линтер нашёл и чего не нашёл

**Нашёл:** форматирование, пробелы, переносы.

**Не нашёл / не может найти:**

- логические ошибки (ISSUE-001, ISSUE-002, ISSUE-003);
- проблемы безопасности (CSRF, проверка содержимого файла, секреты);
- несоответствие требованиям;
- проблемы UX/вёрстки;
- проблемы производительности;
- недостающие тесты.

Для них нужны код-ревью, тесты, security-проверки, нагрузка и анализ требований.

## 5. Выводы

- Статический анализ полезен как быстрый «гигиенический» барьер в CI.
- Он не заменяет динамическое тестирование.
- В проекте после исправления нет нарушений форматирования/стиля уровня warning;
  логические дефекты остаются и задокументированы.
