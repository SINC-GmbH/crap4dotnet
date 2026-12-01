namespace Crap4Dotnet.Core.Tests;

[Collection("TestResults")]
public class RunnerTests
{
    [Fact]
    public void Run_AgainstFixture_ProducesReportAndMetricsFile()
    {
        var projectPath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureApp/FixtureApp.csproj");
        var coveragePath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml");
        var metricsPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json");

        var options = new RunOptions
        {
            ProjectPaths = [projectPath],
            UseExistingCoverage = true,
            CoveragePath = coveragePath,
            MetricsOutputPath = metricsPath,
        };

        var stdout = new StringWriter();
        var stderr = new StringWriter();

        try
        {
            var exitCode = Runner.Run(options, stdout, stderr);

            Assert.Equal(0, exitCode);

            var table = stdout.ToString();
            Assert.False(string.IsNullOrWhiteSpace(table));
            Assert.Contains("TrivialMethod", table);
            Assert.Contains("SingleIfMethod", table);
            Assert.Contains("N/A", table);
            Assert.Contains("Cog", table);

            Assert.Contains("Overload", stderr.ToString());

            Assert.True(File.Exists(metricsPath));
            var json = File.ReadAllText(metricsPath);
            Assert.Contains("\"entries\"", json);
            Assert.Contains("TrivialMethod", json);
            Assert.Contains("\"cognitiveComplexity\"", json);
        }
        finally
        {
            if (File.Exists(metricsPath))
            {
                File.Delete(metricsPath);
            }
        }
    }
}
