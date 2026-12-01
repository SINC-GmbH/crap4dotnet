namespace Crap4Dotnet.Core.Tests;

[Collection("TestResults")]
public class DefaultOrchestrationTests
{
    private static string SolutionPath => RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureSolution.sln");

    private static string SolutionDirectory => Path.GetDirectoryName(SolutionPath)!;

    private static string FixtureCoberturaContent =>
        File.ReadAllText(RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml"));

    // The fake writes no report, so the run fails after the command; only
    // the command matters here, and the shared fixture folder stays untouched.
    [Fact]
    public void Run_WithoutCoverageCommand_NamesTheSolutionInTheDefaultCommand()
    {
        var runner = new FakeTestCommandRunner();

        var options = new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = false,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };

        try
        {
            Runner.Run(options, TextWriter.Null, TextWriter.Null, runner);

            Assert.Null(runner.LastTestCommand!.ShellCommand);
            Assert.Equal(["test", "FixtureSolution.sln", "--collect:XPlat Code Coverage"], runner.LastTestCommand.DotnetArguments);
        }
        finally
        {
            File.Delete(options.MetricsOutputPath);
        }
    }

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
            Assert.Equal("custom test command", runner.LastTestCommand!.ShellCommand);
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
    public void Run_NonZeroExitCode_WithCoverageReportProduced_StillUsesIt()
    {
        // dotnet test exits non-zero when any test fails, even though it still
        // writes a coverage.cobertura.xml for the tests that did run. A failing
        // test elsewhere in the suite shouldn't prevent reporting on coverage.
        var testResultsRoot = Path.Combine(SolutionDirectory, "FixtureApp", "TestResults");
        var runner = new FakeTestCommandRunner(exitCode: 1, onRun: _ =>
        {
            var runDir = Path.Combine(testResultsRoot, "run1");
            Directory.CreateDirectory(runDir);
            File.WriteAllText(Path.Combine(runDir, "coverage.cobertura.xml"), FixtureCoberturaContent);
        });

        var options = new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = false,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };

        var stdout = new StringWriter();
        var stderr = new StringWriter();

        try
        {
            var exitCode = Runner.Run(options, stdout, stderr, runner);

            Assert.Equal(0, exitCode);
            Assert.Contains("warning", stderr.ToString());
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
    public void Run_WithUseExistingCoverage_NeverInvokesCommandRunner()
    {
        var runner = new FakeTestCommandRunner(exitCode: 1);

        var options = new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = true,
            CoveragePaths = [RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml")],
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
    public void Run_WithMultipleDiscoveredCoberturaFiles_MergesThemInsteadOfPickingOnlyOne()
    {
        // Reproduces a solution with multiple test projects: one report
        // recorded everything as zero hits (e.g. a test project that drives
        // the code under test out-of-process, so Coverlet's in-process
        // instrumentation sees nothing), another recorded the same lines as
        // genuinely covered. The merged result must reflect the real hits,
        // not silently prefer whichever file happens to be "newest".
        var zeroHitsContent = System.Text.RegularExpressions.Regex.Replace(
            FixtureCoberturaContent, "hits=\"\\d+\"", "hits=\"0\"");

        var zeroDir = Path.Combine(SolutionDirectory, "FixtureApp.Tests", "TestResults", "zero-run");
        var realDir = Path.Combine(SolutionDirectory, "FixtureApp", "TestResults", "real-run");
        Directory.CreateDirectory(zeroDir);
        Directory.CreateDirectory(realDir);
        // Real report written first, zero-hits report written last (i.e. it
        // would be picked by a "just take the newest file" strategy) — the
        // merge must still surface the real coverage regardless of write order.
        File.WriteAllText(Path.Combine(realDir, "coverage.cobertura.xml"), FixtureCoberturaContent);
        File.WriteAllText(Path.Combine(zeroDir, "coverage.cobertura.xml"), zeroHitsContent);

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
            Assert.Contains("100", stdout.ToString()); // TrivialMethod, fully covered in the real report
        }
        finally
        {
            Directory.Delete(Path.Combine(SolutionDirectory, "FixtureApp.Tests", "TestResults"), recursive: true);
            Directory.Delete(Path.Combine(SolutionDirectory, "FixtureApp", "TestResults"), recursive: true);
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
