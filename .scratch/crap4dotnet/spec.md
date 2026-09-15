Status: ready-for-agent

# crap4dotnet — Initial Implementation Spec

## Problem Statement

Robert C. Martin's CRAP (Change Risk Anti-Pattern) metric — combining
cyclomatic complexity with test coverage to surface the riskiest code to
change — exists for Clojure (crap4clj), Java (crap4java), and Go (crap4go).
There is no equivalent for .NET/C#. Teams working in C# have no single-command
way to find methods that are both complex and under-tested, short of
manually cross-referencing a coverage report against a complexity tool.

## Solution

A `dotnet` CLI tool, `crap4dotnet`, that runs against a C# solution: it
(optionally) runs the test suite with coverage collection, parses every
project's source with Roslyn to compute cyclomatic complexity per method/
constructor/local function/branching-property-accessor, joins that against
coverage data, computes the CRAP score, and prints a sorted report while
writing a committable `.metrics/crap.json` snapshot — mirroring the
reference tools' workflow with idiomatic .NET tooling (Roslyn, Coverlet).

## User Stories

1. As a developer, I want to run one command and get a CRAP report for my
   whole solution, so that I don't have to manually cross-reference
   coverage and complexity tools.
2. As a developer, I want the tool to run my tests and collect coverage for
   me by default, so that I don't need a separate coverage step before
   analyzing.
3. As a developer, I want to skip re-running tests and reuse an existing
   coverage report, so that I can iterate quickly when coverage hasn't
   changed.
4. As a developer, I want to point the tool at a custom coverage command,
   so that projects with non-standard test/coverage pipelines still work.
5. As a developer, I want complexity computed from a real C# parse (not
   regex), so that string literals, comments, and multi-line statements
   don't produce incorrect scores.
6. As a developer, I want methods, constructors, and local functions scored
   individually, so that I can see exactly which unit of logic is risky.
7. As a developer, I want branching property accessors scored like methods,
   so that non-trivial computed properties aren't invisible to the report.
8. As a developer, I want trivial auto-properties excluded from the report,
   so that the output isn't cluttered with zero-complexity noise.
9. As a developer, I want lambda bodies to count toward their enclosing
   method's complexity, so that LINQ-heavy methods are scored accurately
   instead of looking artificially simple.
10. As a developer, I want `??` excluded from complexity counting, so that
    null-coalescing chains don't inflate scores unexpectedly.
11. As a developer, I want the tool to automatically skip test projects, so
    that I don't have to manually filter them out of the report.
12. As a developer, I want test-project detection based on package
    references rather than naming conventions, so that projects that don't
    follow a `*.Tests` naming pattern are still excluded correctly.
13. As a developer, I want the tool to analyze my whole solution by default,
    so that a single run gives me a full risk picture.
14. As a developer, I want to narrow analysis to specific projects or
    namespaces via filter arguments, so that I can focus on a module I'm
    about to change.
15. As a developer, I want to point the tool at a specific `.csproj` or
    `.sln` explicitly, so that it works in repos with non-standard layouts
    or multiple solutions.
16. As a developer, I want coverage read from Cobertura XML by default
    (matching `dotnet test --collect:"XPlat Code Coverage"` output), so
    that no extra coverage configuration is needed for the common case.
17. As a developer, I want to supply an LCOV file instead, so that projects
    already generating LCOV don't need to switch formats.
18. As a developer, I want a sorted, human-readable table in the terminal
    (worst CRAP score first), so that I can immediately see where to focus.
19. As a developer, I want a committable `.metrics/crap.json` snapshot
    written on every run, so that other tooling (dashboards, review tools)
    can consume the same data without re-running analysis.
20. As a developer, I want methods with unresolvable coverage data reported
    as N/A (with a warning), rather than silently scored as 0% covered, so
    that I don't mistake "unknown" for "untested."
21. As a developer, I want overloaded methods to appear as separate report
    rows (even though they share the same displayed name), so that neither
    overload's score is silently lost or merged with the other.
