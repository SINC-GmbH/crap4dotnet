Status: done

# crap4dotnet — Coverage Settings Spec

## Problem Statement

Repos on Microsoft.Testing.Platform often keep their coverage excludes in a
Microsoft.CodeCoverage settings file (`dotnet test --coverage
--coverage-settings eng/codecoverage.xml`). Code excluded there has no lines
in the Cobertura report, so crap4dotnet showed every member in it as N/A,
with one warning each. In the repo that prompted this, a `Sources` exclude
for `Migrations/` produced 49 N/A rows, and a `ModulePaths` exclude for the
Aspire AppHost left a whole non-test project without coverage, which fails
the run (ADR-0016). Repeating the same rules as `--exclude` globs would mean
keeping them in two syntaxes.

## Solution

Add `--coverage-settings <path>`. The default Microsoft.Testing.Platform run
gets the file, and the coverage engine applies it. crap4dotnet then lets the
report decide what is left out, instead of rebuilding the engine's rules from
syntax: in a project the report covers, a member without lines is left out;
a project the report does not cover is left out only when `ModulePaths`
excludes its real assembly path. The decision is ADR-0020.

## User Stories

1. As a developer with a Microsoft.CodeCoverage settings file, I want to pass it with `--coverage-settings`, so that I keep my excludes in one place.
2. As a developer, I want a standalone `<Configuration><CodeCoverage>` file and a `.runsettings` file both accepted, so that I can use the file I already have.
3. As a developer on Microsoft.Testing.Platform, I want the default coverage run to get `--coverage-settings <full path>`, so that the engine applies my rules.
4. As a developer with a custom `--coverage-command`, I want my command left unchanged, so that crap4dotnet does not interfere with it.
5. As a developer on VSTest, I want a note on stderr that Coverlet does not read the file, so that I know only the `ModulePaths` check applies.
6. As a developer, I want members the engine excluded (by `Sources`, `Attributes`, `Functions` or other rules) left out instead of shown as N/A, so that the report matches my coverage setup.
7. As a developer, I want a project that `ModulePaths` excludes left out, so that the run does not fail with "no coverage data found for project".
8. As a developer, I want the `ModulePaths` check run against the assembly path MSBuild reports (`TargetPath`), so that artifacts output, custom output paths and assembly names match what the engine sees.
9. As a developer with a multi-targeting project, I want its first target framework used, so that the check still has a path.
10. As a developer, I want a project that no test loaded to still fail the run, so that a broken coverage run is not hidden by the settings file.
11. As a developer, I want a project whose assembly path MSBuild cannot determine to be kept, with a warning, so that a build problem never removes code from the report silently.
12. As a reviewer, I want every left-out project and the number of left-out members reported on stderr in `note:` lines, so that exclusions stay visible.
13. As a developer, I want an invalid settings file (bad XML, bad regex, no `<CodeCoverage>`) reported with its path, so that I can fix it.
14. As a developer, I want `--coverage-settings` and `--exclude` to combine, so that an item is skipped if either leaves it out.
15. As a developer, I want nothing to change without the flag, so that members the engine could not instrument stay N/A.

## Implementation Decisions

- **Report decides (ADR-0020):** with the flag, in a project where at least one member has coverage data, members without lines are left out. A project with no member covered is checked against `ModulePaths`; only an excluded project is left out. Every other project goes through the project-without-coverage check (ADR-0016) as before.
- **`ModulePaths` rules:** as in Microsoft.CodeCoverage. An empty Include list includes everything, Exclude wins, patterns are .NET regular expressions that match anywhere unless anchored, and matching ignores case. Only `ModulePaths` is evaluated by crap4dotnet; all other lists are applied by the engine and read back from its report.
- **Assembly path:** `dotnet msbuild <project> -getProperty:TargetPath`; for a multi-targeting project, with `-p:TargetFramework=<first>`. Only projects the report does not cover cost an MSBuild evaluation. The resolver sits behind an interface so that tests can replace it.
- **Command:** under Microsoft.Testing.Platform, `--coverage-settings <full path>` is appended to the default command as two separate arguments. Under VSTest the command is unchanged and a `note:` explains why.
- **Modules touched:** a coverage settings reader, a target path resolver interface and its MSBuild implementation in `Crap4Dotnet.Core`; the default command and entry filtering in the runner; the CLI option; README, ADR-0005, ADR-0012 and the skill.

## Testing Decisions

- A good test checks external behavior: report content, exit code, stderr notes and the command passed to the test command runner.
- **Main seam:** the run entry point on a throwaway `.slnx` solution, with a fake target path resolver and hand-written Cobertura files that leave out a migration and a helper project. Prior art: the excludes end-to-end tests.
- **Second seams:** the settings reader (`ModulePaths` include and exclude, `.runsettings` input, invalid files) and the MSBuild resolver against a real single-target and a real multi-targeting project.
- Cases: report decides with notes and no warnings, project no test loaded still fails, unresolvable target path keeps the project with a warning, settings passed to the Microsoft.Testing.Platform run, VSTest note and unchanged command.

## Out of Scope

- Evaluating `Sources`, `Attributes` or `Functions` from syntax (rejected in ADR-0020, because names rebuilt from syntax can only be guessed).
- Reading built assemblies or PDBs.
- Passing the file to Coverlet under VSTest.

## Further Notes

- Written after the implementation. A first version evaluated all four lists from syntax and was replaced, because a rule could match in one tool and not the other.
- With the flag, a member the engine could not instrument also counts as excluded. Without the flag nothing changes.
- An invalid settings file ends the run with exit code 1 and an `error:` line that names the file; the CLI turns the exception into that message.
