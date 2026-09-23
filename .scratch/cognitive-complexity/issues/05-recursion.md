# 05 — Recursion

**What to build:** a member that calls itself gets +1 once, found from the
syntax tree only. See `../spec.md` ("Scoring rules", recursion detection,
deviation 3).

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] Self-call = plain `Name(...)` or `this.Name(...)` with the member's
      name and the same number of arguments
- [ ] +1 once per member, no matter how many self-calls
- [ ] A self-call inside a lambda counts for the enclosing member
- [ ] A local function calling itself gets +1 in its own row
- [ ] Tests: direct self-call +1; several self-calls +1; `this.Name(...)` +1;
      same name with a different argument count 0; call on another object 0;
      self-call in a lambda +1; local function self-call +1 in its row;
      constructor `: this(...)` initializer 0
- [ ] Indirect recursion is not detected (test documents it as 0)
