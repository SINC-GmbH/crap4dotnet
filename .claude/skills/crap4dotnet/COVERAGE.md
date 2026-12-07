# Coverage collection

## The default run

Without `--use-existing-coverage`, crap4dotnet deletes every `TestResults` folder under the solution directory (the current directory with `--project` and no solution), then runs the tests with coverage. The command depends on the test runner the nearest `global.json` selects, walking up from the solution folder:

- **VSTest** (the default): `dotnet test <solution> --collect:"XPlat Code Coverage"`. Coverlet writes `coverage.cobertura.xml` per test project.
- **Microsoft.Testing.Platform** (`"test": { "runner": "Microsoft.Testing.Platform" }`): `dotnet test --solution <solution> --coverage --coverage-output-format cobertura --results-directory TestResults/crap4dotnet`. Each test project writes `<guid>.cobertura.xml` and needs the `Microsoft.Testing.Extensions.CodeCoverage` extension; TUnit includes it. `--collect` does not exist under this runner.

A non-zero exit code with a report still counts: crap4dotnet warns on stderr and reports on the tests that ran. With no report it stops with exit code 1 and leaves `.metrics/crap.json` untouched.

## Where reports are found

crap4dotnet reads **every** `*.cobertura.xml` with a `TestResults` folder in its path, found recursively under the solution directory, and merges them (maximum hit count per line). This applies after the default run, after a `--coverage-command`, and with `--use-existing-coverage` without a path.

`--coverage-path <path>` replaces that search. It may be repeated and may name a directory, which is searched recursively for `*.cobertura.xml`. `--lcov <file>` reads LCOV instead. Both need `--use-existing-coverage` or `--coverage-command`.

## Custom coverage command

`--coverage-command '<cmd>'` replaces the default run. The command runs as typed, in `cmd.exe` on Windows and `/bin/sh` elsewhere: use double quotes inside it, never single quotes (`cmd.exe` keeps them literally). Write the command for the repo's runner, and make it write a `*.cobertura.xml` inside a `TestResults` folder under the solution directory, or pass the report with `--coverage-path`.

```bash
# VSTest
crap4dotnet --coverage-command 'dotnet test --collect:"XPlat Code Coverage" --filter Category=Unit'

# Microsoft.Testing.Platform with TUnit: keep the default arguments, then add your own
crap4dotnet --coverage-command 'dotnet test --solution MySolution.slnx --coverage --coverage-output-format cobertura --results-directory TestResults/crap4dotnet --treenode-filter "/*/*/*/*[Category=Unit]"'
```

A coverage tool that writes elsewhere: run it yourself, then `crap4dotnet --use-existing-coverage --coverage-path <file-or-dir>` (or `--lcov <file>`).

## Excluding code from coverage

`[ExcludeFromCodeCoverage]` works under both runners. For file or assembly filters:

- **VSTest**: a Coverlet runsettings filter such as `ExcludeByFile`. `dotnet test` does not load a `.runsettings` file by itself: add `--settings coverage.runsettings` to a `--coverage-command`, or set `RunSettingsFilePath` in the test project.
- **Microsoft.Testing.Platform**: a Microsoft.CodeCoverage settings file (standalone XML or `.runsettings`), given to crap4dotnet as `--coverage-settings <path>`. The default run passes it on; a `--coverage-command` must pass it itself. Members the report then omits are left out instead of shown as `N/A`. A project the report does not cover at all is left out when the file's `ModulePaths` excludes its assembly (checked against the `TargetPath` MSBuild reports); otherwise it fails as a project without coverage. Both counts appear on stderr in `note:` lines. Under VSTest the file is not passed to Coverlet; only the `ModulePaths` check applies.

## Coverage errors and wrong coverage

- **`error: no coverage data found for project <name>`**: a non-test project has no entry at all in the merged reports, so the coverage run missed it. This check runs on every run, not only with a gate. Check that a test project references it and that the run instruments it, or exclude its assembly in the `ModulePaths` of a `--coverage-settings` file.
- **A test project appears in the report**: crap4dotnet excludes a project whose `.csproj` references `Microsoft.NET.Test.Sdk`, `xunit`, `NUnit`, `MSTest.TestFramework`, `TUnit`, `TUnit.Core` or `TUnit.Engine`, or sets `<IsTestProject>true</IsTestProject>`. Properties from `Directory.Build.props` are not evaluated.
- **0% for code that tests do run**: a test that drives the code in a child process (for example by starting the built executable) records no hits under Coverlet, which instruments only the test process. Another test project's report usually covers that code, and the merge picks it up. If it does not, run the runner's default command above on its own and check its report for that project.
- **`N/A` for a member**: no report line falls in the member's range. Usually no test loads the file; rarely the report's file paths do not end in the solution-relative path (matching is by path suffix, so absolute and relative paths both work).
