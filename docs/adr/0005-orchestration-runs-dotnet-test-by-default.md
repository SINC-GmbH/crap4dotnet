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

## Amendment: the default command names the solution and runs without a shell

`dotnet test` without a solution fails in a folder that holds both a `.sln`
and a `.slnx`, which `dotnet sln migrate` leaves behind. The default
command therefore names the solution crap4dotnet analyzes:
`dotnet test <solution> --collect:"XPlat Code Coverage"`. With only
`--project`, there is no solution to name, and `dotnet test` runs without
one in the current directory.

The default command starts `dotnet` directly, with each argument passed
separately, so no shell parses solution names with spaces or characters
such as `&` or `$`. A custom `--coverage-command` is handed to the shell
(`cmd /s /c` on Windows, `/bin/sh -c` elsewhere) exactly as typed; quoting
it for that shell is the caller's job. On Windows the command line is no
longer escaped through `ProcessStartInfo.ArgumentList`, which turned its
quotes into `\"` and broke commands such as
`dotnet test --collect:"XPlat Code Coverage"`.
