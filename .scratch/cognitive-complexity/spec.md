Status: ready-for-agent

# crap4dotnet — Cognitive Complexity Spec

## Problem Statement

crap4dotnet reports cyclomatic complexity, coverage and CRAP per member.
Cyclomatic complexity counts execution paths, which makes it a good input
for "how many tests does this need?" but a poor measure of "how hard is
this to read?". A flat `switch` with ten cases and a method with four
levels of nested loops and conditions can have the same cyclomatic score,
even though the second is much harder to understand and change.

Teams that use SonarQube know Cognitive Complexity (rule S3776) as the
metric for readability, with 15 per method as the usual limit. Today they
need a second tool to get that number, the numbers are not next to the
CRAP data for the same member, and crap4dotnet cannot fail a build when a
member becomes too hard to read.

## Solution

crap4dotnet computes a Cognitive Complexity score for every member it
already reports (methods, constructors, local functions, branching
property accessors) and shows it next to cyclomatic complexity, coverage
and CRAP: as a new `Cog` column in the table and as a new
`cognitiveComplexity` field in `.metrics/crap.json`. The scoring follows
SonarSource's C# implementation (sonar-dotnet, rule S3776), so the numbers
match what SonarQube shows, apart from a short, documented list of
deviations.

An opt-in `--cognitive-threshold [n]` flag (default 15) turns the tool
into a quality gate: if any reported member scores above the threshold,
the tool still prints the full report and writes the JSON file, lists the
offending members on stderr, and exits with code 2. Without the flag,
behavior and exit codes do not change. This gate is an intended departure
from the reference tools (ADR-0014).

## User Stories

1. As a developer, I want a Cognitive Complexity score for each method, so
   that I can see how hard the method is to read, not only how many paths
   it has.
2. As a developer, I want the cognitive score in the same table row as CC,
   coverage and CRAP, so that I can compare all risk signals for a member
   at one glance.
3. As a developer, I want the cognitive score for constructors, local
   functions and branching property accessors too, so that no kind of
   reported member is left without a readability score.
4. As a developer, I want the report to contain exactly the same rows as
   before, so that adding the new metric does not add noise or change
   which members I see.
5. As a developer, I want the table still sorted by CRAP, so that the
   report keeps its meaning as a CRAP report.
6. As a consumer of `.metrics/crap.json`, I want the new score added as a
   new field without changing any existing field, so that my scripts keep
   working.
7. As a developer, I want nested structures to cost more than flat ones,
   so that deeply nested code scores higher than a flat sequence of the
   same statements.
8. As a developer, I want an `else if` chain scored as a flat chain, so
   that a readable `if / else if / else` ladder is not punished like
   nested `if`s.
9. As a developer, I want an `if` inside a separate `else { }` block
   scored as nested, so that the score reflects the real extra nesting.
10. As a developer, I want a run of the same boolean operator (`a && b &&
    c`) to cost 1, so that long but uniform conditions are not over-scored.
11. As a developer, I want each change between `&&` and `||` to cost
    extra, so that mixed boolean expressions, which are harder to read,
    score higher.
12. As a developer, I want recursion to add to the score, so that
    self-calling methods are marked as harder to follow.
13. As a developer, I want a local function that calls itself to get the
    recursion increment in its own row, so that recursion is found for
    every kind of row, not only for methods.
14. As a developer, I want conditions inside a lambda to count toward the
    enclosing member and to be scored as nested, so that LINQ-heavy code
    with branching lambdas is not shown as simple.
15. As a developer, I want anonymous methods (`delegate { }`) treated the
    same as lambdas, so that the choice of syntax does not change the
    score.
16. As a developer, I want a local function's row to include the nesting
    depth at which it is declared, so that moving deeply nested code into
    a local function does not hide its nesting.
17. As a developer, I want the enclosing member's score to exclude the
    local function's code, so that each row only counts its own code, the
    same as for cyclomatic complexity.
18. As a developer, I want a `switch` statement or switch expression to
    cost the same regardless of how many cases or arms it has, so that
    flat dispatch tables are not over-scored.
19. As a developer, I want `when` guards, `is` patterns and `not` patterns
    to add nothing by themselves, so that the score matches SonarQube.
20. As a developer, I want `and` / `or` patterns counted like `&&` / `||`,
    so that complex pattern conditions score like the equivalent boolean
    expressions.
21. As a developer, I want `??`, `??=` and `?.` to add nothing, so that
    null-handling does not inflate the score (the same rule as ADR-0008
    for CC).
