# Changelog

All notable changes to crap4dotnet are recorded in this file. The format
follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the
project uses [Semantic Versioning](https://semver.org/).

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
