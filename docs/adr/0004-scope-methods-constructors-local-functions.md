# ADR-0004: Score methods, constructors, and local functions; not lambdas

## Status

Accepted

## Context

crap4clj scores every `defn`/`defn-` — Clojure's only unit of named,
independently-defined function. C# has several kinds of executable member:
regular methods, constructors, local functions (nested, named), and
anonymous lambdas/delegates (inline, unnamed).

Options considered:

- Methods only — simplest scope, ignore constructors and local functions.
- Methods + constructors + local functions — broader scope covering every
  named unit of branching logic.

Lambdas were considered separately: see ADR-0010 for why they are excluded
from independent scoring regardless of which option was chosen here.

## Decision

Score methods, constructors, and local functions as independent report
entries. Lambdas do not get their own entry (ADR-0010).

## Consequences

- Constructors with non-trivial branching logic (e.g. validation) are
  visible in the report, matching the intent of CRAP — any named,
  independently-invokable unit of logic is a candidate for being both
  complex and under-tested.
- Local functions are treated like any other named function, consistent
  with how a nested `defn`-equivalent would be scored if Clojure had one.
- The Roslyn walker (ADR-0001) must specifically look for
  `MethodDeclarationSyntax`, `ConstructorDeclarationSyntax`, and
  `LocalFunctionStatementSyntax`, plus branching property accessors
  (ADR-0007).
