---
name: crap4dotnet
description: "Calculates cyclomatic complexity and CRAP scores for C# methods, constructors, local functions, and branching properties by combining Roslyn-based complexity analysis with Cobertura/LCOV test coverage data, generating sorted reports that identify high-risk under-tested code. Use when the user asks for a CRAP report, cyclomatic complexity analysis, or code quality metrics on a .NET/C# project."
---

# crap4dotnet — CRAP Metric for .NET

Computes the **CRAP** (Change Risk Anti-Pattern) score for every method, constructor, local function, and branching property accessor in a C# solution. CRAP combines cyclomatic complexity with test coverage to identify code that is both complex and under-tested.

## Setup

Install as a global `dotnet` tool:

```bash
dotnet tool install --global crap4dotnet
```

Or as a local tool (pinned per-repo via a tool manifest):

```bash
dotnet new tool-manifest   # if the repo doesn't have one yet
dotnet tool install crap4dotnet
```

No project-file changes are required beyond the test SDK packages your projects already reference — crap4dotnet auto-excludes any project whose `.csproj` references `Microsoft.NET.Test.Sdk`, `xunit`, `NUnit`, or `MSTest.TestFramework`.

## Usage

```bash
# Analyze the whole solution: discovers a .sln in cwd, runs
# `dotnet test --collect:"XPlat Code Coverage"`, prints a report
crap4dotnet

# Point at a solution explicitly
crap4dotnet -s MySolution.sln

# Point at specific projects instead of a solution
crap4dotnet -p src/MyApp/MyApp.csproj -p src/MyLib/MyLib.csproj

# Filter to specific projects/namespaces
crap4dotnet Billing Orders

# Reuse an existing Cobertura report instead of re-running tests
crap4dotnet --use-existing-coverage --coverage-path TestResults/coverage.cobertura.xml

# Reuse an existing LCOV report instead of re-running tests
crap4dotnet --use-existing-coverage --lcov coverage.lcov

# Use a non-standard coverage-collection command
crap4dotnet --coverage-command "dotnet test --collect:'XPlat Code Coverage' --filter Category=Unit"

# Full option list
crap4dotnet --help
```

By default (no `--use-existing-coverage`), crap4dotnet deletes stale `TestResults` output, runs `dotnet test --collect:"XPlat Code Coverage"` (or your `--coverage-command`), and aborts with a non-zero exit — writing no report — if that command fails.

### Output

A table sorted by CRAP score (worst first), plus a `.metrics/crap.json` snapshot written on every run for other tooling to consume:

```
CRAP Report
===========
Function                       Namespace                             CC    Cov%     CRAP
----------------------------------------------------------------------------------------
ComplexMethod                  MyApp.Billing                         12    45.0%    130.2
SimpleMethod                   MyApp.Billing                          1   100.0%      1.0
```

`Cov%`/`CRAP` show `N/A` (not `0%`) when no coverage data could be matched to a method's line range — never mistake "unknown" for "untested".

## Interpreting Scores

| CRAP Score | Meaning |
|-----------|---------|
| 1-5       | Clean — low complexity, well tested |
| 5-30      | Moderate — consider refactoring or adding tests |
| 30+       | Crappy — high complexity with poor coverage |

## How It Works

1. Deletes stale `TestResults` output and runs `dotnet test --collect:"XPlat Code Coverage"` (or a custom `--coverage-command`)
2. Discovers a `.sln` (or uses `--project`/`--solution`), enumerates projects, excludes test projects by `<PackageReference>`
3. Parses every remaining `.cs` file with Roslyn; scores methods, constructors, local functions, and branching property accessors (trivial auto-properties are skipped)
4. Counts decision points: `if`/`else if`, `while`, `do-while`, `for`, `foreach`, each `switch` case label, each `switch` expression arm, `catch` clauses, `&&`/`||`, ternary `?:` (`??` is explicitly excluded; lambda bodies count toward their enclosing method, local functions get their own entry)
5. Reads Cobertura XML (default) or LCOV (`--lcov`) per-line coverage; if a solution's test suite spans multiple test projects, **all** discovered `coverage.cobertura.xml` reports are merged (max hit count per line) rather than only the newest one being used
6. Applies the CRAP formula: `CC² × (1 - cov)³ + CC`
7. Sorts by CRAP score descending (N/A last) and prints the table + writes `.metrics/crap.json`

Overloaded methods appear as separate rows sharing the same display name — identity is `Namespace + TypeName + MethodName`, with no parameter-signature disambiguation (matches crap4clj/crap4java/crap4go precedent).

## Troubleshooting

- **`dotnet test` fails / coverage command exits non-zero**: crap4dotnet prints the failing command and exit code, then stops before touching `.metrics/crap.json`. Run the command yourself to see the real test failure.
- **All coverage shows 0%**: if your solution has multiple test projects, check whether one of them drives the code under test out-of-process (e.g. spawning a subprocess) — Coverlet only instruments the current process, so that project's own report will show zero hits for everything the subprocess did. crap4dotnet merges all discovered reports, so this should self-correct; if it doesn't, verify `dotnet test --collect:"XPlat Code Coverage"` on its own produces a non-empty Cobertura file for the project in question.
- **Functions show N/A coverage**: no coverage report recorded any line in that method's range at all — most commonly a file that no test ever loads/executes, or (rarely) a source-file path shape crap4dotnet's suffix-based path matching didn't recognize. Coverage-to-source matching is intentionally lenient (it matches by path suffix, so both solution-relative and absolute Cobertura filenames resolve), but genuinely divergent layouts can still fail to match.
- **A method I didn't expect appears/disappears**: property accessors are only scored when they contain branching logic (ADR-0007); trivial auto-properties never appear. Local functions get independent entries; lambdas never do — their branches count toward the enclosing method instead.
