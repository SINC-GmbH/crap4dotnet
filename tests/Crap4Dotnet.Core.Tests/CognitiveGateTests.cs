namespace Crap4Dotnet.Core.Tests;

// Fixture cognitive scores: TrivialMethod 0, SingleIfMethod 1,
// Overload 0 and 1, BranchingProperty (get) 1.
public class CognitiveGateTests
{
    private sealed record RunResult(int ExitCode, string Stdout, string Stderr, string? Json);

    private static RunResult RunFixture(int? cognitiveThreshold, params string[] moduleFilters)
    {
        var metricsPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json");
        var options = new RunOptions
        {
            ProjectPaths = [RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureApp/FixtureApp.csproj")],
            UseExistingCoverage = true,
            CoveragePaths = [RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml")],
            MetricsOutputPath = metricsPath,
            ModuleFilters = moduleFilters,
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

    [Fact]
    public void NoThreshold_ExitsZero_AndReportsNoGate()
    {
        var result = RunFixture(cognitiveThreshold: null);

        Assert.Equal(0, result.ExitCode);
        Assert.DoesNotContain("cognitive complexity", result.Stderr);
    }

    [Fact]
    public void ScoreEqualToThreshold_Passes()
    {
        var result = RunFixture(cognitiveThreshold: 1);

        Assert.Equal(0, result.ExitCode);
        Assert.DoesNotContain("cognitive complexity", result.Stderr);
    }

    [Fact]
    public void ScoreAboveThreshold_ExitsTwo_ListsOffenders_AndStillWritesTheFullReport()
    {
        var result = RunFixture(cognitiveThreshold: 0);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("gate: FixtureApp.Widget.SingleIfMethod has cognitive complexity 1, above threshold 0 (FixtureApp/Widget.cs:10-18)", result.Stderr);
        Assert.Contains("gate: FixtureApp.Widget.BranchingProperty has cognitive complexity 1", result.Stderr);
        Assert.DoesNotContain("TrivialMethod has cognitive complexity", result.Stderr);
        Assert.Contains("TrivialMethod", result.Stdout);
        Assert.NotNull(result.Json);
        Assert.Contains("TrivialMethod", result.Json);
    }

    [Fact]
    public void ModuleFilters_ApplyBeforeTheGate()
    {
        var result = RunFixture(cognitiveThreshold: 0, "NoSuchModule");

        // Nothing is left to report, which is an error of its own, not a gate failure.
        Assert.Equal(1, result.ExitCode);
        Assert.DoesNotContain("gate:", result.Stderr);
    }
}
