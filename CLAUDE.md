# crap4dotnet

.NET tool inspired by Robert C. Martin's CRAP (Change Risk Anti-Pattern)
tools (crap4clj, crap4java, crap4go). Combines cyclomatic complexity with test
coverage to flag methods that are both complex and under-tested.

Full design record: `docs/design-decisions.md` (Q&A that produced this
project's decisions, with the reasoning behind each). Read it before
proposing changes to complexity counting, identity/overload handling, or
coverage parsing — several choices are deliberate and differ from the
"obvious" .NET-idiomatic choice. Each ADR gives the reasoning.

## Architecture

Four modules, split into `complexity`/`coverage`/`crap`/`core`:

- `Crap4Dotnet.Complexity` — Roslyn-based (`Microsoft.CodeAnalysis.CSharp`).
  Walks syntax trees for methods, constructors, local functions, and
  branching property accessors; counts cyclomatic complexity and, in a
  separate walker, cognitive complexity.
- `Crap4Dotnet.Coverage` — parses Cobertura XML (primary) or LCOV
  (`--lcov`) into per-line coverage, aggregated over a member's line range.
- `Crap4Dotnet.Crap` — CRAP formula (`CC² × (1-cov)³ + CC`), sorting,
  report formatting (table + JSON).
- `Crap4Dotnet.Core` — orchestration: runs `dotnet test` with coverage
  (`--collect:"XPlat Code Coverage"` under VSTest, `--coverage` under
  Microsoft.Testing.Platform per `global.json`), discovers solution/projects, joins complexity + coverage,
  writes `.metrics/crap.json`.

Packaged as a `dotnet tool` (`crap4dotnet`), targeting `net10.0`.

## Key decisions to remember (see docs/design-decisions.md for full detail)

- Identity key for report entries: `Namespace + TypeName + MethodName` —
  **no parameter-signature disambiguation**. Overloads intentionally appear
  as separate rows with the same label (ADR-0009). Do not "improve" this
  without discussing it first.
- `??` (null-coalescing) does **not** count as a decision point.
- Lambda bodies count toward their enclosing member's complexity; local
  functions get their own report entry.
- Test projects are excluded by `<PackageReference>` to a test SDK package
  (`Microsoft.NET.Test.Sdk`, `xunit`, `xunit.v3`, `NUnit`, `MSTest.TestFramework`,
  `TUnit`, `TUnit.Core`, `TUnit.Engine`) or by `<IsTestProject>true` in the
  `.csproj`, not by naming convention (ADR-0011).
- Cognitive complexity (`Cog` column) follows sonar-dotnet's S3776
  implementation where it differs from the SonarSource whitepaper; the rules
  and the five known deviations are in ADR-0015. Change the ADR together
  with the walker.
- Local functions keep their own row for cognitive complexity too: the score
  starts at the declared nesting depth + 1, and the enclosing member excludes
  the local function's code (a deviation from sonar-dotnet).
- `--cognitive-threshold [n]` is an opt-in gate (default 15, fails on
  score > n, exit code 2), see ADR-0014.
- `.metrics/crap.json` is a full rebuild every run (not differential) and
  should be committed in projects that use this tool.

## Conventions

- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/):
  `type(scope): description`, imperative mood. Details in `CONTRIBUTING.md`.
- Coding rules (test first, CRAP < 5 per function) are in `CODING_GUIDELINES.md`.
- AI-assisted contributions: see the section in `CONTRIBUTING.md`. You may
  open pull requests and issues. Do not write comments or take part in
  discussions: people do that.

## Commands

```bash
dotnet test                 # run unit + end-to-end tests
dotnet pack src/Crap4Dotnet.Cli -o nupkg # package the tool into nupkg/
dotnet tool restore         # install it from nupkg/ (never from nuget.org, see nuget.config)
dotnet tool run crap4dotnet # run the packed tool against the current solution
dotnet run --project src/Crap4Dotnet.Cli -- --crap-threshold 5 --cognitive-threshold 7 # the CI gate (job qa)
```

## Agent skills

### Issue tracker

Local markdown under `.scratch/<feature-slug>/`. See `docs/agents/issue-tracker.md`.

### Triage labels

Default vocabulary (needs-triage, needs-info, ready-for-agent, ready-for-human, wontfix), recorded as `Status:` line in `.scratch/` issues. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` + `docs/adr/` at repo root. See `docs/agents/domain.md`.