22. As a developer, I want `goto` to add to the score, so that jumps that
    break the linear flow are visible.
23. As a developer, I want the scores to match SonarQube's C# analyzer for
    the same code, so that the numbers from crap4dotnet and SonarQube do
    not conflict.
24. As a developer, I want every place where crap4dotnet deviates from
    sonar-dotnet written down, so that I can explain a difference when I
    see one.
25. As a developer, I want the convention for C# 8+ constructs (switch
    expressions, patterns, `when`) documented in the README, so that I know
    how they are scored without reading the code.
26. As a CI maintainer, I want to pass `--cognitive-threshold` to fail the
    build when a member is too hard to read, so that readability problems
    cannot merge unnoticed.
27. As a CI maintainer, I want the threshold to default to 15, so that it
    matches SonarQube's default without extra configuration.
28. As a CI maintainer, I want to set another threshold with
    `--cognitive-threshold <n>`, so that I can use a stricter or looser
    limit for my codebase.
29. As a CI maintainer, I want a member with a score exactly equal to the
    threshold to pass, so that the rule behaves like SonarQube's (fail
    only when the score is greater).
30. As a CI maintainer, I want a gate failure to exit with code 2, so that
    my pipeline can tell a failed gate apart from a tool error (exit 1).
31. As a CI maintainer, I want the full table and JSON file even when the
    gate fails, so that I can see the complete picture in the build log
    and artifact.
32. As a CI maintainer, I want the offending members listed on stderr with
    their score and location, so that I can find them without searching
    the table.
33. As a developer, I want the tool to behave exactly as before when I do
    not pass `--cognitive-threshold`, so that existing pipelines are not
    affected.
34. As a developer, I want `--cognitive-threshold Billing` to fail with a
    clear error, so that a mistyped value is never silently taken as a
    module filter.
35. As a developer, I want `--cognitive-threshold` given without a value,
    at the end of the command or before another option, to mean 15, so
    that the common case is short.
36. As a developer, I want a negative threshold to be rejected with a
    clear error, so that a nonsensical configuration does not run.
37. As a developer, I want module filters to apply before the gate, so
    that the gate only checks the members I asked to analyze.
38. As a developer, I want the gate to check every reported row, so that a
    hard-to-read constructor or accessor also fails the build.
39. As a Claude Code user, I want the project skill to describe the new
    column and the gate, so that the agent can read and explain the report
    correctly.
40. As a maintainer, I want the new code to keep the repo's own standard
    (every function CRAP < 5) and `.metrics/crap.json` regenerated, so
    that the tool still passes its own measure.

## Implementation Decisions

### Modules

- **Crap4Dotnet.Complexity**
  - New `CognitiveComplexityWalker`, an internal sealed class derived from
    Roslyn's `CSharpSyntaxWalker`. It holds a mutable nesting counter and
    the running score. It is separate from the cyclomatic scoring, as the
    rules differ (requirement from the request).
  - Entry point on the walker: compute the score for one member node,
    given the member's name (for recursion detection) and the starting
    nesting level.
  - `ComplexityAnalyzer` keeps its member discovery unchanged (ADR-0004,
    ADR-0007, ADR-0009). When it creates a member it computes both scores.
    One `Analyze` call per file still returns everything.
  - Which rows exist is still decided only by the existing rules. A
    property accessor is still reported only when its cyclomatic
    complexity is greater than 1 (ADR-0007).
  - The walker uses the same scope boundary as the existing cyclomatic
    walk: it goes into lambdas and anonymous methods, and it does not go
    into nested local functions.
  - `ScoreableMember` gets a new `CognitiveComplexityScore` (int).
  - The project exposes its internals to its test project, following the
    existing pattern in `Crap4Dotnet.Core`, so the walker can be tested
    directly.
- **Crap4Dotnet.Crap**
  - `CrapEntry` gets a new `CognitiveComplexity` (int).
  - `ReportFormatter`: the table gets a `Cog` column directly after `CC`,
    4 characters wide and right-aligned like `CC`. The JSON entry gets
    `cognitiveComplexity` directly after `complexity`. No existing column
    or field is renamed, removed or re-typed.
  - Sorting stays by CRAP score, worst first.
- **Crap4Dotnet.Core**
  - `RunOptions` gets an optional cognitive threshold (null = gate off).
  - `Runner` passes the cognitive score through to `CrapEntry`. After it
    has written the table and the JSON file, it checks the gate when a
    threshold is set: it lists each entry with a score above the threshold
    on stderr (member identity, score, threshold, file and line range) and
    returns exit code 2. Otherwise the exit codes are unchanged.
