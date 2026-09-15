# 01 — Fixture solution for integration testing

**What to build:** a small, checked-in fixture `.sln` that all later tickets'
integration tests run against, plus a hand-written Cobertura coverage file
matching it. This is prefactoring — no crap4dotnet code depends on it yet,
but every subsequent ticket needs it to exist first.

**Blocked by:** None — can start immediately

**Status:** done

- [x] Fixture solution contains one non-test project with a handful of
      methods/constructors spanning multiple complexity levels (at least one
      trivial method, one with a single `if`, one with several distinct
      decision-point kinds once ticket 03 lands — for now, cover at minimum
      the `if`-only case needed by ticket 02)
- [x] Fixture project includes one overloaded method (two overloads of the
      same name, different parameter lists)
- [x] Fixture project includes one property with a branching accessor body
      and one trivial auto-property (for later exclusion verification)
- [x] Fixture solution includes a second project that references a test SDK
      package (`Microsoft.NET.Test.Sdk` + `xunit` or `NUnit`), to prove
      test-project exclusion in ticket 05
- [x] A hand-written Cobertura XML fixture file exists with per-line hit
      counts matching the non-test project's methods, covering: a fully
      covered method, a partially covered method, and a method with no
      coverage data at all (to exercise the N/A/unresolvable path)
- [x] Fixture files live under a clearly labeled test-fixtures location and
      are referenced by relative path from tests, not hardcoded absolute
      paths

## Comments

Implemented at `tests/fixtures/FixtureSolution/` (`FixtureApp` non-test
project + `FixtureApp.Tests` xunit project for exclusion testing, plus
`coverage.cobertura.xml`). `dotnet new sln` on the installed SDK defaults to
the `.slnx` format; regenerated as classic `.sln` to match ADR-0006/0012
wording of "`.sln` discovery". Ticket 05 should decide whether `.slnx`
discovery is also needed.
