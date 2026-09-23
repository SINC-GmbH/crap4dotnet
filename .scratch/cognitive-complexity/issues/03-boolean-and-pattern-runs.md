# 03 — Boolean and pattern runs

**What to build:** boolean conditions are scored by runs of the same
operator, not per operator, as in sonar-dotnet. See `../spec.md`
("Scoring rules", fundamental increments).

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] +1 for a `&&` / `||` node whose left operand (parentheses removed) is
      not the same operator; a same-kind right operand is ignored
- [ ] `!` and parentheses start a new run
- [ ] `and` / `or` patterns follow the same rule, counted separately from
      boolean operators
- [ ] Tests: single `&&` = 1; long single-operator run = 1; mixed operators
- [ ] Tests (sonar-dotnet cases, written as our own data):
      `a && b && c || d || e && f` = 4; `a && !(b && c) && d` = 2;
      `d || a && (!b || !c)` = 3; `(x is 1 or 2) || (y is 3 or 5)` = 3;
      `o is not string` = 0
- [ ] Runs inside a `when` guard are counted; the guard itself adds 0
