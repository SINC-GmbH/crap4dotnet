namespace Crap4Dotnet.Core.Tests;

[Collection("TestResults")]
public class CrapGateTests
{
    private sealed record RunResult(int ExitCode, string Stdout, string Stderr, string? Json);

    private static RunResult RunFixture(int? crapThreshold, int? cognitiveThreshold = null, params string[] moduleFilters)
    {
        var metricsPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json");
        var options = new RunOptions
        {
            ProjectPaths = [RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureApp/FixtureApp.csproj")],
            UseExistingCoverage = true,
            CoveragePath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml"),
            MetricsOutputPath = metricsPath,
            ModuleFilters = moduleFilters,
            CrapThreshold = crapThreshold,
            CognitiveThreshold = cognitiveThreshold,
        };
        var stdout = new StringWriter();
        var stderr = new StringWriter();

        try
        {
            var exitCode = Runner.Run(options, stdout, stderr);
            var json = File.Exists(metricsPath) ? File.ReadAllText(metricsPath) : null;
            return new RunResult(exitCode, stdout.ToString(), stderr.ToString(), json);
        }
        finally
        {
            File.Delete(metricsPath);
        }
    }

    // Fixture CRAP scores: SingleIfMethod, Overload (20-23) and
    // BranchingProperty 2.0625; TrivialMethod 1.0; second Overload has no
    // coverage and no score.
    [Fact]
    public void NoThreshold_ExitsZero_AndReportsNoGate()
    {
        var result = RunFixture(crapThreshold: null);

        Assert.Equal(0, result.ExitCode);
        Assert.DoesNotContain("CRAP score", result.Stderr);
    }

    [Fact]
    public void ScoreBelowThreshold_Passes()
    {
        var result = RunFixture(crapThreshold: 3);

        Assert.Equal(0, result.ExitCode);
        Assert.DoesNotContain("CRAP score", result.Stderr);
    }

    [Fact]
    public void ScoreEqualToThreshold_Passes()
    {
        var result = RunFixture(crapThreshold: 1, moduleFilters: "NoSuchModule");

        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public void ScoreAboveThreshold_ExitsTwo_ListsOffenders_AndStillWritesTheFullReport()
    {
        var result = RunFixture(crapThreshold: 2);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("gate: FixtureApp.Widget.SingleIfMethod has CRAP score 2.06, above threshold 2 (FixtureApp/Widget.cs:10-18)", result.Stderr);
        Assert.Contains("gate: FixtureApp.Widget.BranchingProperty has CRAP score 2.06", result.Stderr);
        Assert.DoesNotContain("TrivialMethod has CRAP score", result.Stderr);
        Assert.Contains("TrivialMethod", result.Stdout);
        Assert.NotNull(result.Json);
        Assert.Contains("TrivialMethod", result.Json);
    }

    [Fact]
    public void ScoreExactlyAtThreshold_Passes_AndJustAboveFails()
    {
        // TrivialMethod scores exactly 1.0; the others are above 1.
        var atLimit = RunFixture(crapThreshold: 1);

        Assert.Equal(2, atLimit.ExitCode);
        Assert.DoesNotContain("TrivialMethod has CRAP score", atLimit.Stderr);
    }

    [Fact]
    public void MemberWithoutCoverage_IsSkippedByTheGate()
    {
        var result = RunFixture(crapThreshold: 0);

        Assert.DoesNotContain("gate: FixtureApp.Widget.Overload has CRAP score N/A", result.Stderr);
        Assert.Equal(1, CountOccurrences(result.Stderr, "gate: FixtureApp.Widget.Overload "));
    }

    [Fact]
    public void CrapGateActive_EndsStderrWithTheCountOfSkippedMembers()
    {
        var result = RunFixture(crapThreshold: 30);

        Assert.Equal(0, result.ExitCode);
        Assert.EndsWith("gate: skipped 1 member without coverage data" + Environment.NewLine, result.Stderr);
    }

    [Fact]
    public void CrapGateOff_PrintsNoSkippedCount()
    {
        var result = RunFixture(crapThreshold: null);

        Assert.DoesNotContain("skipped", result.Stderr);
    }

    [Fact]
    public void CrapGateActive_NoMemberSkipped_PrintsNoSkippedCount()
    {
        var result = RunFixture(crapThreshold: 30, moduleFilters: "NoSuchModule");

        Assert.DoesNotContain("skipped", result.Stderr);
    }

    [Fact]
    public void MemberWithoutCoverage_ShowsNAInTableAndNullCoverageInJson()
    {
        var result = RunFixture(crapThreshold: 30);

        Assert.Contains("N/A", result.Stdout);
        Assert.Contains("\"coverage\": null", result.Json);
    }

    [Fact]
    public void BothGatesActive_ListsOffendersOfBoth_AndExitsTwo()
    {
        var result = RunFixture(crapThreshold: 2, cognitiveThreshold: 0);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("has CRAP score", result.Stderr);
        Assert.Contains("has cognitive complexity", result.Stderr);
    }

    [Fact]
    public void ModuleFilters_ApplyBeforeTheGate()
    {
        var result = RunFixture(crapThreshold: 0, moduleFilters: "NoSuchModule");

        Assert.Equal(0, result.ExitCode);
    }

    private static int CountOccurrences(string text, string needle) =>
        text.Split(needle).Length - 1;

    [Fact]
    public void Table_EndsWithMemberCount_WithoutGateCounts_WhenGateIsOff()
    {
        var result = RunFixture(crapThreshold: null);

        var summary = result.Stdout.TrimEnd().Split('\n').Last().Trim();
        Assert.Equal("Members: 5", summary);
    }

    [Fact]
    public void Table_SummaryShowsAboveLimitAndOffenderCounts_WhenGateIsOn()
    {
        var result = RunFixture(crapThreshold: 1);

        var summary = result.Stdout.TrimEnd().Split('\n').Last().Trim();
        Assert.Equal("Members: 5, above CRAP limit 1: 3, offenders: 3", summary);
    }
}
