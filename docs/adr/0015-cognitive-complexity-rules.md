# ADR-0015: Cognitive complexity rules (sonar-dotnet S3776 as the reference)

## Status

Accepted

## Context

crap4dotnet reports a cognitive complexity score per report entry, next to
cyclomatic complexity, coverage and CRAP (`Cog` column, `cognitiveComplexity`
JSON field). Cognitive complexity comes from SonarSource (rule S3776). Two
sources describe it: the SonarSource whitepaper (v1.7, 2023-08-29) and
sonar-dotnet's C# implementation (`CSharpCognitiveComplexityMetric`,
`CognitiveComplexityBase`). They differ in some details, for example for
`goto`. Users compare crap4dotnet's numbers with what SonarQube shows, so the
numbers must match SonarQube wherever possible.

The reference tools (crap4clj, crap4java, crap4go) have no cognitive
complexity, so there is no precedent from them. The gate that uses this score
is recorded separately in ADR-0014.

## Decision

**sonar-dotnet's C# implementation decides** whenever it differs from the
whitepaper. The facts below were checked against sonar-dotnet master at
commit `b50f5c6`. The score is computed from the syntax tree only, as for
cyclomatic complexity (ADR-0001). The cognitive walker is separate from the
cyclomatic scoring, because the rules differ.

### Increments

- **Structural** (+1 plus the current nesting level; the nesting level goes
  up for the whole node, including its condition): `if` (not the `if` of an
  `else if`), ternary `?:`, `switch` statement, switch expression, `for`,
  `foreach`, `while`, `do`/`while`, `catch`.
- **Structural without nesting increase** (+1 plus the current nesting
  level): `goto`, `goto case`, `goto default`. The whitepaper gives a flat
  +1; sonar-dotnet adds the nesting level.
- **Hybrid** (flat +1, no nesting penalty): `else`, `else if`. The body of an
  `else if` is at the same nesting level as the body of the first `if`. An
  `if` inside an `else { }` block is a normal nested `if`.
- **Fundamental** (flat +1):
  - Each run of the same boolean operator: a `&&` / `||` node adds 1 when its
    left operand (parentheses removed) is not the same operator. A same-kind
    right operand (`a && (b && c)`) continues the run. `!` and parentheses
    around a different operator start a new run. Examples:
    `a && !(b && c) && d` = 2; `d || a && (!b || !c)` = 3;
    `if (a && b && c || d || e && f)` = 4 (1 for the `if`, 3 for the runs).
  - The same rule for `and` / `or` patterns, counted separately from boolean
    operators: `(x is 1 or 2) || (y is 3 or 5)` = 3.
  - Recursion: +1 once per member, no matter how many self-calls it has.
- **Nesting increase without increment**: lambdas and anonymous methods (for
  the enclosing member), local functions (for the local function's own row).
- **Zero**: `when` guards (on case labels, switch-expression arms and catch
  filters; operator runs inside the guard still count), `is` patterns, `not`
  patterns, `??`, `??=`, `?.`, `?[]`, `break`, `continue`, `return`,
  `throw`, `finally`, and the cases of a switch statement or the arms of a
  switch expression themselves.

### C# 8+ conventions

- A switch expression is scored like a switch statement: +1 plus nesting
  once, no matter how many arms it has.
- `when` guards add nothing by themselves.
- `is`, `not` and property patterns add nothing; `and` / `or` patterns are
  scored like `&&` / `||`.
- `??`, `??=`, `?.` and `?[]` add nothing (the same position as ADR-0008 for
  cyclomatic complexity).

### Recursion detection

A call is a self-call when it is a plain `Name(...)` or `this.Name(...)` call
with the member's name and the same number of arguments as the member has
parameters. Members without a parameter list (property accessors) never
match. Indirect recursion is not detected, and neither is a generic
self-call such as `Name<T>(...)`, as only a plain identifier is matched. A
constructor's `: this(...)` initializer is not recursion.

### Local functions

ADR-0004 stays unchanged: a local function keeps its own row.

- A local function's row starts at the nesting level at which it is
  declared, plus 1. Nesting from enclosing structures, lambdas and outer
  local functions all counts. Static and non-static local functions are
  treated the same.
- The enclosing member's score does not include anything inside the local
  function, the same scope boundary as for cyclomatic complexity
  (ADR-0010).

### Deviations from sonar-dotnet

1. **Non-static local functions**: sonar-dotnet counts them inside the
   enclosing method; crap4dotnet gives them only their own row (with the
   declared nesting depth). So a method with a local function can show a
   lower score than in SonarQube.
2. **Static local functions**: sonar-dotnet starts them at nesting 1;
   crap4dotnet starts them at the declared depth plus 1, the same as
   non-static ones.
3. **Recursion**: `this.Name(...)` calls and local functions that call
   themselves are also found.
4. **Anonymous methods** (`delegate { }`) raise nesting like lambdas;
   sonar-dotnet does not.
5. **No separate threshold for properties**: sonar-dotnet has a property
   threshold of 3, which in practice is not applied. crap4dotnet reports the
   score for every row and the gate (ADR-0014) uses one threshold for all.

## Consequences

- This ADR is the contract the cognitive walker must implement. Unit tests
  cover each rule, and the whitepaper examples `getWords` (= 1) and
  `sumOfPrimes` are ported to C#. C# has no labelled `continue`, so the
  `sumOfPrimes` port uses `goto`; under the sonar-dotnet `goto` rule it
  scores 10, not the whitepaper's 7.
- Scores can differ from SonarQube only for the five deviations above. A
  reported difference outside that list is a bug.
- Any change to these rules should update this ADR, not only the walker.
