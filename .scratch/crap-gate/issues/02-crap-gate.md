# 02: CRAP gate

**What to build:** An opt-in `--crap-threshold [n]` gate (ADR-0016, same pattern as ADR-0014). Without the flag nothing changes. With it, the run fails with exit code 2 when any member's CRAP score is strictly greater than n (default 30). The full report is written first. Each offender is listed on stderr with identity, score, limit, file and line. When the cognitive gate is active too, offenders of both gates are listed before the exit code is decided.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] No gate flag: exit code and output are unchanged
- [ ] Bare flag at the end or before another option uses 30
- [ ] Flag with an integer uses it; a non-integer next argument is a usage error (exit code 1); a negative value is rejected
- [ ] A member scoring exactly the threshold passes; above it fails with exit code 2
- [ ] Report table and `crap.json` are written before the gate runs
- [ ] Each offender line on stderr names the member, score, limit, file and line
- [ ] With both gates active, all offenders of both are reported and the exit code is 2
- [ ] Parser cases and run-level cases are covered through the two agreed seams
