# ADR-0007: Score property accessors only when they contain branching logic

## Status

Accepted

## Context

C# properties can be trivial auto-properties (`{ get; set; }`, no body to
analyze) or can have expression-bodied or block-bodied accessors containing
arbitrary logic, including branching. crap4clj has no direct analog since
Clojure has no properties, so this required a fresh decision rather than
following reference-tool precedent.

Options considered:

- Score accessors only when they have a body containing at least one
  decision point.
- Never score properties, regardless of body content.

## Decision

Score a property accessor as its own entry only if it has a body with
branching logic (per the decision-point list in ADR-0008). Auto-property
accessors and trivial pass-through accessors are skipped entirely — there is
nothing meaningful to report for them.

## Consequences

- Avoids cluttering the report with hundreds of zero-complexity,
  fully-covered auto-property entries that would add noise without signal.
- The Roslyn walker (ADR-0001) must inspect accessor bodies specifically to
  decide whether an accessor qualifies, rather than treating all properties
  uniformly.
- A property accessor that does qualify is treated exactly like a method for
  identity (ADR-0009) and complexity counting purposes.
