namespace Crap4Dotnet.Core.Tests;

[Collection("TestResults")]
public class OutputAndMinCrapTests
{
    private sealed record RunResult(int ExitCode, string Stdout, string? Json);

    private static RunResult RunFixture(double? minCrap, int? cognitiveThreshold = null)
    {
        var metricsPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}", "out.json");
        var options = new RunOptions
        {
            ProjectPaths = [RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureApp/FixtureApp.csproj")],
            UseExistingCoverage = true,
            CoveragePath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml"),
            MetricsOutputPath = metricsPath,
            MinCrap = minCrap,
            CognitiveThreshold = cognitiveThreshold,
        };
        var stdout = new StringWriter();

        try
        {
            var exitCode = Runner.Run(options, stdout, TextWriter.Null);
            var json = File.Exists(metricsPath) ? File.ReadAllText(metricsPath) : null;
            return new RunResult(exitCode, stdout.ToString(), json);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(metricsPath)!, recursive: true);
        }
    }

    [Fact]
    public void CustomOutputPath_ReceivesTheReport()
    {
        var result = RunFixture(minCrap: null);

        Assert.NotNull(result.Json);
        Assert.Contains("TrivialMethod", result.Json);
    }

    [Fact]
    public void MinCrap_HidesLowScoresInTheTableOnly()
    {
        var all = RunFixture(minCrap: null);
        var filtered = RunFixture(minCrap: 1000);

        Assert.Contains("TrivialMethod", all.Stdout);
        Assert.DoesNotContain("TrivialMethod", filtered.Stdout);
        Assert.Equal(all.Json, filtered.Json);
    }

    [Fact]
    public void MinCrap_SummaryStillCountsHiddenMembers()
    {
        var filtered = RunFixture(minCrap: 1000);

        Assert.Equal("Members: 5", filtered.Stdout.TrimEnd().Split('\n').Last().Trim());
    }

    [Fact]
    public void MinCrap_DoesNotChangeGateResult()
    {
        var unfiltered = RunFixture(minCrap: null, cognitiveThreshold: 0);
        var filtered = RunFixture(minCrap: 1000, cognitiveThreshold: 0);

        Assert.Equal(2, unfiltered.ExitCode);
        Assert.Equal(unfiltered.ExitCode, filtered.ExitCode);
    }

    [Fact]
    public void MinCrap_KeepsEntriesWithoutCrapScore()
    {
        var coberturaWithoutCoverage = Path.Combine(Path.GetTempPath(), $"cov-{Guid.NewGuid():N}.xml");
        File.WriteAllText(coberturaWithoutCoverage, "<coverage><packages><package name=\"FixtureApp\"><classes><class name=\"FixtureApp.Widget\" filename=\"FixtureApp/Widget.cs\"><lines><line number=\"1\" hits=\"1\" branch=\"false\" /></lines></class></classes></package></packages></coverage>");
        var metricsPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json");
        var options = new RunOptions
        {
            ProjectPaths = [RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureApp/FixtureApp.csproj")],
            UseExistingCoverage = true,
            CoveragePath = coberturaWithoutCoverage,
            MetricsOutputPath = metricsPath,
            MinCrap = 1000,
        };
        var stdout = new StringWriter();

        try
        {
            Runner.Run(options, stdout, TextWriter.Null);

            Assert.Contains("TrivialMethod", stdout.ToString());
            Assert.Contains("N/A", stdout.ToString());
        }
        finally
        {
            File.Delete(coberturaWithoutCoverage);
            File.Delete(metricsPath);
        }
    }
}
