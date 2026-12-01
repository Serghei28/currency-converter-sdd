# Implementation Plan: BNM Currency Converter

**Branch**: `001-bnm-currency-converter` | **Date**: 2026-12-01 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-bnm-currency-converter/spec.md`

## Summary

Build a Windows-only Russian-language WPF desktop app on .NET 10 LTS. Keep conversion, rate parsing, provider access, and cache behavior in a testable core library; keep the WPF project focused on accessible presentation. Read official BNM XML, preserve the effective rate date and source, calculate with decimal arithmetic, and persist the last validated rate set as per-user JSON. Invalid or empty provider data must not replace the cache; network failures offer the cache rather than blocking the application.

## Technical Context

**Language/Version**: C# / .NET 10 LTS (`net10.0-windows`)

**Primary Dependencies**: WPF; built-in `HttpClient`, `System.Xml`, `decimal`, and `System.Text.Json`; MSTest for automated tests

**Storage**: One validated JSON rate-set file in the current user's Local Application Data directory; replace atomically after validation

**Testing**: MSTest via `dotnet test`; unit tests for parsing, validation, conversion, and cache behavior, plus provider-boundary tests using controlled HTTP responses

**Target Platform**: Windows desktop (Windows 10/11 versions supported by the selected .NET 10 runtime)

**Project Type**: Windows desktop application with a reusable core library and a test project

**Performance Goals**: No network latency SLA is specified. Keep the UI responsive during rate retrieval; validation and local conversion operate on the loaded rate set without waiting on the network.

**Constraints**: Russian-only UI; keyboard and assistive-technology access; accept comma or period as the sole decimal separator and reject grouping separators; use BNM only; retain decimal precision through calculation and display at most six fractional digits without rounding; work offline with explicit cached-rate consent and date disclosure.

**Scale/Scope**: Single-user desktop application; one active BNM rate set and one persisted last-valid set; one primary conversion window and flow. No accounts, payments, or server-side service.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Gate | Plan |
|---|---|---|
| Accurate Conversion and Rounding | PASS | Use `decimal`; retain calculation precision to the display boundary. Apply the user-selected, consistent presentation rule to every currency: display no more than six fractional digits without rounding. Test boundary and truncation cases. |
| Traceable, Fresh Rates | PASS | Preserve BNM's effective rate date and retrieval time; every result identifies online versus cached source and never labels cached data as current online data. |
| Validated Inputs and Transparent Failures | PASS | Enable conversion only for a valid positive amount and supported currency pair; provider, parse, and cache errors produce clear UI states without plausible-looking fallback values. |
| Verification at Boundaries | PASS | Unit-test parser, arithmetic, input and cache boundaries; test the BNM client at its HTTP boundary with deterministic responses. |
| Secure and Accessible by Default | PASS | No credentials are needed or stored. Provide keyboard navigation, meaningful accessible names, and exposed error messages. |
| Graphical User Interface | PASS | WPF desktop UI; no console-only workflow. |
| Persistent Offline Rate Availability | PASS | Persist validated rates under per-user local data, replace only after full validation, offer the saved set offline, and disclose its actual date. |

## Project Structure

### Documentation (this feature)

```text
specs/001-bnm-currency-converter/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── bnm-rate-source.md
│   └── desktop-ui.md
├── checklists/
│   └── requirements.md
└── tasks.md                 # Created by /speckit-tasks, not by this command
```

### Source Code (repository root)

```text
src/
├── CurrencyConverter.Core/
│   ├── Domain/
│   ├── Rates/
│   ├── Conversion/
│   └── Persistence/
└── CurrencyConverter.App/
    ├── Views/
    ├── ViewModels/
    └── Resources/
tests/
└── CurrencyConverter.Tests/
    ├── Unit/
    └── Integration/
```

**Structure Decision**: The repository has no existing application source or technology manifest, so use one WPF executable, one UI-independent core library, and one test project. This keeps domain and provider behavior independently testable without introducing a server, database, or third-party runtime framework.

## Phase 0: Research

Research decisions, alternatives, and source evidence are recorded in [research.md](./research.md). Research resolved the UI framework, supported runtime, BNM XML contract, local persistence format, and test runner; no technical clarification remains.

## Phase 1: Design

- [Data model](./data-model.md) defines rate sets, individual rates, conversions, cache state, and their invariants.
- [BNM source contract](./contracts/bnm-rate-source.md) defines request dates, XML fields, validation, fallback, and cache replacement behavior.
- [Desktop UI contract](./contracts/desktop-ui.md) defines controls, validation, accessible states, cache consent, and result disclosure.
- [Quickstart](./quickstart.md) defines build, automated-test, launch, and manual acceptance checks.

## Constitution Check (Post-Design)

**Gate: PASS.** The design retains all pre-design controls: decimal-only conversion arithmetic, the explicitly selected no-rounding/six-digit display rule, dated and source-labelled rates, full input validation, provider-boundary tests, accessible Windows GUI, and persistent offline fallback that cannot be overwritten by invalid data. No constitution exception or unjustified complexity is introduced.
