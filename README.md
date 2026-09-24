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
      --cognitive-threshold [n] Fail (exit 2) if any member's cognitive complexity exceeds n. Default n: 15.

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

## Cognitive complexity

Next to cyclomatic complexity (`CC`), every row shows a cognitive complexity
score (`Cog`; `cognitiveComplexity` in `.metrics/crap.json`). Cyclomatic
complexity counts paths, which tells you how many tests a member needs.
Cognitive complexity measures how hard the member is to read. The table stays
sorted by CRAP.

```
CRAP Report
===========
Function                       Namespace                             CC  Cog    Cov%     CRAP
---------------------------------------------------------------------------------------------
SingleIfMethod                 FixtureApp                             2    1   75.0%      2.1
TrivialMethod                  FixtureApp                             1    0  100.0%      1.0
```

The scoring follows SonarSource's rule S3776 as sonar-dotnet implements it,
so the numbers match SonarQube apart from a short list of deviations
(ADR-0015). In short:

- `if`, ternary `?:`, `switch`, switch expression, loops and `catch` add 1
  plus the current nesting level, and raise the nesting level inside them.
- `goto` adds 1 plus the nesting level, but does not raise it.
- `else` and `else if` add a flat 1. An `else if` chain is scored as a flat
  chain; an `if` inside an `else { }` block is scored as nested.
- A run of the same boolean operator (`a && b && c`) adds 1; each change
  between `&&` and `||` adds 1 more. `and` / `or` patterns follow the same
  rule.
- A member that calls itself adds 1 once.
- Lambdas and anonymous methods raise the nesting level for their body; their
  code counts toward the enclosing member.
- A local function has its own row. Its score starts at the nesting level
  where it is declared, plus 1. The enclosing member does not include its
  code.

C# 8+ conventions: a switch expression costs the same as a switch statement,
no matter how many arms it has. `when` guards, `is` patterns and `not`
patterns add nothing by themselves. `??`, `??=`, `?.` and `?[]` add nothing.

How to read `CC`, `Cog`, `Cov%` and `CRAP` together, and which targets to
use (for example in an agent loop), is described in
[`docs/interpreting-scores.md`](docs/interpreting-scores.md).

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
  written. Then each failing member is listed on stderr, on a line that
  starts with `gate:`, with its score and location.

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
