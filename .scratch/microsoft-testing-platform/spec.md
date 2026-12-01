Status: done

# crap4dotnet — Microsoft.Testing.Platform and TUnit Spec

## Problem Statement

From .NET 10, a repo can switch `dotnet test` from VSTest to
Microsoft.Testing.Platform by setting `"test": { "runner":
"Microsoft.Testing.Platform" }` in `global.json`. In that mode the default
coverage command, `dotnet test <solution> --collect:"XPlat Code Coverage"`, fails,
because `--collect` does not exist there. The coverage extension writes one
`<guid>.cobertura.xml` per test project, and crap4dotnet only looked for
`coverage.cobertura.xml`. TUnit test projects reference neither
`Microsoft.NET.Test.Sdk` nor xUnit, NUnit or MSTest, so crap4dotnet treated
them as production code. A bare `crap4dotnet` run in such a repo failed or
reported the tests themselves.

## Solution

Read the test runner from the nearest `global.json`, as the SDK does. Under
Microsoft.Testing.Platform, run
`dotnet test --solution <solution> --coverage --coverage-output-format cobertura --results-directory TestResults/crap4dotnet`.
Discover every `*.cobertura.xml` under a `TestResults` folder and merge them.
Count projects that reference `TUnit`, `TUnit.Core` or `TUnit.Engine`, or set
`<IsTestProject>true</IsTestProject>`, as test projects. The decisions are
amendments to ADR-0005 and ADR-0011.

## User Stories

1. As a developer on Microsoft.Testing.Platform, I want a bare `crap4dotnet` run to collect coverage, so that I do not need a custom `--coverage-command`.
2. As a developer on VSTest, I want the default coverage command to stay `dotnet test <solution> --collect:"XPlat Code Coverage"`, so that nothing changes for me.
3. As a developer, I want crap4dotnet to read the same `global.json` the SDK reads (the nearest one walking up from the solution folder), so that both tools agree on the runner.
4. As a developer, I want comments and trailing commas in `global.json` to be accepted, so that a file the SDK accepts does not break crap4dotnet.
5. As a developer, I want the GUID-named reports of Microsoft.Testing.Platform found and merged, so that every test project's coverage counts.
6. As a developer, I want the results written under `TestResults`, so that stale-output deletion treats both runners alike.
7. As a developer with a solution name containing spaces or shell characters, I want it passed to `dotnet` as one argument, without a shell, so that the command works on every platform (ADR-0005).
8. As a developer using TUnit, I want my test projects left out of the report, so that only production code is scored.
9. As a developer, I want a project that sets `<IsTestProject>true</IsTestProject>` left out, so that the SDK's own marker is respected.
10. As a developer, I want `<IsTestProject>false</IsTestProject>` and a reference to `TUnit.Assertions` alone not to mark a test project, so that helper libraries stay in the report.

## Implementation Decisions

- **Runner detection:** walk up from the working directory of the coverage run to the first `global.json`. Microsoft.Testing.Platform is selected only when `test.runner` equals `Microsoft.Testing.Platform`, ignoring case. A nearer `global.json` without a runner means VSTest.
- **Default command under Microsoft.Testing.Platform:** `dotnet test --solution <file name> --coverage --coverage-output-format cobertura --results-directory TestResults/crap4dotnet`. `--solution` is left out when there is no solution. A custom `--coverage-command` is never changed.
- **Discovery:** `*.cobertura.xml` under any `TestResults` folder below the analysis root, merged as before (ADR-0002).
- **Test projects:** the package list in ADR-0011 gains `TUnit`, `TUnit.Core` and `TUnit.Engine`. `<IsTestProject>true</IsTestProject>` in the `.csproj` itself also marks a test project. Properties from `Directory.Build.props` are not evaluated.
- **Modules touched:** a new test runner detector and the test project detector in `Crap4Dotnet.Core`, the default coverage command and discovery in the runner, help text, README, CLAUDE.md and the skill.

## Testing Decisions

- A good test checks external behavior: the command passed to the test command runner, the exit code and the report content.
- **Main seam:** the run entry point with a fake test command runner that writes a GUID-named report, on a throwaway `.slnx` solution with a TUnit test project. Prior art: the default orchestration tests.
- **Second seam:** the detectors, with temporary `global.json` and `.csproj` files.
- Cases: runner from the nearest `global.json`, a nearer `global.json` without a runner, JSON with comments and trailing commas, the Microsoft.Testing.Platform command, the unchanged VSTest command, TUnit and `IsTestProject` detection including the negative cases.

## Out of Scope

- Passing a coverage settings file to the run (see the coverage settings spec, ADR-0020).
- Evaluating MSBuild properties to find test projects.
- Runners other than VSTest and Microsoft.Testing.Platform.

## Further Notes

- Written after the implementation, from the work that led to the feature: a .NET 10 repo with a `.slnx` solution, TUnit tests and `global.json` selecting Microsoft.Testing.Platform.
- The Microsoft.Testing.Platform run needs the `Microsoft.Testing.Extensions.CodeCoverage` extension in the test projects; TUnit includes it.
