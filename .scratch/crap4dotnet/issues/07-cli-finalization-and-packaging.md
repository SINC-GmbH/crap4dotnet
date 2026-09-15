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
