# 04 — Lambda, anonymous method and local function nesting

**What to build:** nesting propagates through lambdas, anonymous methods and
local functions. Local functions keep their own row (ADR-0004) and start at
their declared nesting depth; the enclosing member does not include their
code. See `../spec.md` ("Local functions", deviations 1, 2 and 4).

**Blocked by:** 01

**Status:** done

- [x] Lambda body: no increment, nesting +1 (an `if` inside a lambda = +2)
- [x] Anonymous method (`delegate { }`): same as a lambda
- [x] A lambda inside a loop raises nesting again
- [x] Local function row: starts at the nesting level where it is declared,
      plus 1 (structures, lambdas and outer local functions all count)
- [x] A local function inside a local function accumulates depth
- [x] Static and non-static local functions are treated the same
- [x] The enclosing member's cognitive score excludes all code inside a local
      function
- [x] Tests through `Analyze` for the local function row and the enclosing
      member; walker tests for lambda and anonymous-method nesting
