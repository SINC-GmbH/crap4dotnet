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

## Amendment: `.slnx` solutions

Discovery also accepts the XML solution format `.slnx`. It looks for
exactly one `*.sln` or `*.slnx` in the current directory, ignoring the case
of the extension. A `.sln` next to a `.slnx` of the same name, as
`dotnet sln migrate` leaves them, resolves to the `.slnx`; any other
combination of several solution files is ambiguous. `--solution` accepts
either format. The coverage run names the solution (ADR-0005).

## Amendment: empty runs fail

A run with nothing to analyze fails with exit code 1 instead of printing an
empty report: no single solution found and no `--solution`/`--project`
given, every project a test project or excluded (ADR-0019), or no member
left after generated code, excludes and module filters.
