# 07: Table summary line

**What to build:** The table ends with one summary line: the number of members, the number above the CRAP limit and the number of offenders. The last two parts appear only when `--crap-threshold` is active. The table columns do not change.

**Blocked by:** 02 (CRAP gate)

**Status:** ready-for-agent

- [ ] The table ends with a summary line with the member count
- [ ] With `--crap-threshold` the line also shows the count above the limit and the offender count
- [ ] Without `--crap-threshold` those two counts are not shown
- [ ] The summary counts all members, also when `--min-crap` hides rows
- [ ] Existing table columns and rows are unchanged
