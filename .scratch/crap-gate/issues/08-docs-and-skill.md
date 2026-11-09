# 08: Docs, ADR-0012 and skill

**What to build:** The documentation matches the tool: README and help text show `--crap-threshold`, `--baseline`, `--output` and `--min-crap` with their exit codes. ADR-0012's option list shows the new flags. The `crap4dotnet` skill description tells agents about the gate and the baseline. The documentation explains how to exclude code from coverage through Coverlet settings, after checking whether `dotnet test` loads a `.runsettings` file by itself; if it does not, it says how to pass one (for example through `--coverage-command`).

**Blocked by:** 01, 02, 03, 04, 05, 06, 07

**Status:** ready-for-agent

- [ ] README and help text list all four new flags and the exit codes (1 tool error, 2 gate failed)
- [ ] ADR-0012's option list includes the new flags
- [ ] The `crap4dotnet` skill description mentions the CRAP gate and the baseline
- [ ] The `.runsettings` behavior is checked and the exclusion guidance in the docs matches the result
- [ ] The CHANGELOG has an entry for the new options
