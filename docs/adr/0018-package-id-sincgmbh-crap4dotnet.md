# ADR-0018: NuGet package ID `SincGmbH.Crap4Dotnet`

## Status

Accepted. Supersedes ADR-0017.

## Context

ADR-0017 chose `SINC.Crap4Dotnet`. nuget.org rejects that ID: uploading the
package fails with "The package ID is reserved". The push from CI returned
`409 Conflict` for the same reason. Packages with the prefix `SInc.` already
exist on nuget.org and belong to another owner, which is the likely cause. The
holder of the reservation is not visible.

Options considered:

- Ask nuget.org support who holds the reservation and request ownership.
- `dotnet-crap4dotnet`, a common form for tool packages.
- `SincGmbH.Crap4Dotnet`: keeps the company name, but does not start with the
  reserved prefix.

## Decision

- NuGet package ID: `SincGmbH.Crap4Dotnet`.
- Command name stays `crap4dotnet` (`ToolCommandName`), and so do the
  assembly name and the module names.

## Consequences

- Users install with `dotnet tool install SincGmbH.Crap4Dotnet` and run
  `crap4dotnet`.
- The tool manifest, `nuget.config` source mapping, README, skill file and the
  trusted-publishing policy on nuget.org use the new ID.
- Version 1.3.2 was never published. The first release under this ID is
  1.3.3.
- The name `crap4dotnet` on nuget.org stays with the other project.
