# ADR-0006: Analyze the whole solution by default, with filters

## Status

Accepted

## Context

crap4clj analyzes all source files under configured source roots (default
`src`), with optional module-name-fragment filters as CLI arguments. A .NET
analog needs to decide whether the unit of analysis is a single project or
an entire solution.

Options considered:

- Solution-wide by default: discover a `.sln` (or accept `--solution`/
  `--project`), analyze all non-test projects, with optional project/
  namespace-name filters.
- Single project only: require an explicit `.csproj` path; solution-wide
  analysis out of scope for v1.

## Decision

Analyze solution-wide by default. crap4dotnet discovers a `.sln` in the
current directory (or takes an explicit `--solution`/`--project`), analyzes
every non-test project it finds (test-project exclusion per ADR-0011), and
accepts optional project/namespace-name-fragment filters as positional
arguments — the same shape as crap4clj's module filters.

## Consequences

- A single invocation gives a full picture of a solution's risk profile,
  matching how crap4clj defaults to scanning the whole `src` tree.
- Requires `.sln` discovery/parsing and multi-project enumeration in
  `Crap4Dotnet.Core`, which a single-project-only tool would not need.
- `--project`/`--solution` and positional module filters must coexist in the
  CLI surface (ADR-0012).
