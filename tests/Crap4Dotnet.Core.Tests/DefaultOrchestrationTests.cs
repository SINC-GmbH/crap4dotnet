namespace Crap4Dotnet.Core.Tests;

public class DefaultOrchestrationTests
{
    private static string SolutionPath => RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureSolution.sln");

    private static string SolutionDirectory => Path.GetDirectoryName(SolutionPath)!;

    private static string FixtureCoberturaContent =>
        File.ReadAllText(RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml"));

    [Fact]
    public void Run_ByDefault_InvokesConfiguredCommandAndUsesDiscoveredCoverage()
    {
        var testResultsRoot = Path.Combine(SolutionDirectory, "FixtureApp", "TestResults");
        var runner = new FakeTestCommandRunner(exitCode: 0, onRun: _ =>
        {
            var runDir = Path.Combine(testResultsRoot, "run1");
            Directory.CreateDirectory(runDir);
            File.WriteAllText(Path.Combine(runDir, "coverage.cobertura.xml"), FixtureCoberturaContent);
        });

        var options = new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = false,
            CoverageCommand = "custom test command",
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };

        var stdout = new StringWriter();

        try
        {
            var exitCode = Runner.Run(options, stdout, TextWriter.Null, runner);

            Assert.Equal(0, exitCode);
            Assert.Equal("custom test command", runner.LastCommand);
            Assert.Contains("TrivialMethod", stdout.ToString());
            Assert.True(File.Exists(options.MetricsOutputPath));
        }
        finally
        {
            if (Directory.Exists(testResultsRoot))
            {
                Directory.Delete(testResultsRoot, recursive: true);
            }

            File.Delete(options.MetricsOutputPath);
        }
    }

    [Fact]
    public void Run_DeletesStaleCoverageOutput_BeforeRunningCommand()
    {
        var testResultsRoot = Path.Combine(SolutionDirectory, "FixtureApp", "TestResults");
        var staleDir = Path.Combine(testResultsRoot, "stale");
        Directory.CreateDirectory(staleDir);
        File.WriteAllText(Path.Combine(staleDir, "coverage.cobertura.xml"), "stale");

        var staleDirExistedDuringRun = true;

        var runner = new FakeTestCommandRunner(exitCode: 0, onRun: _ =>
        {
            staleDirExistedDuringRun = Directory.Exists(staleDir);
            var freshDir = Path.Combine(testResultsRoot, "fresh");
            Directory.CreateDirectory(freshDir);
            File.WriteAllText(Path.Combine(freshDir, "coverage.cobertura.xml"), FixtureCoberturaContent);
        });

        var options = new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = false,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };

        try
        {
            Runner.Run(options, new StringWriter(), TextWriter.Null, runner);

            Assert.False(staleDirExistedDuringRun);
        }
        finally
        {
            if (Directory.Exists(testResultsRoot))
            {
                Directory.Delete(testResultsRoot, recursive: true);
            }

            File.Delete(options.MetricsOutputPath);
        }
    }

    [Fact]
    public void Run_NonZeroExitCode_AbortsBeforeWritingMetrics()
    {
        var runner = new FakeTestCommandRunner(exitCode: 1);

        var options = new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = false,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };

        var stderr = new StringWriter();

        var exitCode = Runner.Run(options, new StringWriter(), stderr, runner);

        Assert.NotEqual(0, exitCode);
        Assert.Contains("error", stderr.ToString());
        Assert.False(File.Exists(options.MetricsOutputPath));
    }

    [Fact]
    public void Run_WithUseExistingCoverage_NeverInvokesCommandRunner()
    {
        var runner = new FakeTestCommandRunner(exitCode: 1);

        var options = new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = true,
            CoveragePath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml"),
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };

        try
        {
            var exitCode = Runner.Run(options, new StringWriter(), TextWriter.Null, runner);

            Assert.Equal(0, exitCode);
            Assert.Null(runner.LastCommand);
        }
        finally
        {
            File.Delete(options.MetricsOutputPath);
        }
    }

    [Fact]
    public void Run_WithUseExistingCoverage_AndNoExplicitPath_FallsBackToNewestDiscoveredCoberturaFile()
    {
        var testResultsRoot = Path.Combine(SolutionDirectory, "FixtureApp", "TestResults");
        var runDir = Path.Combine(testResultsRoot, "manual-run");
        Directory.CreateDirectory(runDir);
        File.WriteAllText(Path.Combine(runDir, "coverage.cobertura.xml"), FixtureCoberturaContent);

        var runner = new FakeTestCommandRunner(exitCode: 1); // must never be invoked

        var options = new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = true,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };

        var stdout = new StringWriter();

        try
        {
            var exitCode = Runner.Run(options, stdout, TextWriter.Null, runner);

            Assert.Equal(0, exitCode);
            Assert.Null(runner.LastCommand);
            Assert.Contains("TrivialMethod", stdout.ToString());
        }
        finally
        {
            Directory.Delete(testResultsRoot, recursive: true);
            File.Delete(options.MetricsOutputPath);
        }
    }

    [Fact]
    public void Run_WithUseExistingCoverage_AndNoDiscoverableFile_FailsWithClearError()
    {
        var runner = new FakeTestCommandRunner(exitCode: 1);

        var options = new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = true,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };

        var stderr = new StringWriter();

        var exitCode = Runner.Run(options, new StringWriter(), stderr, runner);

        Assert.NotEqual(0, exitCode);
        Assert.Contains("error", stderr.ToString());
        Assert.False(File.Exists(options.MetricsOutputPath));
    }
}
