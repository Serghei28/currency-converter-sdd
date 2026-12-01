# Tasks: BNM Currency Converter

**Input**: Design documents from `specs/001-bnm-currency-converter/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), and [contracts/](./contracts/)

**Tests**: Automated unit and provider-boundary tests are required by FR-013 and the project constitution.

**Organization**: Tasks are grouped by the prioritized user stories in `spec.md`. The P1 story is the MVP; P2 adds date fallback; P3 adds persistent offline use.

## Format

Every task follows `- [ ] T### [P?] [Story?] Description with file path`.

- **[P]** means the task can run in parallel with other marked tasks after its stated prerequisites.
- **[US1]**, **[US2]**, and **[US3]** map to the user stories in `spec.md`.
- Paths are repository-relative.

## Phase 1: Setup

**Purpose**: Create the Windows desktop solution, core library, and automated test project.

- [ ] T001 Create `CurrencyConverter.sln` with WPF app project `src/CurrencyConverter.App/CurrencyConverter.App.csproj`, core library `src/CurrencyConverter.Core/CurrencyConverter.Core.csproj`, and MSTest project `tests/CurrencyConverter.Tests/CurrencyConverter.Tests.csproj`.
- [ ] T002 Configure `src/CurrencyConverter.App/CurrencyConverter.App.csproj` for WPF on .NET 10 Windows, reference `src/CurrencyConverter.Core/CurrencyConverter.Core.csproj`, and configure `tests/CurrencyConverter.Tests/CurrencyConverter.Tests.csproj` to reference the core library and run through `dotnet test`.

---

## Phase 2: Foundational

**Purpose**: Create shared domain and rate-state types required by all user stories.

- [ ] T003 [P] Create `ExchangeRateSet`, `CurrencyRate`, `ConversionRequest`, and `ConversionResult` in `src/CurrencyConverter.Core/Domain/ExchangeRateSet.cs`, `src/CurrencyConverter.Core/Domain/CurrencyRate.cs`, `src/CurrencyConverter.Core/Domain/ConversionRequest.cs`, and `src/CurrencyConverter.Core/Domain/ConversionResult.cs`; use the canonical constraints in `specs/001-bnm-currency-converter/data-model.md` for `ExchangeRateSet.effectiveDate`, `ExchangeRateSet.retrievedAtUtc`, `ExchangeRateSet.rates`, `ExchangeRateSet.origin`, `CurrencyRate.code`, `CurrencyRate.numericCode`, `CurrencyRate.name`, `CurrencyRate.nominal`, `CurrencyRate.valueInMdl`, `ConversionRequest.amount`, `ConversionRequest.sourceCurrency`, `ConversionRequest.targetCurrency`, `ConversionResult.sourceAmount`, `ConversionResult.sourceCurrency`, `ConversionResult.targetAmount`, `ConversionResult.displayedTargetAmount`, `ConversionResult.targetCurrency`, `ConversionResult.effectiveDate`, and `ConversionResult.origin`.
- [ ] T004 [P] Create the shared rate availability state type in `src/CurrencyConverter.Core/Rates/RateAvailabilityState.cs` with the states defined in `specs/001-bnm-currency-converter/data-model.md`.

**Checkpoint**: Solution projects and shared domain types are ready; user-story work can begin.

---

## Phase 3: User Story 1 - Конвертация валют (Priority: P1) — MVP

**Goal**: Convert a valid amount using today's available official BNM rates in an accessible Russian Windows GUI; reject invalid input and disclose the result context.

**Independent Test**: With a valid current BNM rate set, convert between two different currencies and the same currency; verify amount, currencies, effective rate date, and online BNM source. Confirm blank, non-numeric, zero, negative, and grouped amounts cannot be converted.

### Tests for User Story 1

- [ ] T005 [P] [US1] Add parser tests for valid BNM XML, effective date, nominal greater than one, and malformed or incomplete entries in `tests/CurrencyConverter.Tests/Unit/BnmRateParserTests.cs`.
- [ ] T006 [P] [US1] Add conversion tests for both directions, cross-currency nominal handling, MDL base conversion, same-currency identity, and six-digit no-rounding display in `tests/CurrencyConverter.Tests/Unit/ConversionCalculatorTests.cs`.
- [ ] T007 [P] [US1] Add amount parsing and validation tests for comma and period decimals, blank/non-numeric values, zero, negative amounts, and rejected grouping separators in `tests/CurrencyConverter.Tests/Unit/AmountParserTests.cs`.
- [ ] T008 [P] [US1] Add view-model contract tests for Convert-button readiness, currency selection, and result date/source disclosure in `tests/CurrencyConverter.Tests/Unit/CurrencyConverterViewModelTests.cs`.
- [ ] T009 [P] [US1] Add BNM HTTP-client boundary tests for the requested date, valid XML, and transport failure using controlled responses in `tests/CurrencyConverter.Tests/Integration/BnmRateClientTests.cs`.

