# ADR-0008: Decision points counted for cyclomatic complexity

## Status

Accepted

## Context

crap4clj counts `if`/`when` family forms, `and`/`or`, `loop`, `catch`, each
`cond`/`case`/`condp` clause, and each `some->`/`some->>` step. C# has a
different set of control-flow constructs, so an equivalent list had to be
enumerated explicitly rather than transliterated.

Constructs considered for C#: `if`/`else if`, `while`, `do-while`, `for`,
`foreach`, `switch` statement `case` labels, `switch` *expression* arms
(including pattern `when` guards and `or`/`and` patterns), `catch` clauses,
`&&`, `||`, ternary `?:`, and `??` (null-coalescing).

## Decision

Count as decision points: `if`/`else if`, `while`, `do-while`, `for`,
`foreach`, each `switch` statement `case` label, each `switch` expression
arm (including pattern `when` guards and `or`/`and` patterns), each `catch`
clause, each `&&`/`||` occurrence, and each ternary `?:`.

**Explicitly excluded: `??`** (null-coalescing) — decided not to count as a
branch for this tool's purposes, even though some other complexity tools do
count it.

## Consequences

- This list is the contract the `Crap4Dotnet.Complexity` Roslyn walker
  (ADR-0001) must implement exactly; unit tests should cover each category,
  including a case proving `??` is excluded.
- Because `??` is excluded, complexity scores may read slightly lower than
  tools that do count it (e.g. some SonarQube rules) for code that leans on
  null-coalescing chains — this is a known, intentional divergence, not a
  bug.
- Any future request to count `??` (or add/remove another construct) should
  update this ADR rather than silently changing the walker's behavior.