- **Crap4Dotnet.Cli**
  - `ArgumentParser` gets `--cognitive-threshold`, the first flag with an
    optional value. Rules (ADR-0014):
    - next argument is an integer → it is the threshold;
    - no next argument, or next argument starts with `-` → threshold 15;
    - any other next argument → usage error "--cognitive-threshold
      expects an integer";
    - a negative integer → usage error.
  - Help text lists the new flag.

### Scoring rules (to be recorded in ADR-0015)

Reference: sonar-dotnet's C# implementation of S3776 decides whenever it
differs from the SonarSource whitepaper. This follows the repo's habit of
checking the reference implementation instead of working from memory.

Increment kinds:

- **Structural** (+1 plus the current nesting level, and the nesting level
  goes up for the body): `if` (not part of an `else if`), ternary `?:`,
  `switch` statement, switch expression, `for`, `foreach`, `while`,
  `do`/`while`, `catch`.
- **Structural without nesting increase**: `goto`, `goto case`,
  `goto default` (+1 plus the current nesting level). This follows
  sonar-dotnet; the whitepaper gives a flat +1.
- **Hybrid** (flat +1, no nesting penalty): `else`, `else if`. The body of
  an `else if` is at the same nesting level as the body of the first
  `if`. An `if` inside an `else { }` block is a normal nested `if`.
- **Fundamental** (flat +1):
  - each run of the same boolean operator: +1 when a `&&` / `||` node's
    left operand (parentheses removed) is not the same operator. `!` and
    parentheses start a new run. Example: `if (a && b && c || d || e && f)` =
    4 (1 for the `if`, 3 for the runs); `a && !(b && c) && d` = 2.
  - the same rule for `and` / `or` patterns, counted separately from
    boolean operators. Example: `(x is 1 or 2) || (y is 3 or 5)` = 3.
  - recursion: +1 once per member, no matter how many self-calls it has.
