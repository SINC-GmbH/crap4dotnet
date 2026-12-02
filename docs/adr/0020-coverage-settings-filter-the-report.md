# ADR-0020: With a coverage settings file, the coverage report decides what is left out

## Status

Accepted

## Context

Repos on Microsoft.Testing.Platform often keep their coverage excludes in a
Microsoft.CodeCoverage settings file (`dotnet test --coverage
--coverage-settings eng/codecoverage.xml`). Code excluded there has no lines
in the Cobertura report, so crap4dotnet showed every member in it as N/A,
with one warning each. In the repo that prompted this, a `Sources` exclude
for `Migrations/` produced 49 N/A rows, and a `ModulePaths` exclude for the
Aspire AppHost left a whole non-test project without coverage. Repeating the
same rules as `--exclude` globs (ADR-0019) would mean keeping them in two
syntaxes.

The engine matches the file's rules against the compiled assemblies:
`ModulePaths` against the module path, `Sources` against the PDB document
path, `Attributes` against full attribute type names, and `Functions`
against fully qualified names with the parameter list. crap4dotnet reads
syntax only, without a semantic model, and the engine's exact `Functions`
name format is not documented.

Options considered:

- Evaluate all four lists against names rebuilt from syntax. Rejected after
  a first implementation: attribute namespaces, parameter types and module
  paths can only be guessed, so a rule could match in one tool and not the
  other, and real code could drop out of the report unnoticed.
- Evaluate the lists against the built assemblies and PDBs
  (System.Reflection.Metadata). Exact for modules, sources and attributes,
  but `Functions` would still depend on an undocumented format, and it needs
  much more code and the build output.
- Let the coverage report decide, because the engine has already applied
  the rules, and evaluate only what the report cannot show.

## Decision

Add `--coverage-settings <path>`. The file is either a standalone
`<Configuration><CodeCoverage>` document or a `.runsettings` file; the first
`<CodeCoverage>` element is used.

- Under Microsoft.Testing.Platform, the default coverage command gets
  `--coverage-settings <full path>`. Under VSTest it is unchanged, because the
  Coverlet collector does not read this format, and a note on stderr says
  so. A custom `--coverage-command` is never changed.
- In a project where at least one member has coverage data, a member without
  any lines in the report was excluded by the engine and is left out.
- A project where no member has coverage data was either excluded by
  `ModulePaths` or never loaded by a test. crap4dotnet asks MSBuild for its
  `TargetPath` (`dotnet msbuild -getProperty:TargetPath`; for a
  multi-targeting project, with its first target framework) and applies
  `ModulePaths` with the engine's rules: an empty Include list includes
  everything, Exclude wins, patterns are .NET regular expressions that match
  anywhere unless anchored, and matching ignores case. An excluded project is
  left out. Any other project is a project without coverage, which fails
  the run with exit code 1 (ADR-0016), as without the flag. If MSBuild
  cannot evaluate the project, it is not left out and a warning says so.
- Each project left out, and the number of members left out, is reported on
  stderr in a line that starts with `note:`.

## Consequences

- No rule is re-implemented by guessing, so the report matches what the
  coverage engine excluded, including `Sources`, `Attributes`, `Functions`,
  `CompanyNames` and `PublicKeyTokens`.
- Only projects the report does not cover cost an MSBuild evaluation, about
  one to two seconds each.
- With the flag, a member the engine could not instrument also counts as
  excluded. Without the flag nothing changes: such members stay N/A.
- `--coverage-settings` and `--exclude` combine: an item is skipped if
  either one leaves it out.
