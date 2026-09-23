# 08 — Dogfood and skill update

**What to build:** crap4dotnet still passes its own measure after the
change, and the project's Claude Code skill explains the new output.

**Blocked by:** 06, 07

**Status:** ready-for-agent

- [ ] Run crap4dotnet on this repo: every function has CRAP < 5 (the
      standard from the earlier refactor); refactor new code where it does not
- [ ] `.metrics/crap.json` regenerated and includes `cognitiveComplexity`
- [ ] The crap4dotnet project skill describes the `Cog` column, the
      `cognitiveComplexity` field, `--cognitive-threshold` and exit code 2
- [ ] Full `dotnet test` passes
