<!--
Sync Impact Report
Version change: uninitialized → 1.0.0
Modified principles: None; this constitution is initialized from the active scaffold.
Added principles: Accurate Conversion and Rounding; Traceable, Fresh Rates;
  Validated Inputs and Transparent Failures; Verification at Boundaries;
  Secure and Accessible by Default.
Added sections: Product and Data Constraints; Delivery and Quality Gates.
Removed sections: None.
Follow-up TODO: Confirm the original ratification date from project records.
-->

# Currency Converter Constitution

## Core Principles

### I. Accurate Conversion and Rounding
Conversion calculations MUST use arithmetic that avoids binary floating-point
rounding errors. The application MUST define and consistently apply rounding
rules for each supported currency, and MUST retain sufficient precision until
the final display or output boundary. This protects users from materially
misleading results.

### II. Traceable, Fresh Rates
Every displayed conversion MUST be based on an identifiable exchange rate and
its associated currencies and retrieval time. The application MUST disclose
when a rate is stale or unavailable and MUST NOT present an unknown or failed
rate lookup as a successful current quote. This makes the basis of a result
clear to users.

### III. Validated Inputs and Transparent Failures
The application MUST validate amounts and currency selections before
conversion. Invalid input, unsupported currencies, and rate-provider failures
MUST produce a clear, actionable error; they MUST NOT be silently coerced or
replaced with plausible-looking defaults. This prevents invalid data from
becoming an apparently valid result.

### IV. Verification at Boundaries
Changes affecting conversion behavior MUST include automated checks for
calculation precision, rounding, input boundaries, and rate lookup outcomes as
applicable. External rate-provider behavior MUST be tested at its integration
boundary. This concentrates verification on the places where incorrect
results are most likely.

### V. Secure and Accessible by Default
Secrets and provider credentials MUST NOT be committed to source or exposed to
clients unless the provider explicitly designates them as public. User-facing
conversion flows MUST be operable by keyboard and expose meaningful labels and
errors to assistive technology. This protects integrations and keeps the core
task usable by a broad range of users.

## Product and Data Constraints

Currency identifiers MUST use ISO 4217 codes where applicable. Conversion
results MUST make the source amount, source and target currencies, and
applicable rate context clear. The application MUST distinguish an indicative
conversion from a guaranteed transaction or settlement amount.

## Delivery and Quality Gates

Changes MUST preserve existing behavior unless an intentional change is
documented. Automated tests relevant to the change MUST pass before release.
User-visible changes to rate freshness, rounding, supported currencies, or
failure behavior MUST be documented alongside the implementation.

## Governance

This constitution governs feature specifications, implementation decisions,
and release reviews. Amendments MUST be proposed with a rationale, reviewed
and approved by the project maintainers, and reflected in the version and
amendment date below. Compliance MUST be checked during implementation and
review; any exception MUST be explicit, justified, and approved by maintainers.

Versioning follows semantic versioning: MAJOR for backward-incompatible
governance changes, MINOR for new principles or materially expanded
requirements, and PATCH for clarifications and non-semantic refinements.

**Version**: 1.0.0 | **Ratified**: TODO(RATIFICATION_DATE): confirm original adoption date from project records | **Last Amended**: 2026-12-01
