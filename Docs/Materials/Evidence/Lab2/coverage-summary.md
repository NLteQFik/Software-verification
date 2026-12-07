# Покрытие тестами (ЛР №2)

**Команда:**

```powershell
dotnet test WEB_453502_ARESHCHANKA.Tests\WEB_453502_ARESHCHANKA.Tests.csproj `
  --settings coverlet.runsettings `
  --collect:"XPlat Code Coverage"
```

**Результат:** 211 тестов, все пройдены.

| Метрика | Значение |
|---|---:|
| Покрытие строк | 97,34 % |
| Покрытие ветвей | 85,18 % |
| API, строки | 91,39 % |
| Domain, строки | 100 % |
| UI, строки | 99,26 % |

Полный отчёт Coverlet: [`coverage.cobertura.xml`](coverage.cobertura.xml).

Методика и исключения описаны в [`../../Testing.md`](../../Testing.md).
