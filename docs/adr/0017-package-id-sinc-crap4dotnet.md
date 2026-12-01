# ADR-0017: NuGet package ID `SINC.Crap4Dotnet`

## Status

Superseded by ADR-0018. nuget.org rejects the ID `SINC.Crap4Dotnet` as
reserved, so it was never published.

## Context

ADR-0013 chose `crap4dotnet` as both the package ID and the command name.
nuget.org already has an unrelated package with that ID (`Crap4DotNet`,
from github.com/7Factor/crap4dotnet). NuGet IDs ignore case, so this project
cannot publish under `crap4dotnet`.

Options considered:

- Ask the owner of the existing package to hand over the ID.
- Publish under a new package ID and keep the command name.

## Decision

- NuGet package ID: `SINC.Crap4Dotnet`.
- Command name stays `crap4dotnet` (`ToolCommandName`), and so do the
  assembly name and the module names.

## Consequences

- Users install with `dotnet tool install SINC.Crap4Dotnet` and run
  `crap4dotnet`. The package ID and the command differ, which the README
  explains.
- The tool manifest, `nuget.config` source mapping, README and skill file use
  the new ID.
- The name `crap4dotnet` on nuget.org stays with the other project. Users who
  type `dotnet tool install crap4dotnet` get that one.
