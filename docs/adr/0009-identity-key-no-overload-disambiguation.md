# ADR-0009: Identity key is Namespace+TypeName+MethodName; no overload disambiguation

## Status

Accepted

## Context

C# supports method overloading (multiple methods sharing a name, differing
by parameter list), which none of the reference tools' source languages
need to handle the same way. Before deciding crap4dotnet's own behavior, all
three reference implementations were inspected directly to see how they
identify a scoreable unit:

- **crap4clj** (`unclebob/crap4clj`): identity key is the function name
  alone — no disambiguation of any kind.
- **crap4java** (`unclebob/crap4java`): identity key is
  `ClassName#methodName`. Overloads become separate entries in the report
  list, but both display with the identical `Function`/`Namespace` label.
  The only disambiguation is internal, for coverage lookup:
  `ClassName#methodName:startLine`, with a nearest-line fallback if no exact
  match — i.e. line number, not parameter signature, resolves the ambiguity
  for coverage purposes only.
- **crap4go** (`unclebob/crap4go`): identity key is
  `ReceiverType.MethodName`. Go has no overloading, but the tool does prefix
  method names with the receiver/type name they belong to.

None of the three do parameter-signature-based disambiguation for display
or identity purposes. This is a consistent pattern across all three
independently-written tools, not an oversight in any one of them.

Options considered for crap4dotnet:

- Match the precedent: identity key = `Namespace + TypeName + MethodName`,
  no signature disambiguation; overloads appear as separate rows sharing a
  label.
- Go further than the reference tools: disambiguate overloads by parameter
  types in the identity key and report display.

## Decision

Match the precedent. Identity key = `Namespace + TypeName + MethodName`.
Overloads are not merged — each overload still produces its own report
entry and its own complexity/coverage computation — but no parameter-type
information is used to distinguish them in the identity key or display
label.

## Consequences

- Two overloads of the same method name will appear as two rows in the
  report with an identical `Function`/`Namespace` label, distinguishable
  only by their differing CC/Cov%/CRAP values — an accepted, known
  limitation inherited intentionally from the reference tool family.
- Coverage lookup for a given entry still uses that entry's own line range
  (from the Roslyn-parsed member), so overloads are computed independently
  and correctly even though they're not displayed distinctly — this avoids
  the crap4java's need for a line-number fallback hack, since C#/Roslyn
  gives exact line ranges per member up front.
- If a future need arises to disambiguate overloads for readability, that
  is a deliberate scope change requiring a new ADR, not a bug fix.
