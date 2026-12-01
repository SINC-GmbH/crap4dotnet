# ADR-0003: Package crap4dotnet as a dotnet tool

## Status

Accepted. The NuGet package ID changed to `SincGmbH.Crap4Dotnet`
in ADR-0018. The command name is unchanged.

## Context

crap4clj is invoked via a Babashka task or a `deps.edn` alias — i.e. as a
dependency wired into the consuming project's own build tooling, not as a
separately installed binary. The .NET ecosystem has an equivalent, purpose-
built mechanism for this: `dotnet tool`, which supports both global
(`dotnet tool install -g`) and local/manifest-based installation.

Options considered:

- dotnet global/local tool.
- Standalone console executable, built and run directly (no tool manifest).

## Decision

Package crap4dotnet as a `dotnet tool`, distributed under the package and
command name `crap4dotnet`, installable via `dotnet tool install`.

## Consequences

- Consumers get a familiar, ecosystem-standard install/update/invoke flow
  (`dotnet tool install`, `dotnet tool run`, or a local tool manifest committed
  to their repo) instead of a bespoke build/run script.
- Requires a `dotnet pack`-based release process and a tool manifest
  (`DotnetToolPackageId`, target command name) in the project file, and
  the `net10.0` target (ADR-0013) must be a version dotnet tool packaging
  supports.
- No custom launcher script (analogous to crap4clj's `bb.edn` task) needs to
  be authored per consuming project — the tool is self-contained.
