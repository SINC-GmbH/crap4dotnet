namespace Crap4Dotnet.Core.Tests;

// Each test gets its own copy of the fixture solution: the runner deletes and
// the fake command writes TestResults folders in the solution folder.
public sealed class ProjectWithoutCoverageTests : IDisposable
{
    private readonly FixtureCopy _fixture = new();

    public void Dispose() => _fixture.Dispose();

    private const string CoberturaForOtherFile = """
        <?xml version="1.0" encoding="UTF-8"?>
        <coverage line-rate="1" branch-rate="1" version="1.9" timestamp="1700000000">
          <packages>
            <package name="Other">
              <classes>
                <class name="Other.Thing" filename="Other/Thing.cs">
                  <lines><line number="3" hits="1" branch="false" /></lines>
                </class>
              </classes>
            </package>
          </packages>
        </coverage>
        """;

    private (int ExitCode, string Stderr) RunWithCoverage(string coberturaContent)
    {
        var runner = new FakeTestCommandRunner(exitCode: 0, onRun: _ =>
        {
            var runDir = Path.Combine(_fixture.Root, "FixtureApp", "TestResults", "run1");
            Directory.CreateDirectory(runDir);
            File.WriteAllText(Path.Combine(runDir, "coverage.cobertura.xml"), coberturaContent);
        });
        var options = new RunOptions
        {
            SolutionPath = _fixture.SolutionPath,
            UseExistingCoverage = false,
            MetricsOutputPath = _fixture.MetricsPath,
        };
        var stderr = new StringWriter();

        var exitCode = Runner.Run(options, new StringWriter(), stderr, runner);
        return (exitCode, stderr.ToString());
    }

    [Fact]
    public void NonTestProjectWithoutAnyCoverageEntry_ExitsOne_NamingTheProject()
    {
        var result = RunWithCoverage(CoberturaForOtherFile);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("error: no coverage data found for project FixtureApp", result.Stderr);
    }

    [Fact]
    public void ProjectWithCoverageForOneFile_DoesNotTriggerTheError()
    {
        var result = RunWithCoverage(File.ReadAllText(_fixture.CoberturaPath));

        Assert.Equal(0, result.ExitCode);
        Assert.DoesNotContain("no coverage data found for project", result.Stderr);
    }

    [Fact]
    public void TestProjectsWithoutCoverage_NeverTriggerTheError()
    {
        var result = RunWithCoverage(File.ReadAllText(_fixture.CoberturaPath));

        Assert.DoesNotContain("FixtureApp.Tests", result.Stderr);
    }
}
