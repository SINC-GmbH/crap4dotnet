---
name: crap4dotnet
description: "Calculates cyclomatic complexity, cognitive complexity and CRAP scores for C# methods, constructors, local functions, and branching properties by combining Roslyn-based complexity analysis with Cobertura/LCOV test coverage data, generating sorted reports that identify high-risk under-tested code. Use when the user asks for a CRAP report, cyclomatic or cognitive complexity analysis, a cognitive complexity gate, or code quality metrics on a .NET/C# project."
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

# Fail (exit 2) if any member's cognitive complexity is above 15, or above n
crap4dotnet --cognitive-threshold
crap4dotnet --cognitive-threshold 10

# Full option list
crap4dotnet --help
```

By default (no `--use-existing-coverage`), crap4dotnet deletes stale `TestResults` output, runs `dotnet test --collect:"XPlat Code Coverage"` (or your `--coverage-command`), and uses the coverage report it produced even if the command exits non-zero (for example because some tests failed), with a warning on stderr. It stops with exit code 1, writing no report, only when no `coverage.cobertura.xml` was produced.

### Output

A table sorted by CRAP score (worst first), plus a `.metrics/crap.json` snapshot written on every run for other tooling to consume:

```
CRAP Report
===========
Function                       Namespace                             CC  Cog    Cov%     CRAP
---------------------------------------------------------------------------------------------
ComplexMethod                  MyApp.Billing                         12   18   45.0%    130.2
SimpleMethod                   MyApp.Billing                          1    0  100.0%      1.0
```

`Cog` is the cognitive complexity (SonarSource rule S3776, scored like sonar-dotnet; JSON field `cognitiveComplexity`, directly after `complexity`). `CC` counts paths (how many tests a member needs); `Cog` measures how hard it is to read — nesting costs extra, an `else if` chain or a flat `switch` stays cheap. The table is still sorted by CRAP, not by `Cog`. Known differences from SonarQube (local functions have their own row, starting at their declared nesting depth + 1; `this.Name(...)` recursion; anonymous methods nest; generic self-calls `Name<T>(...)` are not counted as recursion) are listed in ADR-0015.

### Cognitive complexity gate

`--cognitive-threshold [n]` (opt-in, default 15) fails the run when any reported row (after module filters) has `Cog` **greater than** `n`; equal passes. The table and `.metrics/crap.json` are still written, each offender is listed on stderr as a `gate:` line with score and `file:start-end`, and the exit code is **2**. Exit code 1 means a tool error (bad arguments, missing coverage). A non-integer value after the flag (e.g. `--cognitive-threshold Billing`) is a usage error, never a module filter; put module filters before the flag.

`Cov%`/`CRAP` show `N/A` (not `0%`) when no coverage data could be matched to a method's line range — never mistake "unknown" for "untested".

## Interpreting Scores

| CRAP Score | Meaning |
|-----------|---------|
| 1-5       | Clean — low complexity, well tested |
| 5-30      | Moderate — consider refactoring or adding tests |
| 30+       | Crappy — high complexity with poor coverage |

For `Cog`, SonarQube's default limit is 15 per member; above that, the member is hard to read regardless of coverage.

## How It Works

1. Deletes stale `TestResults` output and runs `dotnet test --collect:"XPlat Code Coverage"` (or a custom `--coverage-command`)
2. Discovers a `.sln` (or uses `--project`/`--solution`), enumerates projects, excludes test projects by `<PackageReference>`
3. Parses every remaining `.cs` file with Roslyn; scores methods, constructors, local functions, and branching property accessors (trivial auto-properties are skipped)
4. Counts decision points: `if`/`else if`, `while`, `do-while`, `for`, `foreach`, each `switch` case label, each `switch` expression arm, `catch` clauses, `&&`/`||`, ternary `?:` (`??` is explicitly excluded; lambda bodies count toward their enclosing method, local functions get their own entry)
5. Reads Cobertura XML (default) or LCOV (`--lcov`) per-line coverage; if a solution's test suite spans multiple test projects, **all** discovered `coverage.cobertura.xml` reports are merged (max hit count per line) rather than only the newest one being used
6. Computes cognitive complexity per row in a separate walker (ADR-0015): `if`/ternary/`switch`/switch expression/loops/`catch` add 1 + nesting, `goto` adds 1 + nesting, `else`/`else if` add 1, each run of the same `&&`/`||` (or `and`/`or` pattern) adds 1, recursion adds 1; lambdas raise nesting; `when`, `is`/`not` patterns, `??`, `?.` add 0
7. Applies the CRAP formula: `CC² × (1 - cov)³ + CC`
8. Sorts by CRAP score descending (N/A last) and prints the table + writes `.metrics/crap.json`
9. If `--cognitive-threshold` is given, lists offenders on stderr and exits 2

Overloaded methods appear as separate rows sharing the same display name — identity is `Namespace + TypeName + MethodName`, with no parameter-signature disambiguation (matches crap4clj/crap4java/crap4go precedent).

## Troubleshooting

- **`dotnet test` fails / coverage command exits non-zero**: if a coverage report was still produced, crap4dotnet prints a warning and reports on the tests that did run. If no report was produced, it prints the failing command and exit code, then stops before touching `.metrics/crap.json`. Run the command yourself to see the real test failure.
- **All coverage shows 0%**: if your solution has multiple test projects, check whether one of them drives the code under test out-of-process (e.g. spawning a subprocess) — Coverlet only instruments the current process, so that project's own report will show zero hits for everything the subprocess did. crap4dotnet merges all discovered reports, so this should self-correct; if it doesn't, verify `dotnet test --collect:"XPlat Code Coverage"` on its own produces a non-empty Cobertura file for the project in question.
- **Functions show N/A coverage**: no coverage report recorded any line in that method's range at all — most commonly a file that no test ever loads/executes, or (rarely) a source-file path shape crap4dotnet's suffix-based path matching didn't recognize. Coverage-to-source matching is intentionally lenient (it matches by path suffix, so both solution-relative and absolute Cobertura filenames resolve), but genuinely divergent layouts can still fail to match.
- **A method I didn't expect appears/disappears**: property accessors are only scored when they contain branching logic (ADR-0007); trivial auto-properties never appear. Local functions get independent entries; lambdas never do — their branches count toward the enclosing method instead.