22. As a developer, I want to install the tool via `dotnet tool install`, so
    that setup follows the standard .NET tool workflow rather than a custom
    script.
23. As a developer, I want `--help` to list all available options, so that
    I don't have to read documentation to discover the CLI surface.

## Implementation Decisions

Full reasoning for each of these lives in `docs/adr/0001` through `0013`;
this section summarizes the decisions the implementation must follow.

- **Modules** (ADR-0001–0006, 0009): four modules —
  `Crap4Dotnet.Complexity`, `Crap4Dotnet.Coverage`, `Crap4Dotnet.Crap`,
  `Crap4Dotnet.Core` — plus a CLI entry point.
- **`Crap4Dotnet.Complexity`** (ADR-0001, 0004, 0007, 0008, 0010): built on
  `Microsoft.CodeAnalysis.CSharp` (Roslyn). Its primary interface is a
  function that takes C# source text and a namespace/type context and
  returns a list of scoreable members, each with name, containing type,
  namespace, start/end line, and complexity. Scoreable members: methods,
  constructors, local functions, and property accessors that have a body
  containing at least one decision point (trivial auto-properties are
  skipped). Decision points counted: `if`/`else if`, `while`, `do-while`,
  `for`, `foreach`, `switch` statement case labels, `switch` expression arms
  (including pattern `when` guards and `or`/`and` patterns), `catch`
  clauses, `&&`, `||`, ternary `?:`. `??` is explicitly excluded. Lambda/
  anonymous-delegate bodies contribute to their enclosing member's count;
  local functions get independent entries.
- **`Crap4Dotnet.Coverage`** (ADR-0002): parses Cobertura XML (primary
  format, produced by `dotnet test --collect:"XPlat Code Coverage"`) and
  LCOV (alternate format via `--lcov`) into a per-file, per-line coverage
  map. Provides a range-aggregation function that computes a coverage
  percentage over a member's start/end line range.
- **`Crap4Dotnet.Crap`** (formula, unchanged from reference tools): CRAP
  score = `CC² × (1 - coverage)³ + CC`, where coverage is a 0–1 fraction.
  Provides sort-by-CRAP-descending (unresolvable/N/A entries sort last) and
  both table and JSON report formatting.
- **`Crap4Dotnet.Core`** (ADR-0005, 0006, 0011): orchestration entry point,
  `Run(options)`. By default (no `--use-existing-coverage`): deletes stale
  coverage output, runs `dotnet test --collect:"XPlat Code Coverage"` (or a
  user-supplied `--coverage-command`), aborting with a non-zero exit before
  writing any metrics if that command fails. Discovers a `.sln` (or uses
  `--project`/`--solution`), enumerates all projects, and excludes any whose
  `.csproj` contains a `<PackageReference>` to `Microsoft.NET.Test.Sdk`,
  `xunit`, `NUnit`, or `MSTest.TestFramework`. Parses every remaining `.cs`
  file, joins complexity against coverage (unmatched members get `null`
  coverage plus a stderr warning, never a silent 0%), computes CRAP scores,
  sorts worst-first, prints the table, and writes `.metrics/crap.json` as a
  full rebuild (not differential) on every run.
- **Identity / overload handling** (ADR-0009): report entries are identified
  by `Namespace + TypeName + MethodName` only — no parameter-signature
  disambiguation. Overloads are never merged; each produces its own entry
  and its own complexity/coverage computation, but shares a display label
  with any other overload of the same name. This intentionally matches the
  precedent set by crap4clj, crap4java, and crap4go.
- **CLI surface** (ADR-0012):
  ```
  crap4dotnet [module-filter ...]

    -h, --help
    -p, --project <path>          Path to a .csproj. May be repeated.
    -s, --solution <path>         Path to a .sln. Default: discover one in cwd.
        --use-existing-coverage   Skip running `dotnet test`; use existing coverage file.
        --coverage-path <path>    Cobertura XML (or --lcov) to read. Default: newest **/TestResults/**/coverage.cobertura.xml.
        --lcov <path>             Read LCOV instead of Cobertura.
        --coverage-command <cmd>  Custom command to run instead of `dotnet test --collect:"XPlat Code Coverage"`.
  ```
