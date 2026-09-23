# 02 — Branching and flow rules

**What to build:** cognitive scores are correct for branching and jump
constructs, following sonar-dotnet's S3776 rules as recorded in
`../spec.md` ("Scoring rules").

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] `else` = flat +1; `else if` = flat +1 with no nesting penalty, and its
      body is at the same nesting level as the first `if`'s body
- [ ] An `if` inside an `else { }` block is scored as a normal nested `if`
      (test contrasts it with the `else if` chain)
- [ ] Top-level chain: if +1, else if +1, else +1; nested chain: if +2,
      else if +1, else +1
- [ ] Ternary `?:`: +1 plus nesting, nesting goes up for its operands
- [ ] `switch` statement and switch expression: +1 plus nesting once; number
      of cases / arms makes no difference; nesting goes up inside
- [ ] `catch`: +1 plus nesting; a catch filter adds 0
- [ ] `goto`, `goto case`, `goto default`: +1 plus nesting, no nesting increase
- [ ] Zero: `when` guards (case labels, switch-expression arms, catch
      filters), `is` patterns, `not` patterns, `??`, `??=`, `?.`, `?[]`,
      `break`, `continue`, `return`, `throw`
- [ ] Walker tests cover each item above at top level and nested
