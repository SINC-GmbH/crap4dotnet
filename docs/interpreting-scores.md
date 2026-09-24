# Interpreting the scores

This guide explains the four numbers crap4dotnet reports for every member
(method, constructor, local function, branching property accessor), how to
read them together, and which targets make sense, for example in an agent
loop that refactors until the code passes. The sources behind every claim
about thresholds are collected in
[`research/cognitive-complexity-and-crap-targets.md`](research/cognitive-complexity-and-crap-targets.md).

## The four columns

| Column | JSON field | What it measures | Question it answers |
|---|---|---|---|
| `CC` | `complexity` | Cyclomatic complexity: 1 + number of decision points (ADR-0008). | How many tests does this member need to cover every path? |
| `Cog` | `cognitiveComplexity` | Cognitive complexity (SonarSource S3776, ADR-0015): structures cost more the deeper they are nested. | How hard is this member to read? |
| `Cov%` | `coverage` | Share of the member's lines hit by tests. `N/A` means no coverage data matched, not 0%. | How much of it do the tests execute? |
| `CRAP` | `crap` | `CC² × (1 − cov)³ + CC`. | How risky is it to change this member? |

`CC` and `Cog` look at the same code from two sides. The SonarSource
whitepaper puts it this way: cyclomatic complexity "accurately calculates the
minimum number of test cases required to fully cover a method", but "it is
not a satisfactory measure of understandability". `CC` is a testability
measure, `Cog` a readability measure.

## How CC and Cog differ

The two scores often move together, but they react to different things:

| Code shape | CC | Cog | Example |
|---|---|---|---|
| Flat dispatch (`switch`, switch expression) | one per case or arm | 1 for the whole switch | a switch expression with 3 arms: CC 4, Cog 1 |
| Chain of the same operator | one per `&&` / `\|\|` | 1 per run | `a && b && c`: CC 3, Cog 1 |
| Nesting | one per structure | 1 + nesting level per structure | three nested `if`s: CC 4, Cog 1 + 2 + 3 = 6 |
| `else` / `else if` | `else if` counts, `else` does not | 1 each | `if / else if / else`: CC 3, Cog 3 |
| `and` / `or` patterns outside a switch arm | 0 | 1 per run | `x is A or B`: CC 1, Cog 1 |
| Recursion | 0 | 1 | a self-calling method |

So a high `CC` with a low `Cog` usually means flat, repetitive branching that
needs many tests but is easy to read. A `Cog` higher than `CC` means nesting.

## CRAP

CRAP combines `CC` with coverage. At 100% coverage it equals `CC`; with no
coverage it is `CC² + CC`. Because `CRAP >= CC` at any coverage, a CRAP limit
is also a hard limit on `CC`.

Published limits:

| Source | Limit | Notes |
|---|---|---|
| Savoia and Evans (crap4j) | 30 | Chosen "INITIALLY" after looking at examples and opinions. Meant to flag only "truly crappy" code. CC 30 fails even at 100% coverage. |
| crap4clj, crap4go (Uncle Bob) | bands 1–5 / 5–30 / 30+ | Advisory text only; no gate. |
| crap4java (Uncle Bob) | fails above 8.0 | CC 8 passes at 100% coverage; CC 9 never passes. |
| this repository | below 5 | Self-imposed standard. Allows CC 4 at most. |

Minimum coverage to stay below CRAP 5:

| CC | CRAP with no tests | Minimum coverage for CRAP < 5 |
|---|---|---|
| 1 | 2 | 0% |
| 2 | 6 | 9.1% |
| 3 | 12 | 39.4% |
| 4 | 20 | 60.3% |
| 5+ | 30+ | not possible |

## Cognitive complexity

No source gives a validated target for `Cog`:

- The whitepaper (v1.7) has no threshold at all. It claims the scores are
  fairer *relative* assessments, not absolute cut-offs.
- SonarQube's rule S3776 uses 15 per function in C#, Java, Python and
  JavaScript/TypeScript. The value is a rule default; no published reason is
  given for it.
- The only independent meta-analysis (Muñoz Barón, Wyrich, Wagner, ESEM 2020)
  found that higher `Cog` goes with longer comprehension time (r = 0.54) and
  harder subjective ratings, but it gives no threshold, because almost none of
  the studied code scored above 15. Its advice is to keep the score "as low
  as possible".

A rough reading, for orientation only:

| Cog | Reading |
|---|---|
| 0–5 | Flat or lightly nested. Typical for small, well-factored members. |
| 6–10 | Noticeable nesting or mixed conditions. Worth a look during review. |
| 11–15 | Hard to follow. Close to SonarQube's default limit. |
| above 15 | Fails SonarQube's default rule and `--cognitive-threshold` without a value. |

Use `Cog` per member, not summed per class. Every published limit (S3776,
CRAP) is per method, and the whitepaper allows sums only to compare classes
with each other.

## Reading the scores together

| CRAP | Cog | What it usually means | What to do |
|---|---|---|---|
| low | low | Simple and tested. | Nothing. |
| high | low | Many paths, little coverage, but flat code (for example a big switch). | Add tests. Refactoring for readability gains little. |
| low | high | Tested, but deeply nested. CRAP cannot see this. | Flatten: early returns, extracted conditions or helper methods. |
| high | high | Complex, nested and under-tested. | Add tests that pin the behavior, then flatten. |

## Targets for an agent loop

An agent loop that refactors until every member has CRAP < 5 already keeps
members small: `CC` is at most 4 and the member needs real coverage. It does
not stop nesting. With `CC` 4, three nested `if`s still score `Cog` 6, and the
loop has no reason to flatten them.

Suggested combination (a project choice, not a published standard):

```bash
crap4dotnet --cognitive-threshold 5   # plus: every row has CRAP < 5
```

- **CRAP < 5** keeps paths few and tested.
- **Cog ≤ 5** (`--cognitive-threshold 5` fails at 6 or more) rules out three
  levels of nesting and similar tangles that CRAP lets through. Two levels of
  nesting plus a flat condition (for example `if` inside `foreach`, plus one
  more `if`: 1 + 2 + 1 = 4) still pass.
- Under CRAP < 5, a `Cog` threshold of 15 never fails, so it adds nothing.
  It stays useful for code bases that do not also enforce a CRAP limit.

When you pick a threshold, run the tool with it once and look at what fails.
In this repository `Cog` goes up to 6 and most members score 0–4, so
`--cognitive-threshold 6` passes today and `5` fails the one member that
scores 6.

Things to watch in a loop:

- **Both metrics reward extracting methods.** That is usually good, but a
  loop can overdo it and produce many tiny methods with vague names. Review
  names, not only scores.
- **Local functions do not hide nesting.** A local function's `Cog` starts at
  the nesting depth where it is declared (ADR-0015), so moving nested code
  into a local function does not lower the score. Extracting it into a
  separate method does.
- **Coverage is only line coverage.** CRAP falls as coverage rises, even if
  the tests assert nothing. Pair the loop with meaningful assertions (for
  example mutation testing) if the score matters.
- **The gate checks `Cog` only.** Enforce the CRAP limit with a separate
  check on `.metrics/crap.json`; crap4dotnet has no CRAP gate (ADR-0014).
