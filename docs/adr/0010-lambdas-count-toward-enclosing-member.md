# ADR-0010: Lambda branches count toward the enclosing member, not their own entry

## Status

Accepted

## Context

C# lambdas and anonymous delegates (`x => x.Foo()`, LINQ predicates,
`Action`/`Func` bodies) are inline, unnamed units of logic that can contain
their own branching. None of the reference languages have a directly
equivalent ubiquitous inline-function construct in the same way — Clojure's
`and`/`or`/`cond` are still same-form counting rather than a separate
closure-creation construct, and Java/Go don't lean on inline lambdas nearly
as heavily as idiomatic C#/LINQ code does. This required a fresh decision.

Options considered:

- Lambda branches count toward the complexity of whichever named member
  (method, constructor, local function) encloses them — treated like any
  other nested control flow (e.g. an `if` inside a `foreach`).
- Lambdas are scored as independent report entries, similar to local
  functions (ADR-0004).

## Decision

A lambda's internal branches count toward its **enclosing member's**
complexity. Lambdas do not get independent report entries. Local functions,
by contrast, do get their own entry (ADR-0004) — the distinction is that a
local function is named and independently identifiable, while a lambda is
anonymous and exists only within its enclosing member's body.

## Consequences

- Idiomatic LINQ-heavy methods will show higher complexity scores than a
  naive statement-count might suggest, correctly reflecting that a method
  with several branching lambdas is doing more decision-making than its
  surface line count implies.
- The Roslyn walker (ADR-0001) must recurse into lambda bodies as part of
  counting the enclosing member's decision points, but must not create a
  separate report entry when it encounters a
  `LambdaExpressionSyntax`/`AnonymousMethodExpressionSyntax`, unlike its
  handling of `LocalFunctionStatementSyntax`.
- If a lambda is later refactored into a local function to reduce a
  method's reported CRAP score, its complexity moves from "counted toward
  the enclosing method" to "its own report entry" — this is expected and
  consistent with the scope decision in ADR-0004.
