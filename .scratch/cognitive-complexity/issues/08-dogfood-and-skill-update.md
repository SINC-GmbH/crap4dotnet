# 08 — Dogfood and skill update

**What to build:** crap4dotnet still passes its own measure after the
change, and the project's Claude Code skill explains the new output.

**Blocked by:** 06, 07

**Status:** done

- [x] Run crap4dotnet on this repo: every function has CRAP < 5 (the
      standard from the earlier refactor); refactor new code where it does not
- [x] `.metrics/crap.json` regenerated and includes `cognitiveComplexity`
- [x] The crap4dotnet project skill describes the `Cog` column, the
      `cognitiveComplexity` field, `--cognitive-threshold` and exit code 2
- [x] Full `dotnet test` passes
