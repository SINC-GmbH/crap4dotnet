# Contributing to crap4dotnet

## Prerequisites

- .NET 10 SDK (the tool targets `net10.0`).

## Build and test

```bash
dotnet build                # build all projects
dotnet test                 # run unit + end-to-end tests
dotnet pack src/Crap4Dotnet.Cli -o nupkg # package the tool into nupkg/
dotnet tool restore         # install the packed tool (see .config/dotnet-tools.json)
dotnet tool run crap4dotnet # run the packed tool against the current solution
```

All tests must pass before you open a pull request.

`nuget.config` makes sure that the tool is restored only from the local
`nupkg/` folder. An unrelated package with the same ID is on nuget.org.
When you bump `<Version>` in `src/Crap4Dotnet.Cli/Crap4Dotnet.Cli.csproj`,
also update the version in `.config/dotnet-tools.json`.

## Code layout

The code is split into four modules, plus the CLI entry point. Each module
has a test project under `tests/` with the same name and a `.Tests` suffix.

| Project                   | Job                                                        |
| ------------------------- | ---------------------------------------------------------- |
| `Crap4Dotnet.Complexity`  | Roslyn walkers for cyclomatic and cognitive complexity.    |
| `Crap4Dotnet.Coverage`    | Cobertura (primary) and LCOV parsing.                      |
| `Crap4Dotnet.Crap`        | CRAP formula, sorting, table and JSON output.              |
| `Crap4Dotnet.Core`        | Runs `dotnet test`, discovers projects, joins the results. |
| `Crap4Dotnet.Cli`         | Command-line parsing and exit codes.                       |

Test inputs (sample source files and coverage reports) are in
`tests/fixtures/`.

## Rules for changes

- **Write a test first.** A bug fix starts with a test that shows the bug.
  A new scoring rule starts with a test that pins the expected score.
- **Keep every function below a CRAP score of 5.** Run the tool against its
  own solution before you open a pull request:

  ```bash
  dotnet run --project src/Crap4Dotnet.Cli --
  ```

  This runs the tests with coverage, prints the report sorted worst-first,
  and writes `.metrics/crap.json`.

  If your change pushes a function to 5 or above, split it or add tests.
- **Update `CHANGELOG.md`.** Add your change under an `Unreleased` heading,
  in the [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) format.
  The project uses [Semantic Versioning](https://semver.org/).
- **Write commit messages in the imperative mood**, for example
  "Add recursion increment to cognitive complexity".

## Architecture Decision Records (ADRs)

Design decisions are recorded in `docs/adr/`. The full question-and-answer
record behind them is in `docs/design-decisions.md`.

Read the ADRs that touch your area before you change it. This is most
important for:

- complexity counting (ADR-0008, ADR-0010, ADR-0015),
- how report entries are identified and how overloads are shown (ADR-0009),
- coverage parsing (ADR-0002),
- test-project exclusion (ADR-0011).

Several decisions deliberately follow the reference tools (crap4clj,
crap4java, crap4go) instead of the most idiomatic .NET choice. For example,
overloads appear as separate rows with the same label, and `??` does not
count as a decision point. Do not "fix" these without discussion.

### When to write an ADR

Write a new ADR when your change:

- changes how a score is calculated,
- changes the CLI surface or an exit code,
- departs from the behavior of the reference tools, or
- reverses or replaces an existing ADR.

If your change contradicts an existing ADR, say so in the pull request, and
either update the ADR or add a new one that supersedes it. Change the ADR
in the same pull request as the code. For example, ADR-0015 and the
cognitive complexity walker must always match.

### ADR format

Name the file `docs/adr/NNNN-short-title.md`, with the next free number.
Use these four sections:

```markdown
# ADR-NNNN: Title

## Status

Accepted

## Context

What problem this solves, and which options were considered.

## Decision

What was decided.

## Consequences

What follows from the decision, good and bad.
```

## Specs and issues

Larger features are planned as markdown files under
`.scratch/<feature-slug>/`: a `spec.md` plus one file per ticket in
`issues/`. See `docs/agents/issue-tracker.md` for the conventions.

## Pull requests

- Branch from `main` and open the pull request against `main`.
- Keep a pull request to one topic.
- Code owners (see `.github/CODEOWNERS`) are asked for review
  automatically.
