# 03: Missing coverage in the gate

**What to build:** A member without coverage data has no CRAP score. The CRAP gate skips it. It stays in the table as `N/A` and in the JSON as `coverage: null`. At the end of the run stderr shows how many members the gate skipped. The existing per-member warning stays. This lets projects exclude code through Coverlet settings (file or filter) without an attribute in the code.

**Blocked by:** 02 (CRAP gate)

**Status:** ready-for-agent

- [ ] A member without coverage data is never an offender of the CRAP gate
- [ ] Such a member shows `N/A` in the table and `coverage: null` in JSON
- [ ] stderr ends with the count of skipped members when the CRAP gate is active and the count is above zero
- [ ] The count line does not appear when the gate is off
- [ ] Verified through the run entry point with a Cobertura file that lacks the member
