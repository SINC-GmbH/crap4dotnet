# 06 — Cognitive complexity gate

**What to build:** `--cognitive-threshold [n]` turns crap4dotnet into a
quality gate on cognitive complexity, as decided in ADR-0014 (an intended
departure from the reference tools). Without the flag nothing changes.

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] Parser: an integer after the flag is the threshold; no next argument,
      or a next argument starting with `-`, means 15
- [ ] Parser: any other next argument is a usage error "--cognitive-threshold
      expects an integer"; never taken as a module filter
- [ ] Parser: a negative integer is a usage error
- [ ] Module filters before the flag still work
- [ ] `RunOptions` carries the threshold (null = gate off)
- [ ] Runner: after the table and JSON file are written, each entry with a
      score greater than the threshold is listed on stderr (identity, score,
      threshold, file and line range), and the exit code is 2
- [ ] A score equal to the threshold passes
- [ ] The gate checks every reported row after module filters
- [ ] Exit code 1 stays for errors; without the flag exit codes are unchanged
- [ ] `ArgumentParserTests`: bare flag at end, before another option, with
      an integer, with a non-integer, negative, with module filters before it
- [ ] Runner fixture tests: no flag → 0; high threshold → 0; low threshold →
      2 with offenders on stderr, and the JSON file is still written
- [ ] Help text, ADR-0012 option list and a README section on the gate and
      exit codes are updated; CLI test checks the help text lists the flag
