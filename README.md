# BNM Currency Converter / Конвертер валют BNM

[English](#english) | [Русский](#русский)

---

## English

A Windows desktop WPF application for currency conversion based on the official exchange rates of the National Bank of Moldova (BNM). The user interface is exclusively in Russian, supports full keyboard navigation and UI Automation accessibility, and separates domain, rate-loading, conversion, and persistence logic into a dedicated core library.

### Features

- **Bidirectional and cross-currency conversion**: Converts amounts in both directions and between any supported currencies (including `MDL` as the base currency) using `decimal` arithmetic and BNM `Nominal` normalization (`Value / Nominal`). Converting between identical currencies returns the original positive amount unchanged. Calculated amounts are truncated to at most 6 fractional digits without rounding.
- **Official BNM data source**: Fetches official XML exchange rates from `https://www.bnm.md/en/official_exchange_rates?get_xml=1&date=DD.MM.YYYY`, parses and validates `ValCurs/@Date` and every `Valute` entry (`CharCode`, `NumCode`, `Nominal`, `Name`, `Value`), and includes `MDL` (`Nominal=1`, `Value=1`).
- **Persistent local JSON cache**: Saves the latest fully validated rate set to `%LOCALAPPDATA%\BnmCurrencyConverter\rates-cache.json` using atomic file replacement. Empty or malformed provider responses never overwrite a valid existing cache.
- **Offline mode with explicit consent**: When online retrieval fails (network/transport error or malformed response) and a valid local cache exists, the application remains responsive, displays the cached effective date, and asks the user to confirm before activating cached rates. Results calculated from cache are explicitly labeled as cached. When no valid cache exists, conversion remains disabled without crashing.
- **Weekend and holiday fallback**: If BNM returns a well-formed empty XML set for the requested date, the lookup service walks backward day by day until it finds the latest published valid rate set and discloses its actual effective date. Lookup stops immediately on transport errors or malformed responses.
- **Input validation and accessibility**: Accepts positive decimal amounts using either `.` or `,` as the sole decimal separator; rejects blank input, zero, negative values, non-numeric characters, multiple decimal separators, and grouping separators. Keeps the Convert button disabled until the amount, both selected currencies, and an active rate set are valid. Supports full keyboard navigation (`TabIndex`, `Enter` to convert) and `AutomationProperties`.

### Requirements

- **Operating System**: Windows (targets `net10.0-windows` with WPF)
- **SDK**: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (verified with `10.0.404`)
- **Network**: Internet connection to fetch live BNM rates (optional if a valid local cache was previously saved)

### Installing Dependencies

From the repository root:

```powershell
dotnet restore CurrencyConverter.sln
```

### Build and Run

Build the entire solution:

```powershell
dotnet build CurrencyConverter.sln
```

Run the desktop application:

```powershell
dotnet run --project src/CurrencyConverter.App/CurrencyConverter.App.csproj
```

### Running Unit Tests

```powershell
dotnet test CurrencyConverter.sln
```

> **Note**: `tests/CurrencyConverter.Tests` currently contains the MSTest project skeleton (`CurrencyConverter.Tests.csproj` and `MSTestSettings.cs`) without test cases yet (`dotnet test` builds the test assembly and reports 0 available tests).

### Project Structure

```text
.
├── CurrencyConverter.sln
├── README.md
├── specs/
│   └── 001-bnm-currency-converter/
│       ├── checklists/
│       │   └── requirements.md
│       ├── contracts/
│       │   ├── bnm-rate-source.md
│       │   └── desktop-ui.md
│       ├── data-model.md
│       ├── plan.md
│       ├── quickstart.md
│       ├── research.md
│       ├── spec.md
│       └── tasks.md
├── src/
│   ├── CurrencyConverter.App/
│   │   ├── App.xaml
│   │   ├── App.xaml.cs
│   │   ├── AssemblyInfo.cs
│   │   ├── CurrencyConverter.App.csproj
│   │   ├── Resources/
│   │   │   ├── Strings.ru.xaml
│   │   │   └── Theme.xaml
│   │   ├── ViewModels/
│   │   │   └── CurrencyConverterViewModel.cs
│   │   └── Views/
│   │       ├── MainWindow.xaml
│   │       └── MainWindow.xaml.cs
│   └── CurrencyConverter.Core/
│       ├── CurrencyConverter.Core.csproj
│       ├── Conversion/
│       │   ├── AmountParser.cs
│       │   └── ConversionCalculator.cs
│       ├── Domain/
│       │   ├── ConversionRequest.cs
│       │   ├── ConversionResult.cs
│       │   ├── CurrencyRate.cs
│       │   └── ExchangeRateSet.cs
│       ├── Persistence/
│       │   └── JsonRateCache.cs
│       └── Rates/
│           ├── BnmRateClient.cs
│           ├── BnmRateParser.cs
│           ├── RateAvailabilityService.cs
│           ├── RateAvailabilityState.cs
│           └── RateLookupService.cs
└── tests/
    └── CurrencyConverter.Tests/
        ├── CurrencyConverter.Tests.csproj
        └── MSTestSettings.cs
```

### Spec Kit Specifications

All project specifications, architecture plans, contracts, and task definitions are stored in [`specs/`](specs/):

- [Feature Directory (`001-bnm-currency-converter`)](specs/001-bnm-currency-converter/)
- [Specification (`spec.md`)](specs/001-bnm-currency-converter/spec.md)
- [Implementation Plan (`plan.md`)](specs/001-bnm-currency-converter/plan.md)
- [Tasks (`tasks.md`)](specs/001-bnm-currency-converter/tasks.md)
- [Data Model (`data-model.md`)](specs/001-bnm-currency-converter/data-model.md)
- [BNM Rate Source Contract (`contracts/bnm-rate-source.md`)](specs/001-bnm-currency-converter/contracts/bnm-rate-source.md)
- [Desktop UI Contract (`contracts/desktop-ui.md`)](specs/001-bnm-currency-converter/contracts/desktop-ui.md)

---

## Русский

Настольное Windows-приложение на WPF для конвертации валют по официальным курсам Национального банка Молдовы (BNM). Пользовательский интерфейс выполнен полностью на русском языке, поддерживает управление с клавиатуры и средства доступности (UI Automation), а бизнес-логика, работа с сетью и кэшем вынесены в отдельную библиотеку ядра.

### Функции

- **Конвертация в обе стороны и кросс-курсы**: выполняет расчёты в обоих направлениях и между любыми поддерживаемыми валютами (включая базовую валюту `MDL`) с использованием арифметики `decimal` и нормализацией по номиналу BNM (`Value / Nominal`). При выборе одинаковой исходной и целевой валюты возвращает введённую сумму без изменений. Итоговая сумма отображается с точностью до 6 знаков после запятой без округления (усечение).
- **Официальный источник данных BNM**: загружает официальный XML с `https://www.bnm.md/en/official_exchange_rates?get_xml=1&date=DD.MM.YYYY`, выполняет полный разбор и валидацию даты `ValCurs/@Date` и каждой записи `Valute` (`CharCode`, `NumCode`, `Nominal`, `Name`, `Value`), а также добавляет `MDL` (`Nominal=1`, `Value=1`).
- **Локальное кэширование**: сохраняет последний полностью проверенный набор курсов в `%LOCALAPPDATA%\BnmCurrencyConverter\rates-cache.json` с атомарной заменой файла. Пустые или некорректные ответы BNM никогда не перезаписывают исправный кэш.
- **Работа без сети**: при сбое сети или получении некорректного ответа, если есть действительный локальный кэш, приложение остаётся работоспособным, показывает дату сохранённых курсов и запрашивает явное подтверждение пользователя перед их активацией. Результаты из кэша явно маркируются как данные локального кэша. При отсутствии кэша конвертация остаётся недоступной без аварийного завершения.
- **Обработка выходных и праздничных дней**: если BNM возвращает корректный пустой XML на запрошенную дату, сервис поиска последовательно проверяет предыдущие календарные даты до первого действительного набора курсов и отображает его фактическую дату. При сетевой ошибке или повреждённом XML поиск немедленно останавливается.
- **Валидация некорректного ввода и доступность**: принимает положительные числа с точкой или запятой в качестве единственного десятичного разделителя; отклоняет пустой ввод, ноль, отрицательные числа, нечисловые символы, несколько разделителей и разделители групп разрядов. Кнопка конвертации остаётся неактивной до корректного ввода суммы, выбора обеих валют и наличия активного набора курсов. Поддерживается навигация с клавиатуры (`TabIndex`, `Enter`) и `AutomationProperties`.

### Требования

- **Операционная система**: Windows (целевая платформа `net10.0-windows`, WPF)
- **SDK**: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (проверено на `10.0.404`)
- **Сеть**: доступ в интернет для загрузки актуальных курсов BNM (для работы с ранее сохранённым кэшем сеть не требуется)

### Установка зависимостей

Из корня репозитория:

```powershell
dotnet restore CurrencyConverter.sln
```

### Сборка и запуск

Сборка всего решения:

```powershell
dotnet build CurrencyConverter.sln
```

Запуск настольного приложения:

```powershell
dotnet run --project src/CurrencyConverter.App/CurrencyConverter.App.csproj
```

### Запуск юнит-тестов

```powershell
dotnet test CurrencyConverter.sln
```

> **Примечание**: сейчас `tests/CurrencyConverter.Tests` содержит каркас проекта MSTest (`CurrencyConverter.Tests.csproj` и `MSTestSettings.cs`) без написанных тестовых сценариев (`dotnet test` собирает тестовую сборку и сообщает об отсутствии доступных тестов).

### Структура проекта

```text
.
├── CurrencyConverter.sln
├── README.md
├── specs/
│   └── 001-bnm-currency-converter/
│       ├── checklists/
│       │   └── requirements.md
│       ├── contracts/
│       │   ├── bnm-rate-source.md
│       │   └── desktop-ui.md
│       ├── data-model.md
│       ├── plan.md
│       ├── quickstart.md
│       ├── research.md
│       ├── spec.md
│       └── tasks.md
├── src/
│   ├── CurrencyConverter.App/
│   │   ├── App.xaml
│   │   ├── App.xaml.cs
│   │   ├── AssemblyInfo.cs
│   │   ├── CurrencyConverter.App.csproj
│   │   ├── Resources/
│   │   │   ├── Strings.ru.xaml
│   │   │   └── Theme.xaml
│   │   ├── ViewModels/
│   │   │   └── CurrencyConverterViewModel.cs
│   │   └── Views/
│   │       ├── MainWindow.xaml
│   │       └── MainWindow.xaml.cs
│   └── CurrencyConverter.Core/
│       ├── CurrencyConverter.Core.csproj
│       ├── Conversion/
│       │   ├── AmountParser.cs
│       │   └── ConversionCalculator.cs
│       ├── Domain/
│       │   ├── ConversionRequest.cs
│       │   ├── ConversionResult.cs
│       │   ├── CurrencyRate.cs
│       │   └── ExchangeRateSet.cs
│       ├── Persistence/
│       │   └── JsonRateCache.cs
│       └── Rates/
│           ├── BnmRateClient.cs
│           ├── BnmRateParser.cs
│           ├── RateAvailabilityService.cs
│           ├── RateAvailabilityState.cs
│           └── RateLookupService.cs
└── tests/
    └── CurrencyConverter.Tests/
        ├── CurrencyConverter.Tests.csproj
        └── MSTestSettings.cs
```

### Спецификации Spec Kit

Все спецификации проекта, план реализации, контракты и список задач находятся в папке [`specs/`](specs/):

- [Папка фичи (`001-bnm-currency-converter`)](specs/001-bnm-currency-converter/)
- [Спецификация (`spec.md`)](specs/001-bnm-currency-converter/spec.md)
- [План реализации (`plan.md`)](specs/001-bnm-currency-converter/plan.md)
- [Задачи (`tasks.md`)](specs/001-bnm-currency-converter/tasks.md)
- [Модель данных (`data-model.md`)](specs/001-bnm-currency-converter/data-model.md)
- [Контракт источника BNM (`contracts/bnm-rate-source.md`)](specs/001-bnm-currency-converter/contracts/bnm-rate-source.md)
- [Контракт настольного UI (`contracts/desktop-ui.md`)](specs/001-bnm-currency-converter/contracts/desktop-ui.md)
