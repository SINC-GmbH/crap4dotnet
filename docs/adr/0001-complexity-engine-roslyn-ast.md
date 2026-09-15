# ADR-0001: Compute cyclomatic complexity via Roslyn AST, not regex

## Status

Accepted

## Context

crap4clj computes complexity by scanning source text with regexes for
keywords like `if`, `when`, `cond`, `and`, `or` (after stripping strings and
comments). That approach exists because Clojure/Babashka don't offer a
lightweight, always-available AST for this purpose. C# does: the Roslyn
compiler platform (`Microsoft.CodeAnalysis.CSharp`) ships as a NuGet package
and exposes a full syntax tree.

Two options were considered:

- Roslyn AST — parse real C# syntax trees and count decision points
  structurally.
- Regex/text-based — mirror crap4clj's approach directly.

## Decision

Use Roslyn to parse C# source into syntax trees and count decision points by
walking the AST with a `CSharpSyntaxWalker`.

## Consequences

- Correct by construction for nesting, string/comment content, and
  multi-line statements — regex-based scanning is inherently fragile on all
  three.
- Adds a dependency on `Microsoft.CodeAnalysis.CSharp`, and analysis code
  must target the syntax shapes Roslyn exposes (see ADR-0008 for exactly
  which node kinds count).
- Diverges from crap4clj's implementation technique, but achieves the same
  goal more reliably — this is treated as an improvement enabled by the
  target language's tooling, not a deviation in intent.
