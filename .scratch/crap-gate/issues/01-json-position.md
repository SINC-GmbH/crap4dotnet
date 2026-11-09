# 01: JSON position fields

**What to build:** Every entry in `.metrics/crap.json` carries `filePath` (relative to the solution root, forward slashes) and `line` (start line of the member), so an agent can open a member directly. Overloads stay separate entries and differ by `line`. The identity key (ADR-0009) and all existing JSON fields stay as they are. No `signature` field.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] Each JSON entry has `filePath` and `line`
- [ ] `filePath` is relative to the solution root and uses forward slashes on every platform
- [ ] Two overloads with the same name appear as two entries with different `line`
- [ ] Existing JSON fields and the table output are unchanged
- [ ] Verified through the run entry point with the fixture solution
