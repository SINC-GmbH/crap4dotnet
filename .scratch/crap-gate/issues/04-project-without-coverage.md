# 04: Project without coverage is an error

**What to build:** When a non-test project has no entry at all in the coverage report, the run stops with exit code 1 and a clear message naming the project. This keeps a broken coverage run (missing tests, collector failure) from passing the gate unnoticed. Test projects are not checked (ADR-0011).

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] A non-test project with zero coverage entries ends the run with exit code 1
- [ ] The message names the project and says that no coverage data was found for it
- [ ] A project with coverage for at least one file does not trigger the error
- [ ] Test projects never trigger the error
- [ ] Verified through the run entry point with a fake test command runner and a hand-written Cobertura file
