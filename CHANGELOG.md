# Changelog

All notable changes to crap4dotnet are recorded in this file. The format
follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the
project uses [Semantic Versioning](https://semver.org/).

## Unreleased

### Added

- GitHub Actions job `qa`: runs crap4dotnet on its own solution and fails a
  pull request with a CRAP score above 5 or a cognitive complexity above 7.
- GitHub Actions job `mutation`: Stryker.NET report per project, informational
  only.
- `.slnx` solutions: discovered in the current directory and accepted by
  `--solution`. Next to a `.sln` of the same name, the `.slnx` wins.
- `--coverage-path` may be repeated and accepts a directory, which is
  searched recursively for `*.cobertura.xml`. All reports are merged, as
  discovered reports already were. A path that does not exist, or a
  directory without reports, fails the run with exit code 1; every such path
  is reported.
- Microsoft.Testing.Platform: when the nearest `global.json` selects it as
  the test runner, the default coverage run is
  `dotnet test --solution <solution> --coverage --coverage-output-format cobertura --results-directory TestResults/crap4dotnet`
  instead of `--collect:"XPlat Code Coverage"` (ADR-0005). Coverage
  discovery matches every `*.cobertura.xml` under a `TestResults` folder, not
  only `coverage.cobertura.xml`.
- Projects that reference `TUnit`, `TUnit.Core` or `TUnit.Engine`, or set
  `<IsTestProject>true</IsTestProject>`, count as test projects (ADR-0011).

### Changed

- The default coverage command names the solution,
  `dotnet test <solution> --collect:"XPlat Code Coverage"`, and starts
  `dotnet` directly instead of through a shell (ADR-0005).
- The `publish` job runs in the `release` environment: only `v*` tags may use
  it and a reviewer must approve each run. The actions in `build.yml` are
  pinned by commit SHA.

### Fixed

- On Windows, a coverage command with quotes, including the default
  `--collect:"XPlat Code Coverage"`, failed with MSB1008, because its quotes
  reached `cmd.exe` escaped as `\"`. A custom `--coverage-command` now
  reaches the shell exactly as typed.
- The `--coverage-command` examples in the README and the skill used single
  quotes inside the command, which `cmd.exe` keeps literally. They now use
  double quotes, which work in `cmd.exe` and `/bin/sh`.

## 1.3.3 - 2026-12-01

### Added

- NuGet package description.
- GitHub release for every `v*` tag, with the `.nupkg` attached and the
  notes taken from this file.

### Changed

- The NuGet package ID is now `SincGmbH.Crap4Dotnet` (ADR-0018), because
  nuget.org reserves `SINC.Crap4Dotnet`. Version 1.3.2 was never published.
  In a tool manifest, use `sincgmbh.crap4dotnet`.

## 1.3.2 - 2026-11-30

### Added

- GitHub Actions workflow (`build.yml`): builds and tests every push and pull
  request, and publishes to nuget.org on `v*` tags through trusted
  publishing.

### Changed

- The NuGet package ID is now `SINC.Crap4Dotnet` (ADR-0017), because
  `crap4dotnet` belongs to another project on nuget.org. The command name
  `crap4dotnet` is unchanged. Install with
  `dotnet tool install SINC.Crap4Dotnet`. In a tool manifest, replace the
  `crap4dotnet` entry with `sinc.crap4dotnet`.

## 1.3.1 - 2026-11-30

### Added

- MIT license (`LICENSE`), also declared in the NuGet package metadata.
- `CODE_OF_CONDUCT.md` (Contributor Covenant 3.0) and `CODING_GUIDELINES.md`.
- Section on AI-assisted contributions in `CONTRIBUTING.md`.
- README sections for acknowledgements and license.

### Changed

- Commit messages follow Conventional Commits. Contributions come from a fork
  with pull requests against `main`.

## 1.3.0 - 2026-11-09

### Added

- Opt-in CRAP gate `--crap-threshold [n]` (default 30, ADR-0016). A member
  with a CRAP score greater than `n` is listed on stderr with file and line,
  and the exit code is 2. Without the flag, behavior and exit codes do not
  change.
- `--baseline <path>`: with `--crap-threshold`, only members that are new or
  have a higher CRAP score than in an earlier `.metrics/crap.json` (and are
  above the limit) fail the gate. Overloads share a key: only the worst
  current entry per key is compared with the baseline worst. A baseline key
  without a score counts as new. Without `--crap-threshold` it is a usage
  error.
- `--output <path>` replaces the report path `.metrics/crap.json`.
- `--min-crap <n>` hides entries with a CRAP score below `n` in the table
  only; the report file and the gates see all entries.
- `filePath` and `line` in every entry of `.metrics/crap.json`.
- Summary line below the table: member count, and with `--crap-threshold`
  the count above the limit and the offender count.
- The CRAP gate skips members without coverage data and prints their count
  on stderr. A non-test project with no entry in the coverage report is an
  error (exit code 1).
- README section on excluding code from coverage. `dotnet test` does not
  load a `.runsettings` file by itself; pass it with `--settings` through
  `--coverage-command`.

## 1.2.0 - 2026-09-24

### Added

- Cognitive complexity score for every reported member (methods,
  constructors, local functions, branching property accessors). It is
  defined by SonarSource's Cognitive Complexity whitepaper and scored like
  sonar-dotnet's rule S3776, apart from five documented deviations
  (ADR-0015).
  - New `Cog` column in the table, directly after `CC`.
  - New `cognitiveComplexity` field in `.metrics/crap.json`, directly after
    `complexity`. No existing column or field changed, and the table is
    still sorted by CRAP.
- Opt-in quality gate `--cognitive-threshold [n]` (ADR-0014). When any
  reported member, after module filters, has a cognitive complexity greater
  than `n` (default 15), the full report is still written, each failing
  member is listed on stderr on a line that starts with `gate:`, and the
  exit code is 2. Without the flag, behavior and exit codes do not change.
- `docs/interpreting-scores.md`: how to read `CC`, `Cog`, `Cov%` and `CRAP`
  together, and which targets to use, for example in an agent loop.
- `docs/research/cognitive-complexity-and-crap-targets.md`: what the primary
  sources say about Cognitive Complexity and CRAP thresholds.
- ADR-0014 (cognitive complexity gate) and ADR-0015 (cognitive complexity
  rules).

### Changed

- The Claude Code skill describes the `Cog` column, the gate and exit code
  2, and now correctly explains that a non-zero exit from the coverage
  command only stops the run when no coverage report was produced.
