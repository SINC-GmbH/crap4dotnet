# 02 — Walking skeleton: end-to-end report for one project

**What to build:** the thinnest complete vertical path through all four
modules (`Complexity` → `Coverage` → `Crap` → `Core`) plus a minimal CLI,
packaged as a runnable dotnet tool. Scope is deliberately narrow — a single
project, a single decision-point kind (`if`), Cobertura input only, no
solution discovery, no orchestration of `dotnet test` yet — so the full
pipeline shape exists and later tickets deepen one dimension at a time.

**Blocked by:** 01

**Status:** done

- [x] Running `crap4dotnet --project <fixture-project> --use-existing-coverage --coverage-path <fixture-cobertura.xml>` against the ticket-01 fixture produces a non-empty report
- [x] `Crap4Dotnet.Complexity` parses C# source via Roslyn and returns
      scoreable members (name, containing type, namespace, start/end line,
      complexity) for at least plain methods; complexity counts `if` as a
      decision point
- [x] `Crap4Dotnet.Coverage` parses Cobertura XML into a per-line coverage
      map and aggregates coverage over a given line range into a percentage
- [x] `Crap4Dotnet.Crap` computes the CRAP score (`CC² × (1-cov)³ + CC`),
      sorts entries worst-first, and formats both a stdout table and a JSON
      report
- [x] `Crap4Dotnet.Core.Run(options)` wires the above together: reads the
      fixture project's `.cs` files, joins complexity with coverage, prints
      the sorted table, and writes `.metrics/crap.json` matching the spec's
      documented shape
- [x] A method with no matching coverage data is reported as N/A (not
      silently 0%), with a warning printed to stderr
- [x] The tool is packaged as a `net10.0` dotnet tool (`crap4dotnet`) that
      can be built and invoked via `dotnet tool run crap4dotnet` (or
      equivalent local invocation) end to end
- [x] Unit tests exist for the `Complexity`, `Coverage`, and `Crap` pure-
      function seams, and one integration test exercises `Core.Run` against
      the ticket-01 fixture

## Comments

Implemented as `src/Crap4Dotnet.{Complexity,Coverage,Crap,Core,Cli}`, tests
under `tests/`. Verified end to end: `dotnet pack` + `dotnet tool install
--tool-path` + manual invocation against the ticket-01 fixture produced the
documented table (worst-first, N/A for the uncovered `Overload` overload,
warning on stderr) and a matching `.metrics/crap.json`.

Coverage-to-source matching convention established here (not yet in an ADR):
Cobertura `filename` is matched against the source file's path relative to
the *parent* of the project directory (i.e. the solution root), normalized
to `/`. This matched the ticket-01 fixture's `FixtureApp/Widget.cs`
filenames. Ticket 05 (solution-wide discovery) should confirm this
convention still holds once multiple projects are involved.

`ReportFormatter` originally used current-culture number formatting for the
table (produced `2,06` under a German locale); fixed to
`CultureInfo.InvariantCulture` before committing.
