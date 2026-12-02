namespace Crap4Dotnet.Core.Tests;

// Each test gets its own copy of the fixture solution: the runner deletes and
// the fake commands write TestResults folders in the solution folder.
public sealed class DefaultOrchestrationTests : IDisposable
{
    private readonly FixtureCopy _fixture = new();

    public void Dispose() => _fixture.Dispose();

    private string FixtureCoberturaContent => File.ReadAllText(_fixture.CoberturaPath);

    private RunOptions Options(bool useExistingCoverage, string? coverageCommand = null, string? coveragePath = null) => new()
    {
        SolutionPath = _fixture.SolutionPath,
        UseExistingCoverage = useExistingCoverage,
        CoverageCommand = coverageCommand,
        CoveragePaths = coveragePath is null ? [] : [coveragePath],
        MetricsOutputPath = _fixture.MetricsPath,
    };

    private string WriteReport(string projectFolder, string runFolder, string content)
    {
        var runDirectory = Path.Combine(_fixture.Root, projectFolder, "TestResults", runFolder);
        Directory.CreateDirectory(runDirectory);
        File.WriteAllText(Path.Combine(runDirectory, "coverage.cobertura.xml"), content);
        return runDirectory;
    }

    // The fake writes no report, so the run fails after the command; only the command matters here.
    [Fact]
    public void Run_WithoutCoverageCommand_NamesTheSolutionInTheDefaultCommand()
    {
        var runner = new FakeTestCommandRunner();

        Runner.Run(Options(useExistingCoverage: false), TextWriter.Null, TextWriter.Null, runner);

        Assert.Null(runner.LastTestCommand!.ShellCommand);
        Assert.Equal(["test", "FixtureSolution.sln", "--collect:XPlat Code Coverage"], runner.LastTestCommand.DotnetArguments);
    }

    [Fact]
    public void Run_ByDefault_InvokesConfiguredCommandAndUsesDiscoveredCoverage()
    {
        var runner = new FakeTestCommandRunner(exitCode: 0, onRun: _ => WriteReport("FixtureApp", "run1", FixtureCoberturaContent));
        var stdout = new StringWriter();

        var exitCode = Runner.Run(Options(useExistingCoverage: false, coverageCommand: "custom test command"), stdout, TextWriter.Null, runner);

        Assert.Equal(0, exitCode);
        Assert.Equal("custom test command", runner.LastTestCommand!.ShellCommand);
        Assert.Contains("TrivialMethod", stdout.ToString());
        Assert.True(File.Exists(_fixture.MetricsPath));
    }

    [Fact]
    public void Run_DeletesStaleCoverageOutput_BeforeRunningCommand()
    {
        var staleDirectory = WriteReport("FixtureApp", "stale", "stale");
        var staleDirExistedDuringRun = true;
        var runner = new FakeTestCommandRunner(exitCode: 0, onRun: _ =>
        {
            staleDirExistedDuringRun = Directory.Exists(staleDirectory);
            WriteReport("FixtureApp", "fresh", FixtureCoberturaContent);
        });

        Runner.Run(Options(useExistingCoverage: false), new StringWriter(), TextWriter.Null, runner);

        Assert.False(staleDirExistedDuringRun);
    }

    [Fact]
    public void Run_NonZeroExitCode_AbortsBeforeWritingMetrics()
    {
        var runner = new FakeTestCommandRunner(exitCode: 1);
        var stderr = new StringWriter();

        var exitCode = Runner.Run(Options(useExistingCoverage: false), new StringWriter(), stderr, runner);

        Assert.NotEqual(0, exitCode);
        Assert.Contains("error", stderr.ToString());
        Assert.False(File.Exists(_fixture.MetricsPath));
    }

    [Fact]
    public void Run_NonZeroExitCode_WithCoverageReportProduced_StillUsesIt()
    {
        // dotnet test exits non-zero when any test fails, even though it still
        // writes a coverage.cobertura.xml for the tests that did run. A failing
        // test elsewhere in the suite shouldn't prevent reporting on coverage.
        var runner = new FakeTestCommandRunner(exitCode: 1, onRun: _ => WriteReport("FixtureApp", "run1", FixtureCoberturaContent));
        var stdout = new StringWriter();
        var stderr = new StringWriter();

        var exitCode = Runner.Run(Options(useExistingCoverage: false), stdout, stderr, runner);

        Assert.Equal(0, exitCode);
        Assert.Contains("warning", stderr.ToString());
        Assert.Contains("TrivialMethod", stdout.ToString());
        Assert.True(File.Exists(_fixture.MetricsPath));
    }

    [Fact]
    public void Run_WithUseExistingCoverage_NeverInvokesCommandRunner()
    {
        var runner = new FakeTestCommandRunner(exitCode: 1);

        var exitCode = Runner.Run(Options(useExistingCoverage: true, coveragePath: _fixture.CoberturaPath), new StringWriter(), TextWriter.Null, runner);

        Assert.Equal(0, exitCode);
        Assert.Null(runner.LastCommand);
    }

    [Fact]
    public void Run_WithUseExistingCoverage_AndNoExplicitPath_FallsBackToNewestDiscoveredCoberturaFile()
    {
        WriteReport("FixtureApp", "manual-run", FixtureCoberturaContent);
        var runner = new FakeTestCommandRunner(exitCode: 1); // must never be invoked
        var stdout = new StringWriter();

        var exitCode = Runner.Run(Options(useExistingCoverage: true), stdout, TextWriter.Null, runner);

        Assert.Equal(0, exitCode);
        Assert.Null(runner.LastCommand);
        Assert.Contains("TrivialMethod", stdout.ToString());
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

        // Real report written first, zero-hits report written last (i.e. it
        // would be picked by a "just take the newest file" strategy) — the
        // merge must still surface the real coverage regardless of write order.
        WriteReport("FixtureApp", "real-run", FixtureCoberturaContent);
        WriteReport("FixtureApp.Tests", "zero-run", zeroHitsContent);

        var runner = new FakeTestCommandRunner(exitCode: 1); // must never be invoked
        var stdout = new StringWriter();

        var exitCode = Runner.Run(Options(useExistingCoverage: true), stdout, TextWriter.Null, runner);

        Assert.Equal(0, exitCode);
        Assert.Contains("100", stdout.ToString()); // TrivialMethod, fully covered in the real report
    }

    [Fact]
    public void Run_WithUseExistingCoverage_AndNoDiscoverableFile_FailsWithClearError()
    {
        var runner = new FakeTestCommandRunner(exitCode: 1);
        var stderr = new StringWriter();

        var exitCode = Runner.Run(Options(useExistingCoverage: true), new StringWriter(), stderr, runner);

        Assert.NotEqual(0, exitCode);
        Assert.Contains("error", stderr.ToString());
        Assert.False(File.Exists(_fixture.MetricsPath));
    }
}
