# ADR-0011: Exclude test projects by PackageReference, not naming convention

## Status

Accepted

## Context

crap4clj separates source from tests by path convention (`src` vs `spec`).
.NET solutions don't have a single universal path convention for this —
projects are typically separated by `.csproj` boundaries, and naming
patterns like `*.Tests` are common but not guaranteed.

Options considered:

- Naming convention: treat a project as a test project if its name matches
  a pattern (e.g. ends with `.Tests`).
- `<PackageReference>` detection: treat a project as a test project if its
  `.csproj` references a known test SDK package (`Microsoft.NET.Test.Sdk`,
  `xunit`, `NUnit`, `MSTest.TestFramework`).

## Decision

Exclude a project from analysis if its `.csproj` contains a
`<PackageReference>` to any of: `Microsoft.NET.Test.Sdk`, `xunit`, `NUnit`,
`MSTest.TestFramework`.

## Consequences

- More reliable than naming conventions — a project named `Orders.Checks`
  or `Billing.Verification` that happens not to end in `.Tests` is still
  correctly excluded if it references a test SDK; a project incidentally
  named `*.Tests` that isn't actually a test project (rare, but possible)
  isn't incorrectly excluded.
- Consistent with how `dotnet test` itself and Coverlet already identify
  test projects, so crap4dotnet's exclusion logic doesn't diverge from the
  tooling it's built on top of.
- Requires parsing `.csproj` XML for `<PackageReference Include="...">`
  elements as part of solution project enumeration (ADR-0006), rather than
  a simple string match on the project path.

## Amendment: TUnit and `IsTestProject`

TUnit test projects on Microsoft.Testing.Platform reference neither
`Microsoft.NET.Test.Sdk` nor any of the other listed packages. The list now
also contains `TUnit`, `TUnit.Core`, `TUnit.Engine` and `xunit.v3` (xunit v3
projects need no `Microsoft.NET.Test.Sdk`). A project that sets
`<IsTestProject>true</IsTestProject>` in its own `.csproj` is excluded as
well, because that is the property the SDK itself uses to mark test
projects. Properties set in `Directory.Build.props` are not evaluated.
Helper libraries next to the tests (fakes, builders) are not test projects
by either rule; leave them out with `--exclude` (ADR-0019).
