# Data Model: BNM Currency Converter

## Entities

### ExchangeRateSet

One complete, validated set of official BNM rates.

| Field | Meaning | Validation |
|---|---|---|
| `effectiveDate` | Date associated with the set by BNM | Required; parsed from `ValCurs/@Date` |
| `retrievedAtUtc` | Time the app successfully received the set | Required for downloaded sets |
| `rates` | Collection of supported currency quotes | Must contain one or more distinct valid currencies |
| `origin` | `online` or `cache` for the currently active set | Required for result disclosure |

### CurrencyRate

An official BNM quote for one currency against the implicit MDL base.

| Field | Meaning | Validation |
|---|---|---|
| `code` | ISO 4217 alphabetic currency code | Required, unique in the set |
| `numericCode` | BNM numeric code, when present | Retained for traceability |
| `name` | Display name supplied by BNM | Required for the currency selector |
| `nominal` | Number of currency units represented by the quote | Positive integer |
| `valueInMdl` | MDL value for `nominal` units | Positive decimal |

MDL is supplied by the application as the base quote `nominal=1`, `valueInMdl=1`; it need not appear as a `Valute` entry.

### ConversionRequest

| Field | Meaning | Validation |
|---|---|---|
| `amount` | User-entered amount | Positive decimal; accepts one comma or period decimal separator; no grouping separators |
| `sourceCurrency` | Currency being converted from | Required and present in the active set or MDL |
| `targetCurrency` | Currency being converted to | Required and present in the active set or MDL |

### ConversionResult

| Field | Meaning |
|---|---|
| `sourceAmount` | Validated amount from the request |
| `sourceCurrency` | Source ISO 4217 code |
| `targetAmount` | Calculated amount retained at decimal precision |
| `displayedTargetAmount` | Presentation capped at six fractional digits without rounding |
| `targetCurrency` | Target ISO 4217 code |
| `effectiveDate` | Date from the rate set used |
| `origin` | Online BNM or local cache |

Equal source and target currencies produce the same amount while retaining the active rate-set date and origin as context.

## Relationships and State

- An `ExchangeRateSet` contains many `CurrencyRate` entries and is the sole source for a `ConversionResult`.
- A `ConversionRequest` refers to two currency codes in the active set; MDL is always available as the base.
- The persisted cache contains one complete `ExchangeRateSet`. It is replaced only after the new set passes validation and is fully written.
- Rate availability states: `Loading`, `OnlineAvailable`, `CacheOffered`, `CacheActive`, and `Unavailable`.
- Conversion readiness is derived from a valid positive amount, two selected currencies, and an active usable rate set.

## Validation and Calculation Rules

- Reject the whole provider response if the XML root/date is invalid, the rate set is empty, a required rate field is missing or invalid, a nominal/value is non-positive, or a currency code is duplicated.
- Parse amounts and BNM rate values using invariant decimal rules; apply the user's comma-or-period input rule only at the UI boundary.
- Normalize a BNM quote to MDL per one unit as `valueInMdl / nominal`.
- For different currencies, calculate `source amount × source MDL-per-unit ÷ target MDL-per-unit`. For identical currencies, return the amount unchanged.
- Retain decimal precision until presentation; omit fractional digits beyond the sixth without rounding.
- Invalid or empty provider data never alters the existing cache.
