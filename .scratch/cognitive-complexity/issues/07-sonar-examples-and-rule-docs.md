# 07 — Sonar examples and rule docs

**What to build:** the full rule set is checked against SonarSource's
published examples and written down as the contract for future changes.

**Blocked by:** 02, 03, 04, 05

**Status:** ready-for-agent

- [ ] Test: `getWords` (switch with four cases) ported to C# = 1
- [ ] Test: `sumOfPrimes` ported to C# with `goto` (C# has no labelled
      `continue`) = 10; a comment explains why it is not the whitepaper's 7
      (sonar-dotnet adds nesting to `goto`)
- [ ] ADR-0015 "Cognitive complexity rules": sonar-dotnet as the reference
      when it differs from the whitepaper; all increment kinds; the C# 8+
      conventions (switch expression, patterns, `when`); recursion
      detection; the local-function convention; the five deviations from
      sonar-dotnet listed in the spec
- [ ] README: "Cognitive complexity" section with the rules in short and the
      C# 8+ convention; table example shows the `Cog` column
- [ ] CLAUDE.md "Key decisions": short entries for the cognitive rules
      reference and the local-function convention
