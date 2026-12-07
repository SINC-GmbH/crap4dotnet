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

## Amendment: Microsoft.Testing.Platform

With the .NET 10 SDK, `dotnet test` runs Microsoft.Testing.Platform instead
of VSTest when the nearest `global.json` sets
`"test": { "runner": "Microsoft.Testing.Platform" }`. In that mode
`--collect` does not exist. crap4dotnet reads `global.json` walking up from
the solution folder, as the SDK does, and then runs
`dotnet test --solution <solution> --coverage --coverage-output-format cobertura --results-directory TestResults/crap4dotnet`.
That mode writes one `<guid>.cobertura.xml` per test project, so discovery
matches `*.cobertura.xml` under any `TestResults` folder and merges all of
them, as it already did for one `coverage.cobertura.xml` per project.
Coverage settings files are not passed; a repo that needs them uses
`--coverage-command`.

## Amendment: test output goes to stderr

The coverage command's stdout is copied to crap4dotnet's stderr, and its
stderr is inherited, so crap4dotnet's stdout holds only the report. This
follows the POSIX convention that stdout carries a program's result and
stderr its diagnostics; `crap4dotnet > report.txt` captures only the table.
Because the child's stdout is a pipe, test runners that detect a terminal
print plain output without colors or live progress.

The copy is byte for byte, without decoding. The child's encoding is not
known (on Windows `cmd.exe` and the tools it starts often use the console
code page), so decoding and re-encoding could break non-ASCII characters.
Copying lines would also turn each `\r` of a progress bar into a line break.

## Amendment: coverage settings files

A Microsoft.CodeCoverage settings file given with `--coverage-settings`
(ADR-0020) is passed to the default Microsoft.Testing.Platform run as
`--coverage-settings <path>`. Without the option, no settings file is passed.
Coverlet under VSTest does not read the file, so the VSTest command stays
unchanged and a `note:` line on stderr says so. A custom `--coverage-command`
is never changed.