- **Report output**: table columns `Function | Namespace | CC | Cov% | CRAP`,
  sorted worst-first, printed to stdout; `.metrics/crap.json` with shape
  `{"entries": [{"name", "namespace", "typeName", "complexity", "coverage", "crap"}]}`.
- **Packaging** (ADR-0003, 0013): distributed as a `dotnet tool`, package
  and command id `crap4dotnet`, targeting `net10.0` (single-target, no
  multi-targeting for v1), depending on `Microsoft.CodeAnalysis.CSharp`.

## Testing Decisions

- Tests should assert on external behavior (inputs → outputs / observable
  effects), never on internal implementation details like private helper
  structure. There is no prior C# codebase to follow conventions from —
  this is the first code in the repo — so the seams below establish the
  convention going forward.
- **`Crap4Dotnet.Complexity`** — unit tests against small C# source-text
  snippets with a known expected complexity, one case per decision-point
  category from the Implementation Decisions section above, including an
  explicit case proving `??` is excluded, a lambda-inside-method case
  proving the lambda's branches count toward the enclosing method, and a
  local-function case proving it gets its own entry. Also: an
  auto-property (skipped) vs. a branching-accessor (scored) case, and an
  overload case proving both overloads get independent entries.
- **`Crap4Dotnet.Coverage`** — unit tests against small Cobertura XML and
  LCOV fixture strings with known per-line hit counts, asserting the
  range-aggregation function produces the expected percentage, including a
  case with zero covered lines and a case where the range has no coverage
  data at all (should signal "unresolvable," not 0%).
- **`Crap4Dotnet.Crap`** — unit tests for the formula against hand-computed
  expected values, the sort order (descending CRAP, N/A last), and both
  report formatters (table and JSON) against fixed input data.
- **`Crap4Dotnet.Core` (integration seam)** — one end-to-end test that
  invokes `Run(options)` with `--use-existing-coverage` against a small,
  checked-in fixture solution (one non-test project with a handful of
  methods covering multiple complexity/coverage combinations, plus one
  project referencing a test SDK package to prove exclusion) and a
  pre-baked Cobertura fixture file, asserting on both the printed table and
  the written `.metrics/crap.json` contents. This is the single integration
  seam for the whole pipeline — it does not spawn a real `dotnet test`
  process; that orchestration path (running the actual coverage command)
  is exercised manually per the plan's Verification section, not by an
  automated test, since it depends on the real `dotnet test` toolchain
  being present and slow to run.

## Out of Scope

- Parameter-signature-based overload disambiguation (explicitly decided
  against — ADR-0009).
- Multi-targeting to older TFMs (`net8.0`/`net9.0`) — single-target
  `net10.0` only for v1 (ADR-0013).
- Differential/incremental metrics (`.metrics/crap.json` is always a full
  rebuild, never a diff against a prior run).
- VB.NET or F# source analysis — C# only.
- Any UI/dashboard consuming `.metrics/crap.json` — this spec covers
  producing that file, not visualizing it.
- Automated testing of the real `dotnet test`-spawning orchestration path
  (covered by manual verification only, per the plan).

## Further Notes

- All 13 design decisions referenced above were cross-checked against the
  three reference implementations (`unclebob/crap4clj`, `unclebob/crap4java`,
  `unclebob/crap4go`) directly, not from memory — see the ADRs for the
  specific evidence (e.g. ADR-0009's comparison of each tool's identity-key
  approach).
- The existing plan file
  (`~/.claude/plans/i-would-like-you-glowing-emerson.md`) contains the same
  architecture and data flow described here in narrative form and can be
  treated as superseded by this spec plus the ADRs.
