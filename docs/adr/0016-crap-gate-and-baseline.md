# ADR-0016: Opt-in CRAP gate and baseline ratchet (second departure from the reference tools)

## Status

Accepted

## Context

ADR-0014 added an opt-in gate on cognitive complexity and said a CRAP gate
should follow the same pattern in its own ADR. crap4clj, crap4java and
crap4go have no gate and no score-dependent exit code. Agents and CI need a
pass/fail answer on CRAP, and need to adopt it in code bases that already
contain CRAPpy members. A gate that fails on all legacy code could not be
switched on there.

Options considered:

- Gate on the CRAP score only (fails on any member above the limit).
- Gate plus a baseline: legacy members may stay as they are, but may not get
  worse, and new members must stay under the limit.
- A separate `diff` subcommand that compares two reports. Rejected for now:
  it clashes with the positional module filters (ADR-0012) and does not
  produce an exit code by itself.

## Decision

```
    --crap-threshold [n]      Fail (exit 2) if any member's CRAP score exceeds n. Default n: 30.
    --baseline <path>         With --crap-threshold: fail only on members that are new or worse than in <path>.
    --output <path>           Write the JSON report to <path> instead of .metrics/crap.json.
    --min-crap <n>            Show only members with CRAP score >= n in the table. Members without a score stay visible.
```

- `--output` changes only where the JSON report is written. `--min-crap`
  filters only the table; the JSON report and the gate always use all members.

- Same mechanics as ADR-0014: opt-in, optional value without guessing,
  strictly greater than, full report written before the gate runs, offenders
  on stderr with file and line, exit code 2. If both gates are active, all
  offenders of both are listed.
- **Missing coverage data.** A member without coverage data has no CRAP
  score. The gate skips it, the report shows `N/A` (`coverage: null` in
  JSON), and stderr ends with a count of skipped members. This keeps
  coverage exclusions honest without forcing `[ExcludeFromCodeCoverage]`
  into the code: Coverlet drops excluded members from the report, and the
  project can also exclude by file or filter in its runsettings.
- **Project without any coverage entry.** A non-test project with no entry
  in the coverage report is an error (exit code 1, not 2), so a broken
  coverage run cannot turn the gate green. The check also applies when the
  coverage report is supplied (existing or custom coverage file).
- **Baseline match.** The baseline is an earlier `.metrics/crap.json`.
  Entries are matched by identity key (ADR-0009). Overloads share a key, so
  the worst CRAP score per key is compared: the baseline worst against the
  current worst. A key whose baseline entries have no score is treated as new.
- **Baseline offender.** Per key, only the worst current entry can offend.
  It offends if its score is above the threshold and the key is new or the
  score is higher than the baseline worst. A sibling overload that is not the
  worst of its key is never reported; this is accepted.
  `--baseline` without `--crap-threshold` is a usage error (exit code 1).

## Consequences

- crap4dotnet has two gates that the reference tools do not have. Exit code 1
  stays "tool failed", exit code 2 stays "gate failed" (ADR-0014).
- The CLI surface from ADR-0012 is extended. README, help text and
  ADR-0012's option list must show both flags.
- `.metrics/crap.json` becomes an input as well as an output. It is a full
  rebuild every run, and must not be filtered (`--min-crap` filters only the
  display).
- The report needs `filePath` and `line` per entry so an agent can jump to
  an offender. The identity key does not change.
- A member that Coverlet excludes cannot be told apart from a project that
  forgot to collect coverage for part of its code. Only the count line and
  the diff of the exclusion settings show it.
