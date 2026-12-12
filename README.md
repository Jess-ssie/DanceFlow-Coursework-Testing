# DanceFlow

Веб-застосунок для організації змагань з бальних танців: клуби, танцюристи, змагання та реєстрація учасників.

Потрібні .NET SDK 10 і Google Chrome (для UI-тестів).

## Запуск застосунку

```
dotnet run --project src/DanceFlow.Web
```

Застосунок буде доступний за адресою http://localhost:5241. База даних створюється автоматично під час першого запуску.

## Запуск тестів

Модульні тести (xUnit, Moq):

```
dotnet test tests/DanceFlow.UnitTests
```

UI-тести (Selenium WebDriver, NUnit):

```
dotnet test tests/DanceFlow.UiTests
```
