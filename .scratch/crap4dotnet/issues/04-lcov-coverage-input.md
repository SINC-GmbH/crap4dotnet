# 04 — LCOV coverage input

**What to build:** support LCOV as an alternate coverage input alongside
the Cobertura path established in the walking skeleton, per ADR-0002.

**Blocked by:** 02

**Status:** done

- [x] `Crap4Dotnet.Coverage` can parse an LCOV file into the same per-line
      coverage shape used by the Cobertura parser
- [x] The range-aggregation function (coverage-for-range) works identically
      regardless of which parser produced the per-line map
- [x] `--lcov <path>` on the CLI selects the LCOV path instead of Cobertura
- [x] Running `crap4dotnet --project <fixture-project> --use-existing-coverage --lcov <fixture-lcov-file>` produces the same report shape as the Cobertura path for equivalent coverage data
- [x] Unit tests cover the LCOV parser against a small fixture LCOV file,
      including a partially covered and a fully uncovered file section

## Comments

`LcovParser` (in `Crap4Dotnet.Coverage`) parses into the same internal
`CoverageData` shape as `CoberturaParser`, so `GetRangeCoverage` is unchanged.
Added `tests/fixtures/FixtureSolution/coverage.lcov` mirroring the ticket-01
Cobertura fixture's hit counts, plus an integration test asserting the
Cobertura and LCOV runs against that fixture produce byte-identical stdout
and `.metrics/crap.json`. `RunOptions.LcovPath` takes precedence over
`CoveragePath` in `Runner`; ticket 07 should decide whether passing both
should be a hard CLI error instead of silent precedence.
