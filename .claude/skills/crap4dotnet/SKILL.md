---
name: crap4dotnet
description: "Runs crap4dotnet on a C# solution: CRAP score (cyclomatic complexity combined with test coverage) and cognitive complexity per member. Use when the user asks for a CRAP report, a cyclomatic or cognitive complexity analysis, a CRAP or cognitive complexity gate, a CRAP baseline ratchet, or code quality metrics on a .NET/C# project."
---

# crap4dotnet

Scores every method, constructor, local function and branching property accessor in a C# solution. CRAP = `CC² × (1 - cov)³ + CC`: high when code is both complex and under-tested.

## Run

If `crap4dotnet` is not on the PATH, install it: `dotnet tool install --global SincGmbH.Crap4Dotnet`, or in the repo's tool manifest with `dotnet tool install SincGmbH.Crap4Dotnet` and run it as `dotnet tool run crap4dotnet`.

```bash
crap4dotnet                     # finds the .sln/.slnx in cwd, runs the tests with coverage, prints the report
crap4dotnet -s MySolution.slnx  # name the solution; or -p src/A/A.csproj -p src/B/B.csproj
crap4dotnet Billing Orders      # module filters: only these projects/namespaces
crap4dotnet --use-existing-coverage --coverage-path TestResults   # reuse Cobertura reports (file or directory), skip the test run
crap4dotnet --min-crap 10       # shorten the table; the report file and gates still see every member
crap4dotnet --help              # every option
```

Test projects are left out of the report automatically. The coverage run depends on the test runner the repo's `global.json` selects (VSTest or Microsoft.Testing.Platform). Read [COVERAGE.md](COVERAGE.md) before writing a `--coverage-command` or excluding code from coverage, and when the run stops with a coverage error or coverage looks wrong (0%, `N/A`).

## Read the report

```
Function                       Namespace                             CC  Cog    Cov%     CRAP
ComplexMethod                  MyApp.Billing                         12   18   45.0%    130.2
SimpleMethod                   MyApp.Billing                          1    0  100.0%      1.0
Members: 2
```

The table is sorted by CRAP, worst first. Every run also rewrites `.metrics/crap.json` (or the `--output` path); each entry has `filePath` (relative to the solution root) and `line`.

- `CC` counts paths: how many tests a member needs.
- `Cog` measures how hard the member is to read (SonarSource S3776): nesting costs extra, a flat `switch` stays cheap. SonarQube's default limit is 15.
- `Cov%`/`CRAP` show `N/A` when no coverage line matched the member: unknown, which is different from untested (`0%`).

| CRAP  | Meaning |
|-------|---------|
| 1-5   | Clean: low complexity, well tested |
| 5-30  | Moderate: add tests or refactor |
| 30+   | Crappy: complex and poorly tested |

Read [SCORING.md](SCORING.md) when a score, a missing row or a duplicate row surprises you.

## Gates

Exit codes: 0 passed, 1 tool error (bad arguments, missing coverage), 2 a gate failed. A failed gate still writes the full report and lists each offender on stderr as a `gate:` line with score and `file:line`.

- `--cognitive-threshold [n]` (default 15) fails when a reported row has `Cog` greater than `n`. A non-integer after the flag is a usage error, so put module filters before it.
- `--crap-threshold [n]` (default 30) fails when a member's CRAP is greater than `n`. Members without coverage data have no score and are skipped; stderr ends with `gate: skipped <n> members without coverage data`.
- `--baseline <path>` (requires `--crap-threshold`) ratchets against an earlier `.metrics/crap.json`: only members that are new or scored higher than in the baseline fail. Write the new run elsewhere so the baseline stays intact:

```bash
crap4dotnet --crap-threshold 30 --baseline .metrics/crap.json --output .metrics/crap.after.json
```

Overloads share one identity key, so for them only the worst current entry is compared with the worst baseline entry of that key.
