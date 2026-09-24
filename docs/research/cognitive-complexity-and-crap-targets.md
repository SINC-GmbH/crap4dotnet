# Cognitive Complexity and CRAP: thresholds and intended use

Research date: 2026-09-24. All claims below are taken from primary sources
(the whitepaper, rule source code, the authors' own posts and READMEs). Where
a source could not be reached, this is stated.

## Question

1. What does SonarSource's Cognitive Complexity whitepaper (G. Ann Campbell,
   v1.7) say about thresholds, method-level vs. aggregate use, and the
   relation to Cyclomatic Complexity? Does it cite empirical validation?
2. What is the default threshold of SonarQube rule S3776 per language, and
   does sonar-dotnet have a separate threshold for property accessors?
3. What does the empirical study by Muñoz Barón, Wyrich and Wagner (2020)
   find?
4. Which CRAP threshold do Alberto Savoia (crap4j) and Robert C. Martin
   (crap4clj, crap4java, crap4go) give, why, and which CC/coverage
   combinations does it allow?

## Summary

- The whitepaper (v1.7, 29 August 2023) gives **no threshold or target
  value**. It also cites **no empirical validation**; its only reference is
  McCabe 1976.
- The whitepaper says Cyclomatic Complexity "accurately calculates the
  minimum number of test cases required to fully cover a method" but is "not
  a satisfactory measure of understandability". Cognitive Complexity is
  designed for method scores first, and, because a method costs nothing by
  itself, also for class and application aggregates.
- The threshold of 15 comes from the rule implementations, not the
  whitepaper: `DefaultThreshold = 15` in sonar-dotnet (C#/VB.NET), and 15 in
  sonar-java, sonar-python and SonarJS (JS/TS).
- sonar-dotnet declares `DefaultPropertyThreshold = 3` for properties and
  accessors, but the comparison in the current code uses `Threshold` (15);
  the property threshold only appears in the issue message.
- Muñoz Barón et al. (ESEM 2020) found that Cognitive Complexity correlates
  with comprehension time (r = 0.54) and with subjective difficulty ratings,
  with mixed results for correctness. They explicitly give **no threshold
  recommendation**, because almost all snippets they studied scored at or
  below 15. Their advice: keep it "as low as possible".
- Savoia and Evans set a CRAP threshold of **30** "INITIALLY", after looking
  at their own and open-source code "and listened to a LOT of opinions". It
  allows CC 5 with no tests, but at CC 30 even 100% coverage does not help.
- Uncle Bob's crap4clj and crap4go only document advisory bands (1-5 low,
  5-30 moderate, 30+ high) and have no gate. crap4java fails when the maximum
  CRAP is `> 8.0`.
- CRAP < 5 bounds CC to at most 4, and only at high coverage for CC 3-4.

## Findings

### 1. Cognitive Complexity whitepaper (v1.7)

Source: <https://www.sonarsource.com/docs/CognitiveComplexity.pdf>
(downloaded 2026-09-24; cover reads "29 August 2023, Version 1.7"; the
change log says v1.7 only updated branding and layout).

**Thresholds.** The whitepaper contains no threshold, limit or target value.
A full-text search for "threshold", "recommend", "limit", "empirical",
"survey" and "research" finds nothing. The only numbers are worked example
scores (for example `sumOfPrimes` = 7, `getWords` = 1).

**Relation to Cyclomatic Complexity.** From the abstract:

> "Cyclomatic Complexity was initially formulated as a measurement of the
> 'testability and maintainability' of the control flow of a module. While it
> excels at measuring the former, its underlying mathematical model is
> unsatisfactory at producing a value that measures the latter."

From the introduction:

> "while it accurately calculates the minimum number of test cases required
> to fully cover a method, it is not a satisfactory measure of
> understandability. This is because methods with equal Cyclomatic Complexity
> do not necessarily present equal difficulty to the maintainer"

It also says Cyclomatic Complexity misses modern constructs (try/catch,
lambdas) and that "Cyclomatic Complexity is of little use above the method
level", because every method scores at least 1 and application scores
correlate with lines of code.

**Method vs. aggregate use.** The metric "applies equally to files and
classes, and to methods, procedures, functions" (terminology note). The
primary goal is method-level:

> "Cognitive Complexity was formulated with the primary goal of calculating
> method scores that more accurately reflect methods' relative
> understandability, and with secondary goals of addressing modern language
> constructs and producing metrics that are valuable above the method level."

Aggregation is justified because a method has no base cost:

> "because Cognitive Complexity does not increment for the method structure,
> aggregate numbers become useful. Now you can tell the difference between a
> domain class - one with a large number of simple getters and setters - and
> one that contains a complex control flow"

