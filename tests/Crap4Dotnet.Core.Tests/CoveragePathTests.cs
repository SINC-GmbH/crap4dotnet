namespace Crap4Dotnet.Core.Tests;

public sealed class CoveragePathTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"crap4dotnet-coverage-{Guid.NewGuid():N}");

    public CoveragePathTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private (int ExitCode, string Stdout, string Stderr) Run(params string[] coveragePaths)
    {
        var options = new RunOptions
        {
            ProjectPaths = [RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureApp/FixtureApp.csproj")],
            UseExistingCoverage = true,
            CoveragePaths = coveragePaths,
            MetricsOutputPath = Path.Combine(_directory, "crap.json"),
        };

        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var exitCode = Runner.Run(options, stdout, stderr);
        return (exitCode, stdout.ToString(), stderr.ToString());
    }

    [Fact]
    public void Directory_IsSearchedForCoberturaReports()
    {
        var reports = Directory.CreateDirectory(Path.Combine(_directory, "reports", "nested")).FullName;
        File.Copy(RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml"), Path.Combine(reports, "unit.cobertura.xml"));

        var (exitCode, stdout, _) = Run(Path.Combine(_directory, "reports"));

        Assert.Equal(0, exitCode);
        Assert.Contains("SingleIfMethod", stdout);
    }

    [Fact]
    public void MissingPath_Fails()
    {
        var (exitCode, _, stderr) = Run(Path.Combine(_directory, "nope.xml"));

        Assert.Equal(1, exitCode);
        Assert.Contains("coverage path not found", stderr);
    }

    [Fact]
    public void DirectoryWithoutReports_Fails()
    {
        var (exitCode, _, stderr) = Run(_directory);

        Assert.Equal(1, exitCode);
        Assert.Contains("no *.cobertura.xml found in", stderr);
    }

    [Fact]
    public void EveryMissingPath_IsReported()
    {
        var first = Path.Combine(_directory, "first.xml");
        var second = Path.Combine(_directory, "second.xml");

        var (exitCode, _, stderr) = Run(first, second);

        Assert.Equal(1, exitCode);
        Assert.Contains($"coverage path not found: {first}", stderr);
        Assert.Contains($"coverage path not found: {second}", stderr);
    }

    [Fact]
    public void DirectoryWithoutReports_FailsAlongsideValidReport()
    {
        var empty = Directory.CreateDirectory(Path.Combine(_directory, "empty")).FullName;

        var (exitCode, _, stderr) = Run(RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml"), empty);

        Assert.Equal(1, exitCode);
        Assert.Contains($"no *.cobertura.xml found in {empty}", stderr);
    }
}
