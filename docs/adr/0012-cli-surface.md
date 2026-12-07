# ADR-0012: CLI surface modeled on crap4clj's option set

## Status

Accepted

## Context

crap4clj's CLI (`cli.cljc`) supports `-h/--help`, `-s/--source-root`
(repeatable), `--lcov`, `--use-existing-coverage`, `--coverage-command`, and
positional module-name fragment filters. crap4dotnet needs an equivalent
surface adapted to solution and project based analysis (ADR-0006) instead of
source roots, plus the Cobertura and LCOV formats of ADR-0002.

People who know crap4clj should find the same options here, and the surface
will grow as the tool gets new features.

## Decision

crap4dotnet takes its option names and their meaning from crap4clj. Where the
meaning is the same, the name stays.

`--source-root` becomes `--project` and `--solution`, because the analysis
works on projects. Both combine with the positional module filters, which
narrow the scope (ADR-0006).

Coverage comes from an existing report (`--use-existing-coverage`,
`--coverage-path`, `--lcov`) or from a command that the tool runs
(`--coverage-command`, ADR-0005).

Later decisions extend this surface and do not replace it. An option that
crap4clj does not have is an intended departure, and its own ADR records
why.

`crap4dotnet --help` is the authoritative list of options and defaults. No
ADR repeats it.

## Consequences

- Users of crap4clj can carry their knowledge over, and the options of both
  tools can be compared.
- crap4dotnet is not a drop-in replacement. Options without a crap4clj
  counterpart, such as the gates, are departures.
- There are three ways to narrow the scope: `--solution`, `--project` and
  module filters. They can be combined, which makes the combination rules
  part of the surface.
- Adding an option changes the help text and the README, not this ADR. The
  ADR that adds the option records the reason.