Note the word "relative": the paper claims fairer *relative* assessments, not
absolute cut-off values.

**Empirical validation.** None in v1.7. The conclusion says scores "strike
programmers as fairer relative assessments", which is a claim about developer
perception, not a cited study. The reference list has one entry: McCabe, "A
Complexity Measure", IEEE TSE 1976. A separate paper by the same author
(Campbell, "Cognitive Complexity: An Overview and Evaluation", TechDebt 2018,
<https://doi.org/10.1145/3194164.3194186>) contains an acceptance study; it
was not retrieved here (ACM paywall). Muñoz Barón et al. summarize it (see
question 3).

### 2. Rule S3776 default thresholds

rules.sonarsource.com could not be reached (DNS lookup failed from this
environment). The values below come from the rule source code on each
repository's default branch (fetched 2026-09-24).

| Language | Repository and file | Default |
|---|---|---|
| C#, VB.NET | sonar-dotnet `analyzers/src/SonarAnalyzer.Core/Rules/CognitiveComplexityBase.cs` (HEAD `d5d1a77`) | `DefaultThreshold = 15`, `DefaultPropertyThreshold = 3` |
| Java | sonar-java `java-checks/src/main/java/org/sonar/java/checks/CognitiveComplexityMethodCheck.java` (HEAD `06926c7`) | `DEFAULT_MAX = 15` |
| Python | sonar-python `python-checks/src/main/java/org/sonar/python/checks/CognitiveComplexityFunctionCheck.java` (HEAD `ac0740e`) | `DEFAULT_THRESHOLD = 15` |
| JavaScript, TypeScript | SonarJS `packages/analysis/src/jsts/rules/S3776/rule.ts` and `config.ts` (HEAD `85a7f3c`) | `DEFAULT_THRESHOLD = 15` |

Other languages (PHP, Go, Kotlin, and so on) were not checked.

sonar-dotnet details:

```csharp
private const int DefaultThreshold = 15;
private const int DefaultPropertyThreshold = 3;
[RuleParameter("threshold", ..., "The maximum authorized complexity.", DefaultThreshold)]
[RuleParameter("propertyThreshold", ..., "The maximum authorized complexity in a property.", DefaultPropertyThreshold)]
```

The C# rule passes `PropertyThreshold` for expression-bodied properties and
for get/set/init/add/remove accessors, and `Threshold` for methods,
constructors, destructors, operators, fields, static local functions and
top-level statements. However, the base class compares against the property,
not the parameter:

```csharp
if (metric.Complexity > Threshold)   // not `threshold`
```

So in the current code an accessor is reported only above 15, while the
message would say "to the 3 allowed". The rule's unit tests set both
thresholds to 0, so they do not detect this. This agrees with the existing
note in ADR-0015 ("a property threshold of 3, which in practice is not
applied").

Other facts from sonar-dotnet: the descriptor is created with
`isEnabledByDefault: false` (so it is off in a plain Roslyn analyzer setup),
but `S3776` is listed in `analyzers/rspec/cs/Sonar_way_profile.json`. The
rule metadata (`S3776.json`) sets severity Critical, and remediation
"Linear with offset", 5 min offset plus 1 min "per complexity point over the
threshold". The C# rule description does not justify the value 15.

### 3. Muñoz Barón, Wyrich, Wagner (2020)

Source: "An Empirical Validation of Cognitive Complexity as a Measure of
Source Code Understandability", ESEM '20,
<https://arxiv.org/abs/2007.12520> (PDF read in full),
DOI <https://doi.org/10.1145/3382494.3410636>, data at
<https://zenodo.org/records/3949828>.

I did not find a SonarSource page that links this study: the whitepaper does
not cite it, and neither the S3776 rule description nor the SonarSource
resource page showed a link in a text search. So it is not "linked by
SonarSource" as far as this research could verify.

**Method.** Systematic literature search for studies that measured code
understandability with human participants; 10 studies, 427 snippets, about
24,000 evaluations; SonarQube computed the scores; random-effects
meta-analysis of correlations.

**Results** (random-effects pooled correlation, 95% CI):

| Proxy for understandability | Pooled r | Reading |
|---|---|---|
| Comprehension time (9 studies, 327 snippets) | 0.54 [0.24; 0.75] | higher Cog, longer time |
| Correctness (6 studies) | -0.13 [-0.45; 0.21] | mixed, not significant |
| Subjective ratings (4 studies) | -0.29 [-0.49; -0.06] | higher Cog, rated harder |
| Composite time + correctness (6 studies) | 0.40 [0.11; 0.62] | higher Cog, harder |
| Physiological (fMRI, 1 study) | 0.00 [-0.37; 0.37] | no correlation |

Heterogeneity is high for time (I² = 85%), correctness (79%) and composite
(78%).

Abstract conclusion: "It is the first validated and solely code-based metric
which is able to reflect at least some aspects of code understandability."

**Thresholds.** From section 5.2 (Limitations):

> "almost all of them were of relatively low Cognitive Complexity. Only two
> of the studies included code snippets with a value greater than 15, which
> is the default threshold in SonarQube for reporting on too complex
> functions. The correlations that were found are still meaningful, but we
> have little information about how well the metric works for higher values
> of Cognitive Complexity and accordingly no recommendation for a meaningful
> threshold."

From section 5.3 (Implications):

> "Future work will have to investigate what an appropriate threshold value
> could be. Until then the recommendation is to keep Cognitive Complexity of
> a code snippet as low as possible."

The paper also summarizes Campbell's TechDebt 2018 evaluation: across 22
open-source projects on SonarCloud, the metric had "a 77% acceptance rate"
(teams fixed flagged code), which Muñoz Barón et al. note is not a validation
of understandability.

### 4. CRAP thresholds

**Formula** (Savoia, Part 2,
<https://www.artima.com/weblogs/viewpost.jsp?thread=210575>):

> "C.R.A.P.(m) = comp(m)^2 * (1 – cov(m)/100)^3 + comp(m)"

At 100% coverage it reduces to `comp(m)`; at 0% to `comp(m)^2 + comp(m)`.
Part 2 promised a later discussion of "Is there a threshold where a piece of
code turns into crappy code?".

**Threshold 30** (Savoia, "The Code C.R.A.P. Metric Hits the Fan -
Introducing the crap4j Plug-in",
<https://www.artima.com/weblogs/viewpost.jsp?thread=215899>):

> "Bob Evans and I have looked at a lot of examples (using our code and many
> open source projects) and listened to a LOT of opinions. After much debate,
> we decided to INITIALLY use a CRAP score of 30 as the threshold for
> crappiness."

The post's table of coverage "required to be below CRAPpy threshold":

| CC | Coverage required |
|---|---|
| 0-5 | 0% |
| 10 | 42% |
| 15 | 57% |
| 20 | 71% |
| 25 | 80% |
| 30 | 100% |
| 31+ | "No amount of testing will keep methods this complex out of CRAP territory." |

Rationale for the generous value:

> "we believe that the CRAP metric will be more useful if it highlights the
> truly crappy and risky code, not just the code that could be made better by
> refactoring or adding some tests."

The post also says "we don't recommend having zero tests – even for simple
methods of complexity 5 and below". At project level, crap4j reports the
percentage of methods "with a CRAP score of 30 or higher" and allows "up to
5% crappy methods" (a value the authors themselves call generous).

Boundary note (analysis): the table and the "30 or higher" rule disagree at
the edges. CC 5 at 0% gives exactly 30, and CC 30 at 100% gives exactly 30;
both count as crappy under "30 or higher". So under a strict "< 30" reading,
CC 30 is never acceptable and CC 5 needs some coverage.

**Uncle Bob's tools** (READMEs and source on GitHub, fetched 2026-09-24):

- crap4clj (<https://github.com/unclebob/crap4clj>, HEAD `e90be2e`) and
  crap4go (<https://github.com/unclebob/crap4go>, HEAD `bee16db`): README
  table "1-5 Low — clean code / 5-30 Moderate — refactor or add tests / 30+
  High — complex and under-tested". No reason is given for the bands, and
  there is no gate or score-dependent exit code.
- crap4java (<https://github.com/unclebob/crap4java>, HEAD `69b5612`): README
  exit code "`2` CRAP threshold exceeded (`> 8.0`)"; `spec.md` says "The CRAP
  threshold shall be `8.0`"; source `CliApplication.thresholdExceeded`
  returns `Double.compare(max, 8.0) > 0`. No reason for 8 is given. Under
  this gate, CC 8 at 100% coverage passes, CC 9 never passes.

**What CRAP < 5 implies** (computed from the formula; minimum coverage for
CRAP strictly below 5):

| CC | CRAP at 0% | Minimum coverage for CRAP < 5 |
|---|---|---|
| 1 | 2 | 0% |
| 2 | 6 | 9.1% |
| 3 | 12 | 39.4% |
| 4 | 20 | 60.3% |
| 5+ | 30+ | impossible (CRAP >= CC >= 5) |

Because CRAP >= CC at any coverage, CRAP < 5 means CC <= 4. For comparison,
under a threshold of 30 the minimum coverages are 41.5% (CC 10), 59.5%
(CC 15), 70.8% (CC 20), 80.0% (CC 25), which match Savoia's table.

## Implications for a per-member agent-loop target

*This section is analysis. It is not a claim made by any of the sources.*

- **No source gives a validated target below 15.** SonarSource's 15 is a
  rule default without published justification, and the only meta-analysis
  says it cannot recommend a threshold because its data rarely went above
  15. Any lower target is a project choice, and the honest source-backed
  guidance is "as low as possible".
- **CRAP < 5 already bounds Cog in practice.** CC <= 4 means at most 3
  decision points. Cognitive Complexity can still exceed CC through nesting
  increments (for example three nested `if` statements score 1+2+3 = 6 with
  CC 4), and it can be lower (a `switch` with many cases scores 1). So CC <= 4
  does not fix a Cog ceiling, but it keeps most members small. This matches
  what the repo shows: maximum Cog 6, most members 0-4.
- **A Cog target in the range 4-6 would be consistent with current code.** A
  gate at `--cognitive-threshold 6` would pass the current code (the gate
  fails only above the threshold); a gate at 5 would fail the members that
  score 6. Either would mainly catch nesting that CRAP cannot see.
  A target of 15 would never trigger in this repo while CRAP < 5 holds, so
  it adds no signal here, though it remains the familiar default for other
  users (ADR-0014).
- **The two metrics do different work, as the whitepaper intends.** CC (via
  CRAP) measures testability, "the minimum number of test cases"; Cog
  measures understandability. For an agent loop, CRAP pushes toward fewer
  paths and more tests; a low Cog target pushes toward flatter code (early
  returns, extracted conditions), which CRAP does not reward.
- **Use Cog per member, not summed.** The whitepaper allows aggregation for
  *relative* class comparison, but every source threshold (S3776, CRAP) is
  per method. A per-member target is the source-aligned choice.
- **Do not copy the property threshold of 3 as a precedent.** sonar-dotnet
  declares it but does not apply it.

## Sources

- G. Ann Campbell, "Cognitive Complexity: a new way of measuring
  understandability", SonarSource, v1.7, 29 August 2023:
  <https://www.sonarsource.com/docs/CognitiveComplexity.pdf>
- sonar-dotnet, `CognitiveComplexityBase.cs`, `CSharp/Rules/CognitiveComplexity.cs`,
  `rspec/cs/S3776.json`, `rspec/cs/S3776.html`, `rspec/cs/Sonar_way_profile.json`:
  <https://github.com/SonarSource/sonar-dotnet/tree/master/analyzers>
- sonar-java, `CognitiveComplexityMethodCheck.java`:
  <https://github.com/SonarSource/sonar-java/blob/master/java-checks/src/main/java/org/sonar/java/checks/CognitiveComplexityMethodCheck.java>
- sonar-python, `CognitiveComplexityFunctionCheck.java`:
  <https://github.com/SonarSource/sonar-python/blob/master/python-checks/src/main/java/org/sonar/python/checks/CognitiveComplexityFunctionCheck.java>
- SonarJS, rule S3776:
  <https://github.com/SonarSource/SonarJS/tree/master/packages/analysis/src/jsts/rules/S3776>
- rules.sonarsource.com, RSPEC-3776: <https://rules.sonarsource.com/csharp/RSPEC-3776/>
  (not reachable from this environment)
- M. Muñoz Barón, M. Wyrich, S. Wagner, "An Empirical Validation of
  Cognitive Complexity as a Measure of Source Code Understandability",
  ESEM 2020: <https://arxiv.org/abs/2007.12520>
- G. A. Campbell, "Cognitive Complexity: An Overview and Evaluation",
  TechDebt 2018: <https://doi.org/10.1145/3194164.3194186> (not retrieved;
  cited through Muñoz Barón et al.)
- A. Savoia, "Pardon My French, But This Code Is C.R.A.P. (2)":
  <https://www.artima.com/weblogs/viewpost.jsp?thread=210575>
- A. Savoia, "The Code C.R.A.P. Metric Hits the Fan - Introducing the crap4j
  Plug-in": <https://www.artima.com/weblogs/viewpost.jsp?thread=215899>
- R. C. Martin, crap4clj: <https://github.com/unclebob/crap4clj>
- R. C. Martin, crap4java (README, `spec.md`, `src/crap4java/CliApplication.java`):
  <https://github.com/unclebob/crap4java>
- R. C. Martin, crap4go: <https://github.com/unclebob/crap4go>
