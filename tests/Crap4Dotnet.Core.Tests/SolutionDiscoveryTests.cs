namespace Crap4Dotnet.Core.Tests;

[Collection("TestResults")]
public class SolutionDiscoveryTests
{
    private static string SolutionPath => RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureSolution.sln");
    private static string CoveragePath => RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml");

    [Fact]
    public void Run_AgainstSolution_ExcludesTestProject()
    {
        var options = new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = true,
            CoveragePath = CoveragePath,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };

        var stdout = new StringWriter();

        try
        {
            Runner.Run(options, stdout, TextWriter.Null);

            var table = stdout.ToString();
            Assert.Contains("TrivialMethod", table);
            Assert.DoesNotContain("WidgetTests", table);
        }
        finally
        {
            File.Delete(options.MetricsOutputPath);
        }
    }

    [Fact]
    public void Run_WithModuleFilter_NarrowsResultSet()
    {
        var matchingOptions = new RunOptions
        {
            SolutionPath = SolutionPath,
            ModuleFilters = ["FixtureApp"],
            UseExistingCoverage = true,
            CoveragePath = CoveragePath,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };

        var nonMatchingOptions = new RunOptions
        {
            SolutionPath = SolutionPath,
            ModuleFilters = ["NoSuchModule"],
            UseExistingCoverage = true,
            CoveragePath = CoveragePath,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };

        var matchingStdout = new StringWriter();
        var nonMatchingStdout = new StringWriter();

        try
        {
            Runner.Run(matchingOptions, matchingStdout, TextWriter.Null);
            Runner.Run(nonMatchingOptions, nonMatchingStdout, TextWriter.Null);

            Assert.Contains("TrivialMethod", matchingStdout.ToString());
            Assert.DoesNotContain("TrivialMethod", nonMatchingStdout.ToString());
        }
        finally
        {
            File.Delete(matchingOptions.MetricsOutputPath);
            File.Delete(nonMatchingOptions.MetricsOutputPath);
        }
    }
}
