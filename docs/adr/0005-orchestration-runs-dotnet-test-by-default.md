# ADR-0005: crap4dotnet runs `dotnet test` itself by default

## Status

Accepted

## Context

crap4clj's default workflow deletes stale coverage output and runs
Cloverage (`clj -M:cov --lcov`, falling back to `clj -M:cov`) before
analyzing — a single command produces a fresh report. An alternative is a
"consume-only" tool that never invokes the test runner itself and always
requires a pre-generated coverage file path.

Options considered:

- Run `dotnet test --collect:"XPlat Code Coverage"` itself by default
  (deleting stale coverage first), matching crap4clj's default flow.
- Consume-only: never run tests; always require an existing coverage file.

## Decision

Run `dotnet test --collect:"XPlat Code Coverage"` by default, after deleting
stale coverage output. A `--use-existing-coverage` flag (and
`--coverage-command` for a custom runner) opts out of this, matching
crap4clj's own escape hatches.

## Consequences

- Preserves the one-command workflow (`crap4dotnet` alone produces a fresh
  report) that is central to crap4clj's usability.
- Requires crap4dotnet to shell out to `dotnet test` and handle its failure
  modes (non-zero exit aborts before writing metrics), mirroring
  `ensure-coverage-success!` in crap4clj's core.
- `--use-existing-coverage` and `--coverage-command` must both be supported
  in the CLI (ADR-0012) for projects with non-standard coverage pipelines.
