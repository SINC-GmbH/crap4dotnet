# crap4dotnet

A .NET port of Robert C. Martin's CRAP (Change Risk Anti-Pattern) tools
(crap4clj, crap4java, crap4go). Combines cyclomatic complexity with test
coverage to flag methods that are both complex and under-tested:

```
CRAP = CC² × (1 - coverage)³ + CC
```

## Install

```bash
dotnet tool install --global crap4dotnet
```

## Usage

```
crap4dotnet [module-filter ...]

  -h, --help                    Show this help text.
  -p, --project <path>          Path to a .csproj. May be repeated.
  -s, --solution <path>         Path to a .sln. Default: discover one in cwd.
      --use-existing-coverage   Skip running `dotnet test`; use existing coverage file.
      --coverage-path <path>    Cobertura XML to read. Default: newest **/TestResults/**/coverage.cobertura.xml.
      --lcov <path>             Read LCOV instead of Cobertura.
      --coverage-command <cmd>  Custom command to run instead of `dotnet test --collect:"XPlat Code Coverage"`.

  module-filter   optional project/namespace-name fragment(s) to restrict analysis
```

By default, running `crap4dotnet` with no arguments discovers the `.sln` in
the current directory, runs `dotnet test --collect:"XPlat Code Coverage"`,
analyzes every non-test project, prints a sorted (worst-first) table, and
writes a `.metrics/crap.json` snapshot.

### Examples

Full solution, running tests fresh:

```bash
crap4dotnet
```

Reuse an existing Cobertura report instead of re-running tests:

```bash
crap4dotnet --use-existing-coverage --coverage-path TestResults/coverage.cobertura.xml
```

Reuse an LCOV report:

```bash
crap4dotnet --use-existing-coverage --lcov coverage.lcov
```

Point at specific projects instead of a solution:

```bash
crap4dotnet -p src/MyApp/MyApp.csproj -p src/MyLib/MyLib.csproj
```

Narrow analysis to a module/namespace fragment:

```bash
crap4dotnet Billing
```

Use a custom coverage-collection command:

```bash
crap4dotnet --coverage-command "dotnet test --collect:'XPlat Code Coverage' --filter Category=Unit"
```

Fail the build when a member is too hard to read (cognitive complexity
above 15, or above a limit you give):

```bash
crap4dotnet --cognitive-threshold
crap4dotnet --cognitive-threshold 10
```

## Cognitive complexity gate

`--cognitive-threshold [n]` turns crap4dotnet into a quality gate
(ADR-0014). This is an intended departure from the reference tools, which
only report.

- Without the flag, nothing changes: the exit code is 0 when a report is
  produced.
- With the flag, every reported member (methods, constructors, local
  functions, branching property accessors) is checked after module filters
  are applied. A member fails when its cognitive complexity is **greater
  than** `n`; a score equal to `n` passes, as in SonarQube's rule S3776.
- `n` defaults to 15. If the argument after the flag is not an integer and
  does not start with `-`, crap4dotnet stops with a usage error; it never
  takes it as a module filter. `n` must not be negative.
- On failure the table is still printed and `.metrics/crap.json` is still
  written. Then each failing member is listed on stderr with its score and
  location.

Exit codes:

| Code | Meaning |
|------|---------|
| 0    | Report produced; gate passed or not enabled. |
| 1    | Error (bad arguments, missing coverage, failed coverage command). |
| 2    | Report produced, but at least one member is above the cognitive threshold. |

## Development

```bash
dotnet test                 # run unit + end-to-end tests
dotnet pack                 # package the tool
dotnet tool run crap4dotnet # run against the current solution
```

See `CLAUDE.md` and `docs/design-decisions.md` for architecture and the
design decisions behind complexity counting, identity/overload handling,
and coverage parsing.

## Claude Code skill

`.claude/skills/crap4dotnet/SKILL.md` — a project-scoped skill (mirroring
`crap4clj`'s own `SKILL.md`) so Claude Code can run and interpret
crap4dotnet reports without re-deriving the CLI surface or CRAP-score
bands from scratch each session.

## Reference tools

Every design decision in `docs/adr/` was cross-checked against Robert C.
Martin's reference implementations, not from memory. Consult these
directly whenever an ADR's reasoning is unclear or a new C# construct needs
a precedent:

- <https://github.com/unclebob/crap4clj>
- <https://github.com/unclebob/crap4java>
- <https://github.com/unclebob/crap4go>
