---
name: crap4dotnet
description: "Calculates cyclomatic complexity, cognitive complexity and CRAP scores for C# methods, constructors, local functions, and branching properties by combining Roslyn-based complexity analysis with Cobertura/LCOV test coverage data, generating sorted reports that identify high-risk under-tested code. Use when the user asks for a CRAP report, cyclomatic or cognitive complexity analysis, a CRAP gate, a CRAP baseline ratchet, a cognitive complexity gate, or code quality metrics on a .NET/C# project."
---

# crap4dotnet — CRAP Metric for .NET

Computes the **CRAP** (Change Risk Anti-Pattern) score for every method, constructor, local function, and branching property accessor in a C# solution. CRAP combines cyclomatic complexity with test coverage to identify code that is both complex and under-tested.

## Setup

Install as a global `dotnet` tool:

```bash
dotnet tool install --global SincGmbH.Crap4Dotnet
```

Or as a local tool (pinned per-repo via a tool manifest):

```bash
dotnet new tool-manifest   # if the repo doesn't have one yet
dotnet tool install SincGmbH.Crap4Dotnet
```

No project-file changes are required beyond the test SDK packages your projects already reference — crap4dotnet auto-excludes any project whose `.csproj` references `Microsoft.NET.Test.Sdk`, `xunit`, `NUnit`, `MSTest.TestFramework`, `TUnit`, `TUnit.Core` or `TUnit.Engine`, or sets `<IsTestProject>true</IsTestProject>`.

## Usage

```bash
# Analyze the whole solution: discovers the single .sln or .slnx in cwd, runs
# the tests with coverage, prints a report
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
# The command runs as given, in cmd.exe on Windows and /bin/sh elsewhere:
# use double quotes inside it, never single quotes (cmd.exe keeps them literally)
crap4dotnet --coverage-command 'dotnet test --collect:"XPlat Code Coverage" --filter Category=Unit'

# Fail (exit 2) if any member's cognitive complexity is above 15, or above n
crap4dotnet --cognitive-threshold
crap4dotnet --cognitive-threshold 10

# Fail (exit 2) if any member's CRAP score is above 30, or above n
crap4dotnet --crap-threshold
crap4dotnet --crap-threshold 15

# CRAP gate with a baseline: only new or worse members fail. Write the new
# report to another path so the committed baseline stays intact.
crap4dotnet --crap-threshold 30 --baseline .metrics/crap.json --output .metrics/crap.after.json

# Show only entries with CRAP >= 10 in the table (report file and gates see all)
crap4dotnet --min-crap 10

# Full option list
crap4dotnet --help
```

By default (no `--use-existing-coverage`), crap4dotnet deletes stale `TestResults` output, runs the tests with coverage (or your `--coverage-command`, passed to the shell as typed), and uses the coverage report it produced even if the command exits non-zero (for example because some tests failed), with a warning on stderr. It stops with exit code 1, writing no report, only when no Cobertura report was produced.

The default coverage run depends on the test runner that the nearest `global.json` selects: under VSTest (the default) it is `dotnet test <solution> --collect:"XPlat Code Coverage"`; when `global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }` it is `dotnet test --solution <solution> --coverage --coverage-output-format cobertura --results-directory TestResults/crap4dotnet`. The test projects then need the `Microsoft.Testing.Extensions.CodeCoverage` extension; TUnit includes it.

#### Where crap4dotnet looks for coverage

Without `--coverage-path`/`--lcov`, crap4dotnet reads **every** file named `*.cobertura.xml` (Coverlet's `coverage.cobertura.xml` and Microsoft.Testing.Platform's `<guid>.cobertura.xml`) whose path has a `TestResults` directory segment, found recursively under the solution directory (the current directory when you use `--project` without a solution). The files are merged. This also applies to `--use-existing-coverage` without a path, and before each run every `TestResults` directory under that root is deleted.

