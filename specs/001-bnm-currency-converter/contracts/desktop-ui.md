# Desktop UI Contract

## Main Window

The Russian-language Windows application presents:

- A labelled amount field.
- Source and target currency selectors populated from the active valid rate set, including MDL.
- A Convert button.
- A result area showing source amount, both currencies, converted amount, effective rate date, and source (online BNM or local cache).
- A status/error area for loading, unavailable rates, invalid input, and cache choices.

## Input and Actions

- Accept a positive numeric amount with one comma or period as the decimal separator; reject grouping separators, empty text, zero, negative values, and non-numeric text.
- Keep Convert disabled until the amount and both currency selections are valid and a usable rate set is active.
- Equal source and target currencies return the input amount unchanged.
- Display no more than six fractional digits without rounding.

## States

| State | User-visible behavior |
|---|---|
| Loading online rates | Keep the window responsive and indicate that rates are being loaded |
| Online rates available | Populate currencies and identify BNM as the source |
| Network unavailable with valid cache | Offer the cache and show its effective date before use |
| Cache accepted | Enable conversion from the cached set and label results as cached |
| No usable rates | Keep conversion unavailable and explain that no rate set is available |
| Invalid amount or currency | Keep conversion unavailable and provide a clear, actionable message |
| Conversion complete | Show result, currencies, effective date, and source |

## Accessibility

- All primary controls are reachable and operable by keyboard.
- Controls expose meaningful accessible names; status and error text is available to assistive technology.
- Focus order follows the conversion flow: amount, source currency, target currency, Convert, result/status.
