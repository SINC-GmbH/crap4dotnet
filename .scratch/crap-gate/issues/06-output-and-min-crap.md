# 06: Report path and display options

**What to build:** `--output <path>` replaces the report file path; without it the report stays at `.metrics/crap.json`. `--min-crap <n>` hides entries with a CRAP score below n in the printed table only. The report file and all gates always see every entry, so a baseline stays complete.

**Blocked by:** None (can start immediately)

**Status:** done

- [x] Without `--output` the report is written to `.metrics/crap.json` as before
- [x] With `--output <path>` the report is written to that path and the default file is not written
- [x] `--min-crap <n>` removes entries below n from the table
- [x] The written report contains all entries regardless of `--min-crap`
- [x] Gates give the same result with and without `--min-crap`
- [x] Entries without a CRAP score are not hidden by `--min-crap`
- [x] Parser cases for both options are covered
