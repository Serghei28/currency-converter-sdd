# BNM Rate Source Contract

## Request

- Provider: National Bank of Moldova (BNM), official exchange rates.
- Method: HTTP GET.
- URL template: `https://www.bnm.md/en/official_exchange_rates?get_xml=1&date=DD.MM.YYYY`
- The `date` value is the requested calendar date in day-month-year form.
- No credentials or alternative rate provider are used.

## Response Shape

The successful document is XML with a `ValCurs` root and `Valute` children:

| XML value | Meaning |
|---|---|
| `ValCurs/@Date` | Effective date associated with the returned set |
| `Valute/NumCode` | Numeric currency code |
| `Valute/CharCode` | Alphabetic currency code |
| `Valute/Nominal` | Number of currency units represented |
| `Valute/Name` | Display name |
| `Valute/Value` | MDL value of the stated nominal |

MDL is the implicit base currency. The application adds MDL at a rate of 1 MDL per 1 MDL.

## Validation and Fallback

1. Parse the complete document and validate the root date and every rate entry before treating it as successful.
2. Use the `ValCurs/@Date` value as the effective date shown to the user.
3. If a valid response contains no usable rate entries, request the preceding calendar date and continue until the latest valid set is found.
4. If transport fails or the response is malformed, stop online lookup, offer a valid local cache, and preserve the existing cache.
5. Persist a new set only after every entry passes validation and the full cache write succeeds.
6. Report the source as online BNM or local cache on every result.

## Test Boundary

Tests replace the HTTP transport with controlled responses covering a valid set, multiple nominal values, an empty set, malformed XML, invalid fields, and transport failure. Unit tests do not depend on live BNM availability or changing rates.
