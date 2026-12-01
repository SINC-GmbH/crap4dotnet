namespace Crap4Dotnet.Cli.Tests;

public class CliTests
{
    private static string RepoRoot => RepoPaths.Resolve(".");

    [Fact]
    public void Help_PrintsUsageListingEveryOption()
    {
        var result = CliInvoker.Run(RepoRoot, "--help");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("-h, --help", result.Stdout);
        Assert.Contains("-p, --project", result.Stdout);
        Assert.Contains("-s, --solution", result.Stdout);
        Assert.Contains("--use-existing-coverage", result.Stdout);
        Assert.Contains("--coverage-path", result.Stdout);
        Assert.Contains("--lcov", result.Stdout);
        Assert.Contains("--coverage-command", result.Stdout);
        Assert.Contains("--cognitive-threshold [n]", result.Stdout);
        Assert.Contains("module-filter", result.Stdout);
    }

    [Fact]
    public void UnknownOption_FailsWithClearError_NotStackTrace()
    {
        var result = CliInvoker.Run(RepoRoot, "--bogus");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("unknown option", result.Stderr);
        Assert.DoesNotContain("at Crap4Dotnet", result.Stderr);
    }

    [Fact]
    public void MissingOptionValue_FailsWithClearError()
    {
        var result = CliInvoker.Run(RepoRoot, "-p");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("missing value", result.Stderr);
    }

    [Fact]
    public void ConflictingCoverageOptions_FailWithClearError()
    {
        var result = CliInvoker.Run(
            RepoRoot,
            "-p", "x.csproj",
            "--use-existing-coverage",
            "--coverage-path", "a.xml",
            "--lcov", "b.lcov");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("mutually exclusive", result.Stderr);
    }

    [Fact]
    public void CoveragePath_WithoutUseExistingCoverageOrCoverageCommand_FailsWithClearError()
    {
        var result = CliInvoker.Run(RepoRoot, "-p", "x.csproj", "--coverage-path", "a.xml");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("require --use-existing-coverage or --coverage-command", result.Stderr);
    }

    [Fact]
    public void Run_AgainstFixtureSolution_ProducesReportAndSupportsModuleFilters()
    {
        var solutionPath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureSolution.sln");
        var coveragePath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml");
        var metricsPath = Path.Combine(Path.GetTempPath(), $"crap-cli-{Guid.NewGuid():N}.json");

        try
        {
            var result = CliInvoker.Run(
                Path.GetDirectoryName(metricsPath)!,
                "-s", solutionPath,
                "--use-existing-coverage",
                "--coverage-path", coveragePath,
                "FixtureApp");

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("TrivialMethod", result.Stdout);

            var noMatchResult = CliInvoker.Run(
                Path.GetDirectoryName(metricsPath)!,
                "-s", solutionPath,
                "--use-existing-coverage",
                "--coverage-path", coveragePath,
                "NoSuchModule");

            Assert.Equal(1, noMatchResult.ExitCode);
            Assert.DoesNotContain("TrivialMethod", noMatchResult.Stdout);
            Assert.Contains("error: no members to report", noMatchResult.Stderr);
        }
        finally
        {
            var metrics = Path.Combine(Path.GetDirectoryName(metricsPath)!, ".metrics", "crap.json");
            if (File.Exists(metrics))
            {
                File.Delete(metrics);
            }
        }
    }
}