- **Nesting increase without increment**: lambdas, anonymous methods and
  local functions (for the local function's own row).
- **Zero**: `when` guards (on case labels, switch-expression arms and
  catch filters), `is` patterns, `not` patterns, `??`, `??=`, `?.`, `?[]`,
  `break`, `continue`, `return`, `throw`, and the arms of a switch
  expression or cases of a switch statement themselves.

Recursion detection uses only the syntax tree, as the rest of the tool
does. A call is a self-call when it is a plain `Name(...)` or
`this.Name(...)` call with the member's name and the same number of
arguments. Indirect recursion is not detected. A constructor's `: this(...)`
initializer is not recursion.

Local functions (ADR-0004 stays unchanged):

- A local function keeps its own row. Its score starts at the nesting
  level at which it is declared, plus 1. Nesting levels from enclosing
  structures, lambdas and outer local functions all count.
- The enclosing member's score does not include anything inside the local
  function.

Deviations from sonar-dotnet, all recorded in ADR-0015:

1. Non-static local functions: sonar-dotnet counts them inside the
   enclosing method; crap4dotnet gives them only their own row (with the
   declared nesting depth). So a method with a local function can show a
   lower score than in SonarQube.
2. Static local functions: sonar-dotnet starts them at nesting 1;
   crap4dotnet starts them at the declared depth plus 1, the same as
   non-static ones.
3. Recursion: `this.Name(...)` and local functions calling themselves are
   also found.
4. Anonymous methods raise nesting like lambdas (sonar-dotnet does not).
5. No separate threshold for properties (sonar-dotnet has a property
   threshold of 3, which in practice is not applied).

### Gate (ADR-0014, already accepted)

Opt-in flag, default 15, fails when score > threshold, applies to every
reported row after module filters, full report is still produced, failing
members are listed on stderr, exit code 2.

### Documentation

- New ADR-0015 "Cognitive complexity rules": all rules above, the C# 8+
  conventions, and the deviation list.
- ADR-0012: add the new flag to its option list.
- README: new "Cognitive complexity" section (rules in short, the C# 8+
  convention, the gate, exit codes), updated usage block and table
  example.
- CLAUDE.md "Key decisions": short entries for the cognitive rules
  reference, the local-function convention and the gate.
- The project's crap4dotnet Claude Code skill: new column and gate.

## Testing Decisions

A good test checks behavior that a user can see: the score for a given
piece of source code, the options produced from given arguments, the
report and exit code produced by a run. Tests do not check how the walker
stores its state or which `Visit*` method handles a node.

Seams:

1. **`CognitiveComplexityWalker`, directly** (internal, exposed to the
   test project): rule-by-rule tests with small source snippets. This is
   where most cases live.
2. **`ComplexityAnalyzer.Analyze(source)`**: that every reported member
   gets its cognitive score, that the row set is unchanged, and the
   local-function starting nesting and exclusion from the enclosing
   member. Prior art: `ComplexityAnalyzerTests` (inline raw-string
   sources, `[Theory]` with `[InlineData]` per construct).
3. **`ArgumentParser.Parse(args)`**: the optional-value rules (bare flag
   at the end, before another option, with an integer, with a non-integer,
   negative, together with module filters before it). Prior art:
   `ArgumentParserTests`.
4. **`Runner.Run(...)`** against the fixture solution with
   `FakeTestCommandRunner`: `Cog` column present, `cognitiveComplexity` in
   the JSON file, exit 0 without the flag, exit 0 with a threshold that
   nothing exceeds, exit 2 plus offenders on stderr with a low threshold,
   and the JSON file still written on gate failure. Prior art:
   `RunnerTests`, `LcovRunnerTests`.
5. **`ReportFormatter`**: the existing tests are updated for the new
   column and field. Prior art: `ReportFormatterTests`.
6. **CLI end-to-end**: help text lists the new flag. Prior art:
   `CliTests`.

Required rule cases:

- flat sequence vs the same statements nested (score difference comes
  only from nesting);
- `else if` chain (if +1, else if +1, else +1 at top level; nested
  version if +2, else if +1, else +1) vs an `if` inside `else { }`;
- boolean runs: single operator, long single-operator run, mixed
  operators, `!` and parentheses starting a new run, and the documented
  cases `if (a && b && c || d || e && f)` = 4 (including the `if`), `a && !(b && c) && d` = 2,
  `d || a && (!b || !c)` = 3;
- patterns: `(x is 1 or 2) || (y is 3 or 5)` = 3, `o is not string` = 0,
  `is` with a property pattern = 0;
- switch statement and switch expression: +1 at top level, +2 when
  nested, number of cases or arms makes no difference, `when` adds 0;
- catch +1 plus nesting, catch filter adds 0;
- `goto` +1 plus nesting;
- `??`, `??=`, `?.` add 0;
- recursion: direct self-call +1, several self-calls still +1,
  `this.Name(...)` +1, same name with a different argument count 0, a
  self-call inside a lambda +1, a local function calling itself +1 in its
  own row, a constructor `: this(...)` 0;
- lambda and anonymous method nesting: `if` inside a lambda = +2, a lambda
  inside a loop raises nesting again;
- local function: row starts at declared depth + 1; enclosing member
  excludes its code; a local function inside a local function
  accumulates depth.

SonarSource examples:

- `getWords` (a switch with four cases), ported to C#: **1**.
- `sumOfPrimes`, ported to C#: C# has no labelled `continue`, so the port
  uses `goto`. Under the sonar-dotnet rule the `goto` is at nesting 3 and
  adds 4, so the expected score is **10**, not the whitepaper's 7. The test
  has a comment that explains this difference.
- the sonar-dotnet test cases listed above are written as our own test
  data; no sonar-dotnet files are copied.

## Out of Scope

- Rollup of scores to class or namespace level (none exists today, and
  the reference tools have none).
- A gate on CRAP or on cyclomatic complexity (a later ADR would follow the
  ADR-0014 pattern).
- A separate threshold for properties or other member kinds.
- Indirect recursion (it needs a call graph across members).
- A semantic model or compilation; everything stays syntax-only.
- New sorting options; the table stays sorted by CRAP.
- Any change to cyclomatic complexity, coverage, CRAP or the row set.
- Removing or changing positional module filters.

## Further Notes

- Decisions come from the design conversation on 2026-09-23. Where the
  user did not answer a question, the recommended answer was taken and can
  still be corrected in this file before implementation: the local-function
  convention, the `Cog` column and field names, CRAP-only sorting, a single
  ADR-0015, the walker shape, the self-standard of CRAP < 5, the list of
  docs to update, sonar-dotnet as reference, the switch-expression / `when`
  / pattern rules, the recursion extension, anonymous-method nesting, and
  the test examples.
- sonar-dotnet facts were checked against sonar-dotnet master at commit
  `b50f5c6` (analyzers `CSharpCognitiveComplexityMetric`,
  `CognitiveComplexityBase`, test cases `CognitiveComplexity.cs` and
  `CognitiveComplexity.Latest.cs`) and the SonarSource whitepaper v1.7
  (2023-08-29).
- ADR-0014 is written and accepted but not committed yet.
