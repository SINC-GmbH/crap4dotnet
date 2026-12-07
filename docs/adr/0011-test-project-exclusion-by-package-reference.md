# ADR-0011: Exclude test projects by PackageReference, not naming convention

## Status

Accepted

## Context

crap4clj separates source from tests by path convention (`src` vs `spec`).
.NET solutions have no single universal path convention for this. Projects
are separated by `.csproj` boundaries, and a name such as `*.Tests` is
common but not guaranteed.

The report must not contain test code: the members of a test project would
score against their own tests (ADR-0006).

Options considered:

- Naming convention: a project is a test project when its name matches a
  pattern, for example it ends with `.Tests`.
- Package reference: a project is a test project when its `.csproj`
  references a known test framework package.
- The `IsTestProject` MSBuild property, which the SDK uses to mark test
  projects.

## Decision

crap4dotnet treats a project as a test project when its own `.csproj`
references a known test framework package or sets
`<IsTestProject>true</IsTestProject>`. It does not look at the project
name. The known packages are listed in `TestProjectDetector.cs`; a new test
framework adds one entry there.

A helper library next to the tests (fakes, builders) is neither a test
project by reference nor by property. It leaves the report with `--exclude`
(ADR-0019).

## Consequences

- A project named `Orders.Checks` that references a test framework is
  excluded, and a non-test project that happens to be named `*.Tests` is
  not.
- Detection reads the `.csproj` XML, as the project enumeration of ADR-0006
  already does. It needs no MSBuild evaluation and no restore.
- A test project that uses a framework missing from the list counts as
  source code until someone adds the framework. TUnit and xunit v3 both
  showed this.
- Properties that come from `Directory.Build.props` or from targets are not
  evaluated, so `IsTestProject` set there is not seen.
- The list of packages lives only in the code. Documents name the rule, not
  the list.
