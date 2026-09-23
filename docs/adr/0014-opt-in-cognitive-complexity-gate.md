# ADR-0014: Opt-in quality gate on cognitive complexity (intended departure from the reference tools)

## Status

Accepted

## Context

crap4dotnet is adding a cognitive complexity score (SonarSource's
specification) per report entry, alongside cyclomatic complexity, coverage
and CRAP. The scoring rules themselves are recorded separately; this ADR
covers only whether and how the tool enforces a limit on that score.

The reference tools are analysis-only. Neither crap4clj nor crap4go has a
threshold, a pass/fail gate, or an exit code that depends on scores.
crap4clj's risk bands (1–5 low, 5–30 moderate, 30+ high) are advisory text
in its README, not enforced. Until now crap4dotnet followed that precedent:
`Runner.Run` returns 0 whenever a report is produced.

A gate on cognitive complexity is wanted so the tool can fail a CI build
when a member becomes too hard to read. SonarQube's rule S3776 uses 15 as
its default per-method limit, so that value is familiar to users.

Options considered:

- No gate, keep the reference tools' analysis-only model (report the score,
  never change the exit code).
- A gate that is always active with a default threshold of 15.
- An opt-in gate, active only when a flag is given.

## Decision

This is an **intended departure** from crap4clj, crap4java and crap4go.
crap4dotnet adds an opt-in quality gate on cognitive complexity:

```
    --cognitive-threshold [n]   Fail (exit 2) if any member's cognitive complexity exceeds n. Default n: 15.
```

- **Opt-in.** Without the flag, behavior and exit codes are unchanged.
- **Optional value, no guessing.** If the argument after
  `--cognitive-threshold` is an integer, it is the threshold. If there is no
  next argument, or the next argument starts with `-` (another option), the
  threshold is 15. Any other next argument is a usage error
  ("--cognitive-threshold expects an integer"); it is never silently taken
  as a positional module filter. Module filters may still appear before the
  flag. The threshold must be a non-negative integer.
- **Comparison is strictly greater than** (score > n fails), matching S3776:
  a member scoring exactly 15 passes a threshold of 15.
- **Scope.** The gate applies to every report entry (methods, constructors,
  local functions, branching property accessors), after module filters are
  applied. It does not look at cyclomatic complexity, coverage or CRAP.
- **On failure** the full report is still produced: the table is printed and
  `.metrics/crap.json` is written as usual. Then each offending member is
  listed on stderr, and the process exits with **code 2**. Exit code 1 stays
  reserved for errors (bad arguments, missing coverage), so CI can tell
  "gate failed" apart from "tool failed".

## Consequences

- crap4dotnet is no longer purely an analysis tool when the flag is used.
  Anyone comparing it with the reference tools should know that this gate
  has no counterpart there.
- The CLI surface from ADR-0012 is extended, not replaced, as that ADR
  requires. README, help text and ADR-0012's option list must show the new
  flag.
- `ArgumentParser` needs one flag with an optional value. All existing flags
  take a required value, so this is a new parsing case and needs its own
  tests (bare flag at end, before another option, with an integer, with a
  non-integer).
- The gate is not applied to CRAP. If a CRAP gate is wanted later, it should
  follow the same pattern (opt-in flag, exit code 2) and be recorded in its
  own ADR.
