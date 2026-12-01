# Quickstart and Validation: BNM Currency Converter

## Prerequisites

- Windows version supported by the selected .NET 10 desktop runtime.
- .NET 10 SDK.
- Internet access for the online-rate scenario; a previously saved valid cache for the offline scenario.

## Build, Test, and Run

From the repository root:

```powershell
dotnet restore CurrencyConverter.sln
dotnet test CurrencyConverter.sln
dotnet run --project src/CurrencyConverter.App/CurrencyConverter.App.csproj
```

## Acceptance Scenarios

1. **Online conversion**: With internet available, enter a positive amount, select two supported currencies, and convert. Confirm the result shows both currencies, the effective BNM date, and the online source.
2. **Nominal-aware conversion**: Select a currency whose BNM `Nominal` is greater than one and convert to/from MDL. Confirm the rate is normalized per currency unit.
3. **Same-currency conversion**: Select the same source and target currency. Confirm the amount is returned unchanged without an error.
4. **Input validation**: Try blank, text, zero, negative, and grouped values; confirm Convert stays disabled. Try positive decimal values using comma and period; confirm both are accepted.
5. **Precision display**: Convert an amount whose result has more than six fractional digits. Confirm only the first six are displayed and no rounding is applied.
6. **Keyboard/accessibility**: Complete a conversion without a mouse. Confirm labels, focus order, result, and error/status messages are available to assistive technology.
7. **Offline cache**: First load valid rates, then disconnect and restart. Confirm the app offers the cache, shows its effective date, and labels a conversion as cached after user consent.
8. **Bad provider data**: Run automated provider/cache tests with empty and malformed XML after a valid cache exists. Confirm the cache is unchanged and the UI offers it when appropriate.

See [the BNM source contract](./contracts/bnm-rate-source.md) and [the UI contract](./contracts/desktop-ui.md) for exact expected behavior.