### Implementation for User Story 1

- [ ] T010 [P] [US1] Implement positive amount parsing and validation for the UI input contract in `src/CurrencyConverter.Core/Conversion/AmountParser.cs`.
- [ ] T011 [P] [US1] Implement nominal-aware decimal conversion through the MDL base, same-currency identity, and six-digit no-rounding presentation in `src/CurrencyConverter.Core/Conversion/ConversionCalculator.cs`.
- [ ] T012 [P] [US1] Implement complete BNM XML parsing and validation, including the response effective date and currency nominal, in `src/CurrencyConverter.Core/Rates/BnmRateParser.cs`.
- [ ] T013 [US1] Implement the current-date BNM HTTP client using the official date-query format and parsed response in `src/CurrencyConverter.Core/Rates/BnmRateClient.cs` after T012.
- [ ] T014 [US1] Implement the conversion view model in `src/CurrencyConverter.App/ViewModels/CurrencyConverterViewModel.cs` to populate currencies, validate selections, invoke conversion, and expose result context after T010, T011, and T013.
- [ ] T015 [US1] Implement the Russian-labelled, keyboard-operable main window and accessible result/error presentation in `src/CurrencyConverter.App/Views/MainWindow.xaml`, `src/CurrencyConverter.App/Views/MainWindow.xaml.cs`, and `src/CurrencyConverter.App/Resources/Strings.ru.xaml` after T014.
- [ ] T016 [US1] Wire the current-date rate client, calculator, view model, and main window at application startup in `src/CurrencyConverter.App/App.xaml.cs` after T015.

**Checkpoint**: A Windows user can convert valid amounts using current BNM data and can understand the date/source; invalid input is blocked.

---

## Phase 4: User Story 2 - Использование опубликованного курса (Priority: P2)

**Goal**: When no usable rate set is returned for the requested date, use the latest earlier valid BNM set and disclose its actual date.

**Independent Test**: Provide a controlled sequence with an empty set for the requested date followed by a valid earlier-dated set. Verify the earlier set is used and the date shown is the response's effective date; verify transport or malformed-response failures do not masquerade as an empty date.

### Tests for User Story 2

- [ ] T017 [P] [US2] Add deterministic lookup tests for empty-date fallback, stopping at the first valid earlier set, effective-date disclosure, and stopping on transport or malformed responses in `tests/CurrencyConverter.Tests/Integration/RateLookupServiceTests.cs`.

### Implementation for User Story 2

- [ ] T018 [US2] Implement prior-calendar-date lookup after a well-formed empty response and return the first validated BNM set in `src/CurrencyConverter.Core/Rates/RateLookupService.cs` after T013.
- [ ] T019 [US2] Update `src/CurrencyConverter.App/ViewModels/CurrencyConverterViewModel.cs` to use the lookup service and expose loading, unavailable, and earlier-effective-date states after T018.
- [ ] T020 [US2] Wire the date lookup service into startup in `src/CurrencyConverter.App/App.xaml.cs` after T019.

**Checkpoint**: A date with no usable rate set falls back to the latest earlier valid BNM response and never labels the requested date as the effective date unless it matches.

---

## Phase 5: User Story 3 - Работа без сети и сохранение курсов (Priority: P3)

**Goal**: Persist validated rates across restarts, offer them when online retrieval fails, and prevent empty or invalid data from replacing a good cache.

**Independent Test**: Save a valid set, construct a fresh cache instance to simulate restart, then simulate network failure and accept the cache. Verify a conversion shows its actual date and cached source. Submit empty and malformed provider responses and verify the persisted set remains unchanged; with no cache, verify a clear unavailable state.

### Tests for User Story 3

- [ ] T021 [P] [US3] Add cache tests for saving and reloading a rate set across cache instances and preserving the previous file when a replacement is invalid in `tests/CurrencyConverter.Tests/Unit/JsonRateCacheTests.cs`.
- [ ] T022 [P] [US3] Add availability-service tests for offline cache offer/acceptance, no-cache behavior, and empty or malformed online responses preserving the previous cache in `tests/CurrencyConverter.Tests/Unit/RateAvailabilityServiceTests.cs`.

### Implementation for User Story 3

- [ ] T023 [P] [US3] Implement per-user JSON persistence and atomic replacement of a fully validated rate set in `src/CurrencyConverter.Core/Persistence/JsonRateCache.cs`.
- [ ] T024 [US3] Implement the rate availability service in `src/CurrencyConverter.Core/Rates/RateAvailabilityService.cs` to offer cached data on transport failure, retain valid data on invalid responses, and report unavailable when no usable source exists after T023.
- [ ] T025 [US3] Update `src/CurrencyConverter.App/ViewModels/CurrencyConverterViewModel.cs` and `src/CurrencyConverter.App/Views/MainWindow.xaml` to request user consent before activating cached rates and label cached results with their actual date and source after T024.
- [ ] T026 [US3] Wire the cache and availability service into application startup in `src/CurrencyConverter.App/App.xaml.cs` after T025.

