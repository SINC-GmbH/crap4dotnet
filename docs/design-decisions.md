# crap4dotnet — Design Decisions Index

Each decision made while designing crap4dotnet is recorded as its own ADR in
`docs/adr/`, following the standard Context/Decision/Consequences format.
Read the relevant ADR before changing any of this behavior.

- [ADR-0001](adr/0001-complexity-engine-roslyn-ast.md) — Complexity engine: Roslyn AST, not regex
- [ADR-0002](adr/0002-coverage-source-cobertura-primary-lcov-fallback.md) — Coverage source: Cobertura primary, LCOV fallback
- [ADR-0003](adr/0003-packaging-as-dotnet-tool.md) — Packaging: dotnet tool
- [ADR-0004](adr/0004-scope-methods-constructors-local-functions.md) — Scope: methods, constructors, local functions
- [ADR-0005](adr/0005-orchestration-runs-dotnet-test-by-default.md) — Orchestration: runs `dotnet test` by default
- [ADR-0006](adr/0006-analysis-scope-solution-wide.md) — Analysis scope: solution-wide by default
- [ADR-0007](adr/0007-properties-scored-only-when-branching.md) — Properties scored only when branching
- [ADR-0008](adr/0008-decision-points-counted.md) — Decision points counted (and `??` excluded)
- [ADR-0009](adr/0009-identity-key-no-overload-disambiguation.md) — Identity key: no overload disambiguation
- [ADR-0010](adr/0010-lambdas-count-toward-enclosing-member.md) — Lambdas count toward enclosing member
- [ADR-0011](adr/0011-test-project-exclusion-by-package-reference.md) — Test project exclusion by PackageReference
- [ADR-0012](adr/0012-cli-surface.md) — CLI surface
- [ADR-0013](adr/0013-tool-naming-and-target-framework.md) — Tool naming and target framework (`net10.0`)
- [ADR-0014](adr/0014-opt-in-cognitive-complexity-gate.md) — Opt-in quality gate on cognitive complexity
- [ADR-0015](adr/0015-cognitive-complexity-rules.md) — Cognitive complexity rules (sonar-dotnet S3776)
- [ADR-0016](adr/0016-crap-gate-and-baseline.md) — Opt-in CRAP gate and baseline ratchet
- [ADR-0017](adr/0017-package-id-sinc-crap4dotnet.md) — NuGet package ID `SINC.Crap4Dotnet` (superseded by ADR-0018)
- [ADR-0018](adr/0018-package-id-sincgmbh-crap4dotnet.md) — NuGet package ID `SincGmbH.Crap4Dotnet`
- [ADR-0019](adr/0019-generated-code-and-excludes.md) — Skip generated code; exclude globs on the CLI and in `.crap4dotnet.json`
- [ADR-0020](adr/0020-coverage-settings-filter-the-report.md) — With a coverage settings file, the coverage report decides what is left out