So a custom `--coverage-command` must write Cobertura to a file whose name ends in `.cobertura.xml` inside a `TestResults` folder under the solution directory (both default runs do this). A report with another name or location is ignored, and the run stops with exit code 1 and `no *.cobertura.xml found`. For a coverage tool that writes elsewhere, run it yourself and pass the result with `--use-existing-coverage --coverage-path <file>` or `--lcov <file>`. `--coverage-path` may be repeated and may name a directory, which is searched recursively for `*.cobertura.xml`; all reports found are merged.

### Output

A table sorted by CRAP score (worst first), plus a `.metrics/crap.json` snapshot written on every run (to the `--output` path if given) for other tooling to consume:

```
CRAP Report
===========
Function                       Namespace                             CC  Cog    Cov%     CRAP
---------------------------------------------------------------------------------------------
ComplexMethod                  MyApp.Billing                         12   18   45.0%    130.2
SimpleMethod                   MyApp.Billing                          1    0  100.0%      1.0

Members: 2
```

With `--crap-threshold` the summary line also shows the count above the limit and the offender count: `Members: 2, above CRAP limit 30: 1, offenders: 1`.

`Cog` is the cognitive complexity (SonarSource rule S3776, scored like sonar-dotnet; JSON field `cognitiveComplexity`, directly after `complexity`). `CC` counts paths (how many tests a member needs); `Cog` measures how hard it is to read — nesting costs extra, an `else if` chain or a flat `switch` stays cheap. The table is still sorted by CRAP, not by `Cog`. Known differences from SonarQube (local functions have their own row, starting at their declared nesting depth + 1; `this.Name(...)` recursion; anonymous methods nest; generic self-calls `Name<T>(...)` are not counted as recursion) are listed in ADR-0015.

### Cognitive complexity gate

`--cognitive-threshold [n]` (opt-in, default 15) fails the run when any reported row (after module filters) has `Cog` **greater than** `n`; equal passes. The table and `.metrics/crap.json` are still written, each offender is listed on stderr as a `gate:` line with score and `file:start-end`, and the exit code is **2**. Exit code 1 means a tool error (bad arguments, missing coverage). A non-integer value after the flag (e.g. `--cognitive-threshold Billing`) is a usage error, never a module filter; put module filters before the flag.

### CRAP gate and baseline

`--crap-threshold [n]` (opt-in, default 30, ADR-0016) fails the run when a member's CRAP score is **greater than** `n`. The full report is written first, each offender is listed on stderr as a `gate:` line with score, limit, file and line, and the exit code is **2**. If the cognitive gate is also on, offenders of both gates are listed. Exit code 1 is still a tool error.

`--baseline <path>` (requires `--crap-threshold`, otherwise a usage error) compares with an earlier `.metrics/crap.json`. Only members that are new or have a higher CRAP score than in the baseline, and are above the limit, fail. Old code above the limit may stay but may not get worse. Members are matched by identity key; for overloads that share a key, only the worst current entry of the key can fail, and only if it is worse than the worst baseline entry of that key. A key whose baseline entry has no score counts as new. A missing or invalid baseline file is an error (exit code 1). Do not overwrite the baseline with the run you compare: use `--output` for the new report.

Every entry in `.metrics/crap.json` has `filePath` (relative to the solution root) and `line`, so you can open an offender directly. `--min-crap <n>` only shortens the table. A summary line `Members: ...` follows the table.

Members without coverage data have no CRAP score: the gate skips them, they show `N/A` / `coverage: null`, and stderr ends with `gate: skipped <n> members without coverage data`. A non-test project with no entry at all in the coverage report is an error (exit code 1). This check runs on every run, also with `--use-existing-coverage` or `--coverage-command`, and not only when a gate is on.

To exclude code from coverage, use `[ExcludeFromCodeCoverage]` or a Coverlet runsettings filter such as `ExcludeByFile`. `dotnet test` does not load a `.runsettings` file by itself, so pass it: `--coverage-command 'dotnet test --collect:"XPlat Code Coverage" --settings coverage.runsettings'`, or set `RunSettingsFilePath` in the test project.