**Checkpoint**: The app restarts with a valid cache, offers it offline, labels it as cached, and never replaces it with empty or malformed provider data.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Verify the integrated application against the design and acceptance guide.

- [ ] T027 Run the complete automated suite with `dotnet test CurrencyConverter.sln` and resolve failures in the corresponding `tests/CurrencyConverter.Tests/` files.
- [ ] T028 Run the online, fallback-date, offline-cache, and no-cache scenarios in `specs/001-bnm-currency-converter/quickstart.md`; update that guide if observed behavior differs.
- [ ] T029 Verify keyboard-only operation, accessible names/status messages, Russian UI text, and result date/source on the Windows desktop app in `src/CurrencyConverter.App/`.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; creates the solution and project references.
- **Foundational (Phase 2)**: Depends on Setup; blocks all user-story implementation.
- **User Story 1 (Phase 3)**: Depends on Foundation; establishes the working current-date BNM conversion MVP.
- **User Story 2 (Phase 4)**: Depends on User Story 1's parser, client, view model, and app wiring; adds prior-date lookup.
- **User Story 3 (Phase 5)**: Depends on Foundation and User Story 1's app/client integration; does not depend on User Story 2's date-fallback service.
- **Polish (Phase 6)**: Depends on the desired user stories being integrated.

### User Story Dependencies

- **US1 (P1)**: Starts after Foundation; no dependency on another user story.
- **US2 (P2)**: Requires the current-date provider and UI from US1, then adds fallback for an empty date response.
- **US3 (P3)**: Requires the shared rate models and US1 application/provider flow so cached rates can be offered and converted; it can be developed independently of US2's prior-date lookup.

### Within Each User Story

- Write the story's automated tests before implementing its parser, service, or UI behavior.
- Keep independent test files separate so they can be authored and run in parallel.
- In US1, the amount parser, calculator, and XML parser are independent; the HTTP client follows the XML parser, and the UI follows the client and conversion services.
- In US2, the date-lookup service follows the existing BNM client; UI and startup updates follow the service.
- In US3, cache tests and availability tests are independent; the availability service follows the cache, and UI/startup integration follows the service.

### Parallel Opportunities

- **Foundation**: T003 and T004 touch separate files and can proceed in parallel after T002.
- **US1 tests**: T005-T009 are separate test files and can proceed in parallel after Foundation.
- **US1 core implementation**: T010-T012 are separate files and can proceed in parallel; T013 follows T012.
- **US2**: T017 can be prepared independently; implementation begins after US1's client exists.
- **US3**: T021 and T022 are separate test files; T023's cache implementation is independent of US2 fallback and can overlap with it after US1.

## Parallel Examples

### User Story 1

```text
After T003-T004, author in parallel:
Task: T005 BNM parser tests in tests/CurrencyConverter.Tests/Unit/BnmRateParserTests.cs
Task: T006 conversion tests in tests/CurrencyConverter.Tests/Unit/ConversionCalculatorTests.cs
Task: T007 amount tests in tests/CurrencyConverter.Tests/Unit/AmountParserTests.cs
Task: T008 view-model tests in tests/CurrencyConverter.Tests/Unit/CurrencyConverterViewModelTests.cs
Task: T009 provider tests in tests/CurrencyConverter.Tests/Integration/BnmRateClientTests.cs

Then implement T010, T011, and T012 in parallel; T013 follows T012.
```

### User Story 2

```text
Prepare T017 in tests/CurrencyConverter.Tests/Integration/RateLookupServiceTests.cs.
After US1 provider work, implement T018 in src/CurrencyConverter.Core/Rates/RateLookupService.cs;
then complete T019-T020 for UI and application wiring.
```

### User Story 3

```text
Author T021 and T022 in parallel:
Task: tests/CurrencyConverter.Tests/Unit/JsonRateCacheTests.cs
Task: tests/CurrencyConverter.Tests/Unit/RateAvailabilityServiceTests.cs

T023 can overlap with US2 after US1; T024-T026 follow in dependency order.
```

## Implementation Strategy

### MVP First (User Story 1)

1. Complete Setup and Foundation.
2. Implement and independently test current-date BNM parsing, conversion, input validation, and the accessible Russian UI.
3. Stop at the US1 checkpoint and verify a valid online conversion plus same-currency and invalid-input cases.

### Incremental Delivery

1. Add US2's earlier-date fallback and verify the effective date is shown.
2. Add US3's persistent cache, explicit offline consent, and cache-integrity tests.
3. Run all automated and quickstart scenarios; complete the keyboard/accessibility verification.
