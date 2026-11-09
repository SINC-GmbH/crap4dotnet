Status: ready-for-agent

# crap4dotnet — CRAP Gate and Baseline Spec

## Problem Statement

crap4dotnet reports CRAP scores but cannot fail a run on them. Only the
cognitive complexity gate (ADR-0014) changes the exit code. An agent or a CI
pipeline that wants to keep CRAP under control has to parse the report
itself. A plain limit does not work for code bases that already contain
CRAPpy members, because the gate would fail on legacy code that nobody
touched. The JSON report also has no file path or line, so an agent cannot
jump to an offender. A comparable public tool (Crap4DotNet on NuGet) offers a
CRAP threshold, a report diff, severity data and positions; crap4dotnet
offers none of these.

## Solution

Add an opt-in CRAP gate and a baseline ratchet, following the pattern of the
cognitive gate. With `--crap-threshold [n]` the run fails (exit code 2) when a
member's CRAP score is above n. With `--baseline <path>` the gate only fails
for members that are new or worse than in an earlier `.metrics/crap.json`, so
legacy code may stay as it is but may not get worse. Report entries get
`filePath` and `line`. Two small display options (`--min-crap`, `--output`)
and a summary line in the table complete the work. Decisions are recorded in
ADR-0016; terms are in `GLOSSARY.md`.

## User Stories

1. As an agent, I want the run to exit with code 2 when a member's CRAP score is above a limit, so that I know the quality gate failed without parsing the report.
2. As a CI pipeline, I want exit code 1 to mean "tool failed" and exit code 2 to mean "gate failed", so that I can tell a broken setup from a real quality problem.
3. As a developer, I want `--crap-threshold` without a value to use 30, so that I get a sensible default without looking up a number.
4. As a developer, I want a member that scores exactly the threshold to pass, so that the gate behaves like the cognitive gate and SonarQube.
5. As a developer, I want `--crap-threshold` followed by a non-integer to be a usage error, so that a typo is never taken as a module filter.
6. As a developer, I want `--crap-threshold` followed by another option to use the default, so that I can write it before other flags.
7. As a developer, I want a negative threshold to be rejected, so that I notice a mistake early.
8. As an agent, I want every offender printed on stderr with identity, score, limit, file and line, so that I can open the code directly.
9. As an agent, I want the full report written before the gate runs, so that a failed run still gives me all data.
10. As a developer, I want both gates to run together and list all offenders of both, so that one failed run shows everything I need to fix.
11. As a developer, I want the tool to behave exactly as before when no gate flag is given, so that existing users see no change.
12. As an agent, I want `filePath` (relative to the repository root) and `line` in every JSON entry, so that I can navigate to a member without searching.
13. As an agent, I want overloads to remain separate entries that differ by `line`, so that I can tell them apart without a signature in the identity key.
14. As a maintainer, I want the identity key to stay namespace plus type plus member name, so that ADR-0009 stays valid.
15. As a developer with a legacy code base, I want `--baseline <path>` to fail only on members that are new or worse and above the limit, so that I can switch on the gate without fixing all old code first.
16. As an agent, I want my change to be rejected when it raises the CRAP score of a member that is above the limit, so that I do not make bad code worse.
17. As an agent, I want a new member above the limit to be rejected, so that new code meets the standard.
18. As a developer, I want a small score increase that stays under the limit to pass, so that harmless changes do not block me.
19. As a developer, I want a member that is above the limit but equal to or better than its baseline to pass, so that legacy code does not block unrelated work.
20. As a developer, I want a baseline comparison that uses the worst CRAP score per identity key, so that overloads with the same key are compared without a signature.
21. As a developer, I want `--baseline` without `--crap-threshold` to be a usage error (exit code 1), so that I never run a ratchet without a limit by accident.
22. As a developer, I want a missing or unreadable baseline file to be an error (exit code 1) with a clear message, so that a typo does not turn the gate green.
23. As a developer, I want a member without coverage data to be skipped by the CRAP gate, so that members excluded from coverage do not fail the gate.
24. As a developer, I want skipped members to stay in the table and JSON with `N/A` and `coverage: null`, so that exclusions stay visible.
25. As a reviewer, I want a count of skipped members on stderr at the end of the run, so that a growing number of exclusions is noticeable.
26. As a developer, I want to exclude code from coverage through Coverlet settings (for example a file filter in runsettings), so that I do not need an attribute on every member.
27. As a developer, I want a non-test project with no entry at all in the coverage report to stop the run with an error (exit code 1), so that a broken coverage run cannot turn the gate green.
28. As a developer, I want `--output <path>` to replace the report path, so that I can write an "after" report next to a committed baseline.
29. As a developer, I want the default path `.metrics/crap.json` to stay unchanged without `--output`, so that the commit convention keeps working.
30. As a developer, I want `--min-crap <n>` to hide entries below n in the table only, so that the output is shorter.
31. As a developer, I want `--min-crap` to never change `crap.json` or the gates, so that the baseline stays complete.
32. As a person reading the table, I want a summary line with the member count, the count above the CRAP limit and the offender count, so that I see the state at a glance.
33. As a person reading the table, I want the table to keep its current columns, so that I do not need to relearn it.
34. As a maintainer, I want README, help text and ADR-0012's option list to show the new flags, so that the documentation matches the tool.
35. As a maintainer, I want the `crap4dotnet` skill description updated, so that agents know the gate exists.

