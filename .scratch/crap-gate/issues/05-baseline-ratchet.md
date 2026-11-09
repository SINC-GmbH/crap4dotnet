# 05: Baseline ratchet

**What to build:** `--baseline <path>` compares the run with an earlier `.metrics/crap.json` (ADR-0016). It works only together with `--crap-threshold`. An entry is an offender when it is new or has a higher score than in the baseline, and its score is above the threshold. Entries are matched by identity key; for keys with several overloads the worst CRAP score per key is compared. Legacy members above the limit may stay as they are, but may not get worse.

**Blocked by:** 02 (CRAP gate), 03 (missing coverage in the gate)

**Status:** done

- [x] `--baseline` without `--crap-threshold` is a usage error (exit code 1)
- [x] A missing, unreadable or invalid baseline file ends the run with exit code 1 and a clear message
- [x] New member above the limit is an offender; new member at or under the limit passes
- [x] Existing member above the limit with a higher score is an offender
- [x] Existing member above the limit with an equal or lower score passes
- [x] Existing member that rose but stays at or under the limit passes
- [x] Members removed since the baseline are ignored
- [x] Entries without a CRAP score on either side are ignored
- [x] Overloads sharing a key are compared by their worst score
- [x] Offenders are named on stderr with file and line, exit code 2
