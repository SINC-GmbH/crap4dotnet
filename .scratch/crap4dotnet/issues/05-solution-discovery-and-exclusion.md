# 05 — Solution-wide discovery, test-project exclusion, filters

**What to build:** extend `Crap4Dotnet.Core` from single-project analysis
to full solution-wide analysis with test-project exclusion and narrowing
filters, per ADR-0006 and ADR-0011.

**Blocked by:** 02

**Status:** done

- [x] `--solution <path>` (or auto-discovering a single `.sln` in the
      current directory) enumerates all projects in the solution
- [x] Any project whose `.csproj` contains a `<PackageReference>` to
      `Microsoft.NET.Test.Sdk`, `xunit`, `NUnit`, or `MSTest.TestFramework`
      is excluded from analysis
- [x] Running `crap4dotnet --solution <fixture-solution> --use-existing-coverage --coverage-path <fixture-cobertura.xml>` analyzes the ticket-01 fixture's non-test project and excludes its test project
- [x] Positional module-filter arguments restrict analysis to
      projects/namespaces whose name contains the given fragment(s)
- [x] `-p`/`--project` remains supported and repeatable, for pointing at
      specific `.csproj` files instead of/alongside a solution
- [x] Unit or integration tests prove: a project referencing a test SDK
      package is excluded by default, and a module filter narrows the
      result set correctly

## Comments

Added `SolutionParser` (regex over `Project(...) = "Name", "Path.csproj"`
lines) and `TestProjectDetector` (XML `PackageReference/@Include` match) in
`Crap4Dotnet.Core`. `RunOptions.ProjectPath` (singular) was replaced with
`ProjectPaths` (repeatable) + `SolutionPath` + `ModuleFilters`; exclusion by
package reference applies uniformly regardless of whether a project came
from `--solution` discovery or an explicit `--project`. Module filters match
against project name, namespace, or type name (substring, case-insensitive)
— chosen since the ticket-01 fixture only has one project/namespace to test
against; ticket 07 should confirm this matches the final CLI surface's
intended filter semantics. Coverage-path-matching root is now the solution
file's directory when a solution is known, falling back to the ticket-02
convention (parent of project directory) when only explicit `--project`
paths are given.
