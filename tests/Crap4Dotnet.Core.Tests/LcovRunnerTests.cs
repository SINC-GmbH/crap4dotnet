namespace Crap4Dotnet.Core.Tests;

[Collection("TestResults")]
public class LcovRunnerTests
{
    [Fact]
    public void Run_WithLcov_ProducesSameReportShapeAsCobertura()
    {
        var projectPath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureApp/FixtureApp.csproj");
        var coberturaPath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml");
        var lcovPath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.lcov");

        var coberturaOptions = new RunOptions
        {
            ProjectPaths = [projectPath],
            UseExistingCoverage = true,
            CoveragePath = coberturaPath,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-cobertura-{Guid.NewGuid():N}.json"),
        };

        var lcovOptions = new RunOptions
        {
            ProjectPaths = [projectPath],
            UseExistingCoverage = true,
            LcovPath = lcovPath,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-lcov-{Guid.NewGuid():N}.json"),
        };

        var coberturaStdout = new StringWriter();
        var lcovStdout = new StringWriter();

        try
        {
            Runner.Run(coberturaOptions, coberturaStdout, TextWriter.Null);
            Runner.Run(lcovOptions, lcovStdout, TextWriter.Null);

            Assert.Equal(coberturaStdout.ToString(), lcovStdout.ToString());
            Assert.Equal(
                File.ReadAllText(coberturaOptions.MetricsOutputPath),
                File.ReadAllText(lcovOptions.MetricsOutputPath));
        }
        finally
        {
            File.Delete(coberturaOptions.MetricsOutputPath);
            File.Delete(lcovOptions.MetricsOutputPath);
        }
    }
}
