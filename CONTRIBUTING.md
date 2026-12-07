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

### Checks in a pull request

Two jobs run next to `build`:

- `qa` runs the tool on its own solution. A member with a CRAP score above 5
  or a cognitive complexity above 7 fails the job (a score of exactly 5.0
  passes). Run the same check locally:

  ```bash
  dotnet run --project src/Crap4Dotnet.Cli -- --crap-threshold 5 --cognitive-threshold 7
  ```

  The report and `.metrics/crap.json` are attached to the run as the
  artifact `qa-report`.
  After the check, the step `Mutation Tests` runs Stryker.NET once per
  source project and attaches the HTML reports as the artifact `mutation`.
  It fails the job when Stryker.NET fails or the mutation score of one
  project is below 70 (`--break-at 70`). `build` and `publish` wait for `qa`. To run it locally, install
  `dotnet-stryker` (`dotnet tool install --global dotnet-stryker --version 5.1.0`)
  and run `dotnet stryker --test-runner mtp --project Crap4Dotnet.Crap.csproj --break-at 70 --threshold-low 70` in
  `tests/Crap4Dotnet.Crap.Tests` (use the matching names for other projects).

`nuget.config` makes sure that the tool (package ID `SincGmbH.Crap4Dotnet`) is
restored only from the local `nupkg/` folder.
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

- **Follow [CODING_GUIDELINES.md](CODING_GUIDELINES.md).** It covers
  test-first work and the CRAP score limit.
- **Update `CHANGELOG.md`.** Add your change under an `Unreleased` heading,
  in the [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) format.
  The project uses [Semantic Versioning](https://semver.org/).
- **Write commit messages in the
  [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/)
  format**: `type(scope): description`, with the description in the
  imperative mood. Use `feat`, `fix`, `docs`, `test`, `refactor`, `perf`,
  `build`, `ci` or `chore` as the type. Mark a breaking change with `!`
  after the type or scope. For example:
  `feat(complexity): add recursion increment to cognitive complexity`.

## Architecture Decision Records (ADRs)

Design decisions are recorded in `docs/adr/`. The
[ADR index](docs/adr/README.md) lists them all.

Read the ADRs that touch your area before you change it.

Several decisions are deliberate and differ from the most idiomatic .NET
choice. For example, overloads appear as separate rows with the same label
(ADR-0009), and `??` does not count as a decision point (ADR-0008). Do not
"fix" these without discussion.

### When to write an ADR

Write a new ADR when your change:

- changes how a score is calculated,
- changes the CLI surface or an exit code, or
- reverses or replaces an existing ADR.

If your change contradicts an existing ADR, say so in the pull request, and
either update the ADR or add a new one that supersedes it. Change the ADR
in the same pull request as the code. For example, ADR-0015 and the
cognitive complexity walker must always match.

### ADR format

Name the file `docs/adr/NNNN-short-title.md`, with the next free number, and
add its line to the [ADR index](docs/adr/README.md).
Use these four sections:

```markdown
# ADR-NNNN: Title

## Status

Proposed

## Context

What problem this solves, and which options were considered.

## Decision

What was decided.

## Consequences

What follows from the decision, good and bad.
```

A new ADR has the status `Proposed` while its pull request is open. When
the review accepts it, a reviewer comments on the pull request and asks you
to change the status to `Accepted`.

## Specs and issues

Larger features are planned as markdown files under
`.scratch/<feature-slug>/`: a `spec.md` plus one file per ticket in
`issues/`. See `docs/agents/issue-tracker.md` for the conventions.

## Pull requests

- Fork the repository, create a branch from `main` in your fork, and open
  the pull request against `main`.
- Keep a pull request to one topic.
- Code owners (see `.github/CODEOWNERS`) are asked for review
  automatically.

## AI-assisted contributions

You may use AI tools. The rules in this file and in
[CODING_GUIDELINES.md](CODING_GUIDELINES.md) apply to AI-written code in the
same way.

- **A person owns the pull request.** An agent may open a pull request or an
  issue, but the person who started it is the author. The author must
  understand the change and be able to explain it in review.
- **Discussions are for people.** Review comments, replies and discussions
  must come from a person, not from an agent.
- **Say that you used AI.** Name the tool in the pull request description.
- **Check the result.** Run the tests and the CRAP report yourself. Check that
  every claim in the pull request description is true against the code.
- **Do not paste code of unknown origin.** You must be able to license your
  contribution under the [MIT license](LICENSE). Do not copy code from other
  CRAP tools such as crap4clj, crap4java or crap4go: they have no open-source
  license.
- **Add your specification to the pull request.** When you plan with an
  agent, for example with `/mattpocock-skills:to-spec`, the result (a
  `spec.md` or `plan.md`) belongs in the pull request. Put it under
  `.scratch/<feature-slug>/` (see [Specs and issues](#specs-and-issues)).
- **Add ADRs, with the status `Proposed`.** An ADR in your pull request is
  welcome. If the review accepts it, probably after a discussion in the
  comments, a reviewer asks you to change its status to `Accepted` (see
  [ADR format](#adr-format)).
- **Agents read `CLAUDE.md`.** It points to this section and does not repeat
  it.

## Code of conduct

Everyone who takes part in this project must follow the
[Code of Conduct](CODE_OF_CONDUCT.md).
