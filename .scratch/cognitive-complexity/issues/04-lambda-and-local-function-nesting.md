# 04 — Lambda, anonymous method and local function nesting

**What to build:** nesting propagates through lambdas, anonymous methods and
local functions. Local functions keep their own row (ADR-0004) and start at
their declared nesting depth; the enclosing member does not include their
code. See `../spec.md` ("Local functions", deviations 1, 2 and 4).

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] Lambda body: no increment, nesting +1 (an `if` inside a lambda = +2)
- [ ] Anonymous method (`delegate { }`): same as a lambda
- [ ] A lambda inside a loop raises nesting again
- [ ] Local function row: starts at the nesting level where it is declared,
      plus 1 (structures, lambdas and outer local functions all count)
- [ ] A local function inside a local function accumulates depth
- [ ] Static and non-static local functions are treated the same
- [ ] The enclosing member's cognitive score excludes all code inside a local
      function
- [ ] Tests through `Analyze` for the local function row and the enclosing
      member; walker tests for lambda and anonymous-method nesting