`Cov%`/`CRAP` show `N/A` (not `0%`) when no coverage data could be matched to a method's line range — never mistake "unknown" for "untested".

## Interpreting Scores

| CRAP Score | Meaning |
|-----------|---------|
| 1-5       | Clean — low complexity, well tested |
| 5-30      | Moderate — consider refactoring or adding tests |
| 30+       | Crappy — high complexity with poor coverage |

For `Cog`, SonarQube's default limit is 15 per member; above that, the member is hard to read regardless of coverage.

## How It Works

1. Deletes stale `TestResults` output and runs `dotnet test` with coverage for the runner `global.json` selects (or a custom `--coverage-command`)
2. Discovers the single `.sln` or `.slnx`, preferring a `.slnx` over a `.sln` of the same name (or uses `--project`/`--solution`), enumerates projects, excludes test projects by `<PackageReference>` or `<IsTestProject>true`
3. Parses every remaining `.cs` file with Roslyn; scores methods, constructors, local functions, and branching property accessors (trivial auto-properties are skipped)
4. Counts decision points: `if`/`else if`, `while`, `do-while`, `for`, `foreach`, each `switch` case label, each `switch` expression arm, `catch` clauses, `&&`/`||`, ternary `?:` (`??` is explicitly excluded; lambda bodies count toward their enclosing method, local functions get their own entry)
5. Reads Cobertura XML (default) or LCOV (`--lcov`) per-line coverage; if a solution's test suite spans multiple test projects, **all** discovered `*.cobertura.xml` reports are merged (max hit count per line) rather than only the newest one being used
6. Computes cognitive complexity per row in a separate walker (ADR-0015): `if`/ternary/`switch`/switch expression/loops/`catch` add 1 + nesting, `goto` adds 1 + nesting, `else`/`else if` add 1, each run of the same `&&`/`||` (or `and`/`or` pattern) adds 1, recursion adds 1; lambdas raise nesting; `when`, `is`/`not` patterns, `??`, `?.` add 0
7. Applies the CRAP formula: `CC² × (1 - cov)³ + CC`
8. Sorts by CRAP score descending (N/A last) and prints the table + writes `.metrics/crap.json` (or the `--output` path)
9. If `--cognitive-threshold` or `--crap-threshold` is given, lists offenders on stderr and exits 2

Overloaded methods appear as separate rows sharing the same display name — identity is `Namespace + TypeName + MethodName`, with no parameter-signature disambiguation (matches crap4clj/crap4java/crap4go precedent).

## Troubleshooting

- **`dotnet test` fails / coverage command exits non-zero**: if a coverage report was still produced, crap4dotnet prints a warning and reports on the tests that did run. If no report was produced, it prints the failing command and exit code, then stops before touching `.metrics/crap.json`. Run the command yourself to see the real test failure.
- **All coverage shows 0%**: if your solution has multiple test projects, check whether one of them drives the code under test out-of-process (e.g. spawning a subprocess) — Coverlet only instruments the current process, so that project's own report will show zero hits for everything the subprocess did. crap4dotnet merges all discovered reports, so this should self-correct; if it doesn't, verify `dotnet test --collect:"XPlat Code Coverage"` on its own produces a non-empty Cobertura file for the project in question.
- **Functions show N/A coverage**: no coverage report recorded any line in that method's range at all — most commonly a file that no test ever loads/executes, or (rarely) a source-file path shape crap4dotnet's suffix-based path matching didn't recognize. Coverage-to-source matching is intentionally lenient (it matches by path suffix, so both solution-relative and absolute Cobertura filenames resolve), but genuinely divergent layouts can still fail to match.
- **A method I didn't expect appears/disappears**: property accessors are only scored when they contain branching logic (ADR-0007); trivial auto-properties never appear. Local functions get independent entries; lambdas never do — their branches count toward the enclosing method instead.
