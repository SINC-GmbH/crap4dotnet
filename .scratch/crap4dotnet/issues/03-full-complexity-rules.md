# 03 — Full complexity rule set

**What to build:** complete the `Crap4Dotnet.Complexity` decision-point
rules and member scope per ADR-0004, 0007, 0008, 0009, 0010, so that
complexity scoring is correct for real-world C# rather than just the
`if`-only case from the walking skeleton.

**Blocked by:** 02

**Status:** done

- [x] Complexity counts: `if`/`else if`, `while`, `do-while`, `for`,
      `foreach`, `switch` statement case labels, `switch` expression arms
      (including pattern `when` guards and `or`/`and` patterns), `catch`
      clauses, `&&`, `||`, ternary `?:`
- [x] `??` (null-coalescing) is explicitly excluded — a test proves a method
      using `??` does not get an inflated score
- [x] Constructors and local functions are scored as independent entries
- [x] Property accessors with a body containing a decision point are scored
      like methods; trivial auto-property accessors are skipped entirely
- [x] A lambda's internal branches count toward its enclosing member's
      complexity; the lambda itself does not get its own report entry
- [x] Overloaded methods each produce their own independent entry (correct
      complexity and coverage per overload), identified by
      `Namespace + TypeName + MethodName` with no signature disambiguation —
      both overloads in the ticket-01 fixture appear as separate rows
      sharing the same label
- [x] Unit tests cover each decision-point category individually, the `??`
      exclusion, the lambda-vs-local-function distinction, the auto-property
      vs. branching-accessor distinction, and the overload case

## Comments

Implemented in `src/Crap4Dotnet.Complexity/ComplexityAnalyzer.cs`. Key
mechanism: a `DescendantsWithinScope` walk stops descending at nested
`LocalFunctionStatementSyntax` boundaries so a local function's decision
points are attributed only to its own entry, never double-counted into the
enclosing member; lambdas are not a boundary, so their branches count
toward the enclosing member per ADR-0010. 18 unit tests added, one per
decision-point category plus the `??` exclusion, lambda-vs-local-function,
auto-property-vs-branching-accessor, and overload cases. Full suite (29
tests across all four modules) still green.
