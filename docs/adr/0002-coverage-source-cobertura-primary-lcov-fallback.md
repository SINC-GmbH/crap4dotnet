# ADR-0002: Cobertura XML primary, LCOV as alternate coverage input

## Status

Accepted

## Context

crap4clj reads coverage in a fallback chain: per-source-file Cloverage HTML,
then LCOV, then namespace-level HTML. In the .NET ecosystem, Coverlet is the
standard coverage collector for `dotnet test`, and it can emit either
Cobertura XML (the default/most common format) or LCOV.

Options considered:

- Cobertura XML only.
- LCOV only.
- Both, with Cobertura as the primary/default format and LCOV as an
  alternate input via a flag.

## Decision

Support both. Cobertura XML is the default format crap4dotnet looks for
after running `dotnet test --collect:"XPlat Code Coverage"`. LCOV is
accepted as an alternate input via `--lcov <path>` for projects that
generate it directly (see ADR-0012 for the full CLI surface).

## Consequences

- Matches crap4clj's own precedent of supporting more than one coverage
  format with a defined priority order.
- Cobertura is what `dotnet test --collect:"XPlat Code Coverage"` produces
  out of the box, so the default path requires no extra Coverlet
  configuration from consumers.
- The coverage parsing module (`Crap4Dotnet.Coverage`) must implement two
  parsers (Cobertura XML and LCOV) rather than one, increasing surface area
  slightly in exchange for flexibility.