## Implementation Decisions

- **Gate semantics (ADR-0016, extends ADR-0014):** `--crap-threshold [n]` is opt-in, default 30, fails on score strictly greater than n, writes the full report first, lists offenders on stderr with file and line, and exits with code 2. Exit code 1 stays reserved for tool errors.
- **Optional value parsing:** the same rule as `--cognitive-threshold`. An integer is the threshold; no next argument or a next argument that starts with `-` means the default; any other next argument is a usage error. The threshold must be a non-negative integer.
- **Both gates:** when both are active, all offenders of both are reported before the exit code is decided.
- **Missing coverage:** a member without coverage data has no CRAP score. The gate skips it, the report shows `N/A` and `coverage: null`, stderr ends with a count of skipped members. The existing per-member warning stays.
- **Project without coverage:** a non-test project that has no entry in the coverage report is an error with exit code 1.
- **Baseline:** an earlier `.metrics/crap.json`. Entries are matched by identity key (ADR-0009). For keys with several overloads, the worst CRAP score per key is compared on both sides. A baseline offender is an entry that is new or has a higher score than in the baseline, and whose score is above the threshold. Entries removed since the baseline are ignored. Entries with no CRAP score on either side are ignored.
- **Baseline preconditions:** `--baseline` without `--crap-threshold` is a usage error. An unreadable or invalid baseline file is an error. Both use exit code 1.
- **JSON report:** every entry gets `filePath` (relative to the solution root, forward slashes) and `line` (start line). No `signature`, no severity, no statistics object. The existing fields do not change.
- **`--output <path>`:** replaces the default report path. Without the flag the default stays `.metrics/crap.json`.
- **`--min-crap <n>`:** filters the displayed table only. The report file and the gates always see all entries.
- **Table summary line:** member count, count above the CRAP limit, offender count. Without `--crap-threshold` the last two parts are omitted.
- **Input forms:** no change. `.cs` files and plain directories are not accepted as input (decided out of scope).
- **Modules touched:** CLI argument parsing (new options, same cursor pattern as the existing optional-value flag), the run orchestration (gate, baseline, skipped-member count, project-without-coverage check), the report formatter (JSON fields, summary line, display filter), and the entry model (position fields). Complexity and coverage parsing do not change.
- **Docs:** README, help text, ADR-0012 option list and the `crap4dotnet` skill description show the new flags.

## Testing Decisions

- A good test checks external behavior only: exit code, stdout and stderr text, and the content of the written report file. It does not check which internal class did the work.
- **Main seam:** the run entry point with a fake test command runner, the fixture solution and hand-written Cobertura files. Prior art: the cognitive gate tests, the default orchestration tests and the fake test command runner.
- **Second seam:** the argument parser, for the optional value of `--crap-threshold` (bare flag at the end, before another option, with an integer, with a non-integer, negative) and the new value options. Prior art: the existing argument parser tests.
- No new seams. The report formatter is covered through the main seam; a small formatter test is allowed for the JSON position fields and the summary line if the main seam makes that clumsy.
- Cases for the main seam: gate off (unchanged exit code and output), gate on pass and fail, boundary at exactly the threshold, both gates at once, skipped members and the stderr count, project without coverage, baseline with new / worse / equal / better / removed members, overloads with the same key, baseline without threshold, missing baseline file, `--output` override, `--min-crap` display-only, JSON `filePath` and `line`.

## Out of Scope

- A `diff` subcommand and any change to the module-filter CLI shape.
- Severity bands, `crapLoad`, statistics objects, histograms and namespace hierarchy in the JSON.
- `signature` or `fullName` in the JSON, and any change to the identity key (ADR-0009).
- A baseline gate for cognitive complexity.
- `.cs` file or plain directory input.
- Optional counting rules for `??` and `?.`.
- Lowering the target framework to net8.0.
- Telling "excluded by Coverlet" apart from "not collected" at member level.

## Further Notes

- The decisions come from a grilling session after a comparison with the public Crap4DotNet 0.1.1 package (7Factor). That tool is faster to adopt for agents today (CRAP gate, diff, positions); crap4dotnet keeps its edge in cognitive complexity and LCOV support.
- Open check, not a decision: whether `dotnet test` loads a `.runsettings` file by itself. The default coverage command passes no `--settings`. If it does not, the documentation for coverage exclusions needs to say how to pass it (for example through `--coverage-command`).
- Suggested slicing: JSON position fields; `--crap-threshold` flag and gate; missing-coverage handling and project-without-coverage error; `--baseline`; `--output` and `--min-crap`; summary line; docs and skill update.
