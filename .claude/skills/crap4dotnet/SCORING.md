# Scoring rules

## Which members get a row

- Methods, constructors and local functions each get their own row.
- Property accessors get a row only when they contain branching logic; auto-properties never do (ADR-0007).
- Lambdas never get a row: their branches count toward the enclosing member.
- Overloads appear as separate rows with the same label. The identity key is `Namespace + TypeName + MethodName`, with no parameter signature (ADR-0009), so the gate and the baseline treat them as one key.

## Cyclomatic complexity (`CC`)

1 plus one per decision point: `if`/`else if`, `while`, `do`, `for`, `foreach`, each `switch` case label, each switch expression arm, each `catch`, `&&`, `||`, and the ternary `?:`. `??` does not count.

## Cognitive complexity (`Cog`)

Scored like sonar-dotnet's S3776 (ADR-0015):

- +1 plus the current nesting: `if`, ternary, `switch`, switch expression, loops, `catch`, `goto`.
- +1 flat: `else`, `else if`, each run of the same `&&`/`||` (or `and`/`or` pattern), recursion.
- +0: `when`, `is`/`not` patterns, `??`, `?.`.
- Lambdas raise the nesting of the code inside them.

Differences from SonarQube: a local function has its own row, starting at its declared nesting depth + 1, and its code does not count toward the enclosing member; `this.Name(...)` counts as recursion; anonymous methods nest; a generic self-call `Name<T>(...)` does not count as recursion.

## Coverage (`Cov%`)

The share of lines with hits among the lines the report lists in the member's range. With several reports, a line's hit count is the maximum over all reports.
