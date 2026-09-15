# 07 — CLI finalization and tool packaging

**What to build:** the complete CLI surface per ADR-0012, and final tool
packaging so `dotnet tool install` works end to end, per ADR-0003/0013.

**Blocked by:** 03, 04, 05, 06

**Status:** done

- [x] `-h`/`--help` prints full usage text listing every option
- [x] All options from ADR-0012 are wired together and work in combination:
      `-p/--project` (repeatable), `-s/--solution`, `--use-existing-coverage`,
      `--coverage-path`, `--lcov`, `--coverage-command`, plus positional
      module filters
- [x] Invalid/conflicting option combinations produce a clear error message
      rather than a stack trace
- [x] `dotnet pack` produces an installable tool package with id/command
      `crap4dotnet`, targeting `net10.0`
- [x] `dotnet tool install --global --add-source <local-package-dir> crap4dotnet` (or local tool manifest equivalent) followed by running `crap4dotnet --help` works end to end
- [x] README or top-level usage documentation reflects the final CLI surface

## Comments

Rewrote `src/Crap4Dotnet.Cli/Program.cs` with full option parsing, `-h/--help`
usage text, and a `CliUsageException` path that prints a one-line `error:
...` message (plus usage) to stderr with exit code 1 instead of a stack
trace — covers unknown options, missing option values, `--coverage-path`
vs. `--lcov` conflicts, and `--use-existing-coverage` without a coverage
source. Added `tests/Crap4Dotnet.Cli.Tests` (6 tests) that invoke the built
CLI as a real subprocess.

Verified end to end: `dotnet pack` + `dotnet tool install --tool-path
<dir> --add-source <pkg-dir> crap4dotnet` + `crap4dotnet --help` via the
installed binary. Added top-level `README.md` documenting install and all
CLI examples.

Also discovered and fixed during this ticket's manual pass: a global git
`*.md` ignore (`~/.config/git/ignore`) meant every markdown file in this
repo — including this issue tracker, CLAUDE.md, and the ADRs — had never
actually been committed despite `git add -A && git commit` reporting
success. Added a `!*.md` negation to this repo's own `.gitignore` and
committed all of them for the first time alongside this ticket.

### Post-code-review fixes

Ran `/code-review` (Standards + Spec axes) against the full diff since the
first commit. Standards axis: no hard violations. Spec axis found two real
bugs and one scope-creep item, plus two ambiguous-ADR-wording deviations
that needed a real precedent check rather than a guess — resolved by
reading `unclebob/crap4clj`'s actual source (`complexity.cljc`, `cli.cljc`)
directly rather than from memory:

- **Switch-arm scoring (ADR-0008 wording was ambiguous):** `complexity.cljc`
  counts each `cond`/`case`/`condp` clause as exactly one point, never
  decomposing further. Changed `IsDecisionPoint` to drop `WhenClauseSyntax`
  and `BinaryPatternSyntax` as separate cases — a switch-expression arm is
  worth exactly 1 point regardless of a `when` guard or `or`/`and` pattern
  inside it, matching the reference tool's clause-counting precedent.
- **Catch-filter double-count (real bug):** the same `WhenClauseSyntax`
  case incorrectly also matched `catch (Ex e) when (cond)` exception
  filters, a construct ADR-0008 never lists. Fixed for free by the above
  change.
- **`--use-existing-coverage` fallback (ADR-0012 wording was ambiguous):**
  `cli.cljc` shows `--lcov` always has a default path and is never required
  explicitly; instead it errors the *other* direction — a custom coverage
  path without `--use-existing-coverage`/`--coverage-command` is rejected,
  since the default cov command would silently overwrite it. Flipped the
  CLI validation to match: `--use-existing-coverage` alone now falls back
  to newest-file discovery (`Runner.FindNewestCoberturaFile`); passing
  `--coverage-path`/`--lcov` without `--use-existing-coverage` or
  `--coverage-command` is now the rejected combination instead of being
  silently discarded.
- **Module-filter scope creep (real, unambiguous):** `Runner.MatchesFilters`
  matched project name, namespace, **and type name**; ADR-0012/ticket 05
  only specify "project/namespace-name fragment(s)". Removed the type-name
  match.

Added regression tests for all four (`CatchFilter_DoesNotAddExtraPoint...`,
updated switch-arm test, `Run_WithUseExistingCoverage_AndNoExplicitPath_
FallsBackToNewestDiscoveredCoberturaFile`, `Run_WithUseExistingCoverage_
AndNoDiscoverableFile_FailsWithClearError`, updated CLI conflicting-flags
test). Re-verified end to end via `dotnet pack` + `dotnet tool install` +
manual run against the ticket-01 fixture. Full suite: 50 tests, all green.
Also added a "Reference tools" section to `README.md` linking the three
`unclebob/crap4*` repos, since ADR reasoning sometimes needs a precedent
check rather than a guess, and no literal links existed anywhere before.
