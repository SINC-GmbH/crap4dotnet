using System.Globalization;

namespace Crap4Dotnet.Core.Tests;

[Collection("TestResults")]
public class BaselineTests
{
    private sealed record RunResult(int ExitCode, string Stdout, string Stderr);

    // Fixture CRAP scores: SingleIfMethod, Overload (first) and
    // BranchingProperty 2.0625; TrivialMethod 1.0; second Overload has no score.
    private static RunResult RunWithBaseline(int threshold, string? baselineContent, string? coveragePath = null)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "baseline.json");
        if (baselineContent is not null)
        {
            File.WriteAllText(path, baselineContent);
        }

        var options = new RunOptions
        {
            ProjectPaths = [RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureApp/FixtureApp.csproj")],
            UseExistingCoverage = true,
            CoveragePath = coveragePath ?? RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml"),
            MetricsOutputPath = Path.Combine(directory, "after.json"),
            CrapThreshold = threshold,
            BaselinePath = path,
        };
        var stdout = new StringWriter();
        var stderr = new StringWriter();

        try
        {
            return new RunResult(Runner.Run(options, stdout, stderr), stdout.ToString(), stderr.ToString());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string Entry(string name, double? crap) =>
        $$"""{ "name": "{{name}}", "namespace": "FixtureApp", "typeName": "Widget", "complexity": 1, "cognitiveComplexity": 0, "coverage": null, "crap": {{(crap is { } c ? c.ToString(CultureInfo.InvariantCulture) : "null")}}, "filePath": "x.cs", "line": 1 }""";

    private static string Baseline(params string[] entries) =>
        $$"""{ "entries": [ {{string.Join(", ", entries)}} ] }""";

    private static string FullBaseline(double single, double overload, double property, double trivial) =>
        Baseline(Entry("SingleIfMethod", single), Entry("Overload", overload), Entry("BranchingProperty", property), Entry("TrivialMethod", trivial));

    [Fact]
    public void MissingBaselineFile_ExitsOne_WithMessage()
    {
        var result = RunWithBaseline(1, baselineContent: null);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("error: cannot read baseline", result.Stderr);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "other": 1 }""")]
    [InlineData("[]")]
    public void InvalidBaselineFile_ExitsOne_WithMessage(string content)
    {
        var result = RunWithBaseline(1, content);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("error: invalid baseline", result.Stderr);
    }

    [Fact]
    public void EqualScoresAboveLimit_Pass()
    {
        var result = RunWithBaseline(1, FullBaseline(2.0625, 2.0625, 2.0625, 1.0));

        Assert.Equal(0, result.ExitCode);
        Assert.DoesNotContain("CRAP score", result.Stderr);
    }

    [Fact]
    public void BetterScoresAboveLimit_Pass()
    {
        var result = RunWithBaseline(1, FullBaseline(9, 9, 9, 9));

        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public void WorseExistingMemberAboveLimit_IsAnOffender_WithFileAndLine()
    {
        var result = RunWithBaseline(1, FullBaseline(1.5, 2.0625, 2.0625, 1.0));

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("gate: FixtureApp.Widget.SingleIfMethod has CRAP score 2.06, above threshold 1 (FixtureApp/Widget.cs:10-18)", result.Stderr);
        Assert.DoesNotContain("BranchingProperty has CRAP score", result.Stderr);
    }

    [Fact]
    public void WorseExistingMemberStayingAtOrUnderLimit_Passes()
    {
        var result = RunWithBaseline(3, FullBaseline(1.0, 1.0, 1.0, 1.0));

        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public void NewMemberAboveLimit_IsAnOffender()
    {
        var result = RunWithBaseline(1, Baseline(Entry("SingleIfMethod", 2.0625), Entry("Overload", 2.0625), Entry("TrivialMethod", 1.0)));

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("BranchingProperty has CRAP score", result.Stderr);
        Assert.DoesNotContain("SingleIfMethod has CRAP score", result.Stderr);
    }

    [Fact]
    public void NewMemberAtOrUnderLimit_Passes()
    {
        var result = RunWithBaseline(3, Baseline());

        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public void RemovedMembersInBaseline_AreIgnored()
    {
        var result = RunWithBaseline(1, Baseline(
            Entry("SingleIfMethod", 2.0625), Entry("Overload", 2.0625), Entry("BranchingProperty", 2.0625), Entry("TrivialMethod", 1.0),
            Entry("Gone", 99)));

        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public void BaselineEntryWithoutScore_TreatsCurrentScoreAboveLimitAsNew()
    {
        var result = RunWithBaseline(1, Baseline(
            Entry("SingleIfMethod", null), Entry("Overload", 2.0625), Entry("BranchingProperty", 2.0625), Entry("TrivialMethod", 1.0)));

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("SingleIfMethod has CRAP score", result.Stderr);
        Assert.DoesNotContain("BranchingProperty has CRAP score", result.Stderr);
    }

    [Fact]
    public void BaselineEntryWithoutScore_PassesWhenCurrentScoreIsUnderLimit()
    {
        var result = RunWithBaseline(3, Baseline(
            Entry("SingleIfMethod", null), Entry("Overload", null), Entry("BranchingProperty", null), Entry("TrivialMethod", null)));

        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public void SiblingOverloadThatDidNotGetWorse_IsNotFlagged()
    {
        // First Overload is uncovered here (CRAP 2.0), second keeps 2.0625.
        // Baseline worst for the key is 1.5, so only the worst overload offends.
        var coverage = WriteCoverageWithUncoveredFirstOverload();
        var result = RunWithBaseline(1, Baseline(
            Entry("SingleIfMethod", 2.0625), Entry("BranchingProperty", 2.0625), Entry("TrivialMethod", 1.0),
            Entry("Overload", 1.5)), coverage);

        Assert.Equal(2, result.ExitCode);
        Assert.Equal(1, CountOccurrences(result.Stderr, "Widget.Overload has CRAP score"));
        Assert.Contains("Widget.Overload has CRAP score 2.06", result.Stderr);
        Assert.Contains("offenders: 1", result.Stdout);
    }

    private static int CountOccurrences(string text, string value) =>
        text.Split(value).Length - 1;

    private static string WriteCoverageWithUncoveredFirstOverload()
    {
        var original = File.ReadAllText(RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml"));
        var path = Path.Combine(Path.GetTempPath(), $"crap-cov-{Guid.NewGuid():N}.xml");
        File.WriteAllText(path, original.Replace(
            "<!-- Overload(int value): intentionally no coverage data at all -> unresolvable/N/A -->",
            "<line number=\"22\" hits=\"0\" branch=\"false\" />"));
        return path;
    }

    [Fact]
    public void Overloads_AreComparedByTheirWorstScorePerKey()
    {
        // Baseline worst Overload is 5; current worst is 2.06, so it passes.
        var passing = RunWithBaseline(1, Baseline(
            Entry("SingleIfMethod", 2.0625), Entry("BranchingProperty", 2.0625), Entry("TrivialMethod", 1.0),
            Entry("Overload", 5), Entry("Overload", null)));
        // Baseline worst Overload is 1.5; current worst is 2.06, so it offends.
        var failing = RunWithBaseline(1, Baseline(
            Entry("SingleIfMethod", 2.0625), Entry("BranchingProperty", 2.0625), Entry("TrivialMethod", 1.0),
            Entry("Overload", 1.5), Entry("Overload", 1.2)));

        Assert.Equal(0, passing.ExitCode);
        Assert.Equal(2, failing.ExitCode);
        Assert.Contains("Widget.Overload has CRAP score", failing.Stderr);
    }

    [Fact]
    public void SummaryOffenderCount_FollowsTheBaselineFilter()
    {
        var result = RunWithBaseline(1, FullBaseline(1.5, 2.0625, 2.0625, 1.0));

        Assert.Contains("offenders: 1", result.Stdout);
    }
}
