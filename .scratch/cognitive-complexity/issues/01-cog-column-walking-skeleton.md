# 01 — Cog column walking skeleton

**What to build:** every reported member gets a cognitive complexity score,
shown as a new `Cog` column after `CC` in the table and as a new
`cognitiveComplexity` field after `complexity` in `.metrics/crap.json`. This
ticket brings in the separate cognitive walker (a `CSharpSyntaxWalker` with a
mutable nesting counter) with the structural loop rules only, so the full
path from source to report works. See `../spec.md`.

**Blocked by:** None (can start immediately)

**Status:** done

- [x] New internal `CognitiveComplexityWalker` in `Crap4Dotnet.Complexity`,
      separate from the cyclomatic scoring; computes the score for one member
      node given its name and starting nesting level
- [x] Walker uses the same scope boundary as the cyclomatic walk: goes into
      lambdas, does not go into nested local functions
- [x] Rules in this ticket: `if` (no `else` handling yet), `for`, `foreach`,
      `while`, `do` — each +1 plus current nesting, nesting goes up for the
      body
- [x] `Crap4Dotnet.Complexity` exposes internals to its test project (same
      pattern as `Crap4Dotnet.Core`)
- [x] `ScoreableMember` gets `CognitiveComplexityScore`; `CrapEntry` gets
      `CognitiveComplexity`; `Runner` passes it through
- [x] Row set is unchanged (ADR-0004, ADR-0007): property accessors are still
      reported only when CC > 1
- [x] Table: `Cog` column after `CC`, 4 wide, right-aligned; sort stays by CRAP
- [x] JSON: `cognitiveComplexity` after `complexity`; no existing field
      renamed, removed or re-typed
- [x] Walker tests: trivial member = 0; flat sequence of loops vs the same
      loops nested (difference comes only from nesting)
- [x] `Analyze` test: every member kind carries a cognitive score
- [x] `ReportFormatter` and `Runner` fixture tests updated for column and field
