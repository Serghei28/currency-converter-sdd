# Research: BNM Currency Converter

**Date**: 2026-12-01  
**Scope**: Resolve technology and provider questions needed for the implementation plan.

## Decisions

### Windows desktop framework and runtime

- **Decision**: Use WPF on .NET 10 LTS, targeting Windows desktop.
- **Rationale**: The clarified scope is Windows-only. WPF is Microsoft's Windows-only .NET UI framework and includes XAML, controls, data binding, and accessibility capabilities. .NET 10 is an active LTS release with support listed through 2028-11-14.
- **Alternatives considered**:
  - WinUI 3: also Windows-focused, but adds a newer UI stack without a required capability that justifies the extra choice.
  - Avalonia or another cross-platform UI: not selected because macOS and Linux are outside v1 scope.
  - .NET 11 STS: current but has a shorter support term than an LTS release.
- **Sources**: [WPF overview](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/); [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).

### BNM response contract and date handling

- **Decision**: Consume the official XML endpoint with the requested date in `DD.MM.YYYY` form. Treat the response's `ValCurs` `Date` attribute as the effective rate date, not the requested date. Parse each `Valute` entry's `CharCode`, `Nominal`, and `Value`; MDL is the implicit base currency and is represented internally as 1 MDL per 1 MDL.
- **Rationale**: A live sample for `01.12.2026` returned `ValCurs Date="01.12.2026"` and `Valute` entries containing `CharCode`, `Nominal`, and `Value`. Entries such as HUF showed `Nominal=100`; therefore, conversion must normalize `Value` by `Nominal`. A live request for Sunday `29.11.2026` also returned a populated XML set, so the client must inspect the actual response instead of assuming every weekend response is empty.
- **Date fallback decision**: Request the desired date first. If the response is a well-formed empty rate set, try earlier calendar dates until the first valid set is found and display its returned date. Stop the search on transport failure or malformed content and offer a valid local cache instead. This follows the spec's “latest available” rule without treating a failed provider response as a valid empty date.
- **Alternatives considered**:
  - Assume the requested date is always the effective date: rejected because the response explicitly carries its own date.
  - Assume BNM always returns empty on weekends: rejected by the populated Sunday sample.
  - Replace data with a partially parsed response: rejected because it can silently omit currencies and conflicts with the cache-integrity requirement.
- **Source**: [Official BNM XML endpoint, 01.12.2026 sample](https://www.bnm.md/en/official_exchange_rates?get_xml=1&date=01.12.2026); [Official BNM XML endpoint, 29.11.2026 sample](https://www.bnm.md/en/official_exchange_rates?get_xml=1&date=29.11.2026).

### Arithmetic and result presentation

- **Decision**: Use .NET `decimal` for input amounts, nominal values, rates, and conversion arithmetic. Normalize each quote to the rate per one currency unit, calculate through the MDL base, retain available precision until presentation, then display no more than six fractional digits without rounding.
- **Rationale**: This avoids binary floating-point representation for base-10 rate values and preserves the user's explicit display decision. The calculation rule remains independent of the UI's text formatting.
- **Alternatives considered**:
  - Binary floating-point: rejected for monetary arithmetic.
  - Round to a currency's conventional minor-unit precision: rejected because the user explicitly chose up to six fractional digits without additional rounding.
- **Source**: [.NET `Decimal` API](https://learn.microsoft.com/en-us/dotnet/api/system.decimal?view=net-10.0).

### Local persistence

- **Decision**: Store the last fully validated rate set as JSON below the current user's Local Application Data directory, using the built-in `System.Text.Json` library. Write a temporary file and replace the active cache only after serialization and validation succeed.
- **Rationale**: The cache is small, local, and single-user; a database would add operational complexity without a product need. Per-user application data is the platform-provided location for user-specific application data, and `System.Text.Json` is included in modern .NET.
- **Alternatives considered**:
  - Database: rejected as unnecessary for one compact rate set.
  - Store in the installation directory: rejected because it may not be writable and is not user-specific.
- **Sources**: [Environment.SpecialFolder](https://learn.microsoft.com/en-us/dotnet/api/system.environment.specialfolder?view=net-10.0); [System.Text.Json overview](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/overview).

### Testing

- **Decision**: Use MSTest and `dotnet test`. Keep parser, conversion, validation, and cache tests independent of the GUI. Exercise the provider adapter at its HTTP boundary with controlled XML and transport outcomes.
- **Rationale**: MSTest is documented as a first-class .NET unit-testing workflow, and the Microsoft guide uses the standard `dotnet test` command. Controlled HTTP responses make empty, malformed, and network-failure cases deterministic.
- **Alternatives considered**:
  - Manual-only testing: rejected because the specification requires automated unit tests.
  - Live BNM calls in unit tests: rejected because external availability and changing rates make unit tests nondeterministic.
- **Source**: [Get started with C# and MSTest](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-csharp-with-mstest).

## Resolved Technical Context

- **Language/runtime**: C# / .NET 10 LTS.
- **UI**: WPF; Russian-only, keyboard-accessible Windows desktop.
- **Provider**: Official BNM XML endpoint; no credentials or third-party rate source.
- **Cache**: Per-user JSON file; only replace after complete validation.
- **Arithmetic**: `decimal`, nominal-aware cross conversion, display capped at six fractional digits without rounding.
- **Tests**: MSTest unit tests plus deterministic provider-boundary tests.

## Remaining Assumptions

- The supported minimum Windows version follows the current .NET 10 WPF support matrix and is verified during implementation/release setup.
- There is no numeric network-response SLA in the specification; the UI remains responsive and clearly reports waiting, failure, and cache availability.
