# ADR-0013: Tool id `crap4dotnet`, target framework `net10.0`

## Status

Accepted. The NuGet package ID changed to `SincGmbH.Crap4Dotnet`
in ADR-0018. The command name is unchanged.

## Context

Naming needed to follow the established `crap4<lang>` convention
(crap4clj, crap4java, crap4go). The target framework needed to be pinned
for the initial release; options included staying on the current LTS
(`net8.0`), the then-latest GA release (`net9.0`), or the user-specified
`net10.0`, with or without multi-targeting for broader consumer
compatibility.

## Decision

- NuGet package id and command name: `crap4dotnet`.
- Target framework: `net10.0`, single-target (no multi-targeting for v1).
- Depends on `Microsoft.CodeAnalysis.CSharp` (Roslyn) for parsing
  (ADR-0001).

## Consequences

- Naming stays consistent with the whole crap4* tool family, making the
  lineage obvious.
- Single-targeting `net10.0` means consumers on older TFMs cannot install
  this tool until they're on `net10.0`; multi-targeting was explicitly
  descoped for v1 and would need its own decision to add later.
- No other runtime-version-specific behavior is assumed elsewhere in the
  design; if multi-targeting is added later, only the project file's TFM
  list changes, not the architecture.
