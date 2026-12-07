# ADR-0012: CLI surface modeled on crap4clj's option set

## Status

Accepted

## Context

crap4clj's CLI (`cli.cljc`) supports `-h/--help`, `-s/--source-root`
(repeatable), `--lcov`, `--use-existing-coverage`, `--coverage-command`, and
positional module-name-fragment filters. crap4dotnet needs an equivalent
surface adapted to solution/project-based analysis (ADR-0006) rather than
source-root-based analysis, plus the Cobertura/LCOV duality from ADR-0002.

## Decision

```
crap4dotnet [module-filter ...]

  -h, --help
  -p, --project <path>          Path to a .csproj. May be repeated.
  -s, --solution <path>         Path to a .sln or .slnx. Default: discover one in cwd.
      --use-existing-coverage   Skip running `dotnet test`; use existing coverage file.
      --coverage-path <path>    Cobertura XML (or --lcov) to read. Default: all **/TestResults/**/coverage.cobertura.xml, merged.
      --lcov <path>             Read LCOV instead of Cobertura.
      --coverage-command <cmd>  Custom command to run instead of `dotnet test --collect:"XPlat Code Coverage"`.
      --cognitive-threshold [n] Fail (exit 2) if any member's cognitive complexity exceeds n. Default n: 15.
      --crap-threshold [n]      Fail (exit 2) if any member's CRAP score exceeds n. Default n: 30.
      --baseline <path>         With --crap-threshold: fail only on members that are new or worse than in <path>.
      --output <path>           Write the report to <path>. Default: .metrics/crap.json.
      --min-crap <n>            Hide entries with a CRAP score below n in the table only (report file and gates see all entries).

module-filter   optional project/namespace-name fragment(s) to restrict analysis
```

## Consequences

- Directly traceable to crap4clj's own option set, easing understanding for
  anyone familiar with the reference tool: `--source-root` → `--project`/
  `--solution`, `--lcov`/`--use-existing-coverage`/`--coverage-command`
  carried over unchanged in spirit.
- `--project` and `--solution` both exist and can coexist with positional
  module filters, per the decision in ADR-0006 to support solution-wide
  analysis with optional narrowing.
- Any new coverage format or analysis-scope option added later should extend
  this surface rather than replace it, to preserve the crap4clj-compatible
  mental model.
- `--cognitive-threshold` was added later by ADR-0014. It has no counterpart
  in crap4clj; it is an intended departure (an opt-in quality gate).
- `--crap-threshold` and `--baseline` were added later by ADR-0016, and
  `--output` and `--min-crap` with them. None has a counterpart in crap4clj.
- `--solution` accepts the XML solution format `.slnx` as well (ADR-0006).
- The default command that `--coverage-command` replaces is described in ADR-0005; the help output is the current text.
- `--coverage-path` may be repeated and accepts a directory, which is
  searched for `*.cobertura.xml`. All reports found are merged.
- `--exclude <glob>` (repeatable) was added by ADR-0019.

## Amendment: `--coverage-settings`

`--coverage-settings <path>` names a Microsoft.CodeCoverage settings file
(ADR-0020). It is passed to the default Microsoft.Testing.Platform run, and
members the coverage report then omits are left out instead of shown as N/A.
