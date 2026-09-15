# 06 — Default orchestration: crap4dotnet runs the tests itself

**What to build:** the default (non-`--use-existing-coverage`) flow where
crap4dotnet runs the test suite with coverage collection itself before
analyzing, per ADR-0005.

**Blocked by:** 02

**Status:** done

- [x] By default (no `--use-existing-coverage`), crap4dotnet deletes stale
      coverage output before running tests
- [x] By default, crap4dotnet runs `dotnet test --collect:"XPlat Code Coverage"`
      and locates the resulting Cobertura file automatically
- [x] `--coverage-command <cmd>` runs a user-supplied command instead of the
      default `dotnet test` invocation
- [x] If the coverage command exits non-zero, crap4dotnet prints an error
      and exits non-zero without writing `.metrics/crap.json`
- [x] `--use-existing-coverage` skips this whole step and goes straight to
      reading `--coverage-path`/`--lcov`, as used by all prior tickets
- [x] Manual verification: running crap4dotnet with no coverage flags
      against a real (non-fixture) project with a `:cov`-equivalent test
      setup produces a fresh report end to end (this path is not covered by
      an automated test per the spec's Out of Scope section, since it
      depends on the real `dotnet test` toolchain)

## Comments

Added `ITestCommandRunner`/`ProcessTestCommandRunner` (shells out via
`/bin/sh -c`/`cmd.exe /c`) plus `Runner.Run`'s optional
`testCommandRunner` parameter for test injection (`FakeTestCommandRunner`).
Orchestration: delete all `TestResults` directories under the solution
directory (or cwd), run the command, on non-zero exit print to stderr and
return that exit code before touching `.metrics/crap.json`, otherwise find
the newest `coverage.cobertura.xml` under a `TestResults` folder.

Manual verification: packed the tool, ran `crap4dotnet --solution
FixtureSolution.sln` (no coverage flags) against the ticket-01 fixture. It
ran the real `dotnet test --collect:"XPlat Code Coverage"`, found the
resulting Cobertura file, and printed a full report + wrote
`.metrics/crap.json` — end to end, no crash.

This first run surfaced a real bug: every entry came back N/A. Real
Coverlet output records an absolute path (`<source>/</source>` +
`filename="home/user/.../FixtureApp/Widget.cs"`), not the solution-relative
path (`FixtureApp/Widget.cs`) our hand-written ticket-01 fixture used and
that `Runner` queries with. Fixed by changing `CoverageData.GetRangeCoverage`
to match by path suffix (falling back to suffix match when an exact match
fails) instead of requiring exact equality, so a solution-relative query
resolves against either a relative or an absolute recorded path. Added a
regression test (`AbsoluteRecordedPath_MatchesSolutionRelativeQuery`) and
re-ran the manual verification: the report now shows real percentages
(`TrivialMethod` 100%, the one method the fixture test actually calls;
everything else 0%).
