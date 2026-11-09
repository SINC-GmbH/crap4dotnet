namespace Crap4Dotnet.Core.Tests;

[Collection("TestResults")]
public class ProjectWithoutCoverageTests
{
    private static string SolutionPath => RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureSolution.sln");

    private static string SolutionDirectory => Path.GetDirectoryName(SolutionPath)!;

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

    private static (int ExitCode, string Stderr) RunWithCoverage(string coberturaContent)
    {
        var testResultsRoot = Path.Combine(SolutionDirectory, "FixtureApp", "TestResults");
        var runner = new FakeTestCommandRunner(exitCode: 0, onRun: _ =>
        {
            var runDir = Path.Combine(testResultsRoot, "run1");
            Directory.CreateDirectory(runDir);
            File.WriteAllText(Path.Combine(runDir, "coverage.cobertura.xml"), coberturaContent);
        });
        var options = new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = false,
            MetricsOutputPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json"),
        };
        var stderr = new StringWriter();

        try
        {
            var exitCode = Runner.Run(options, new StringWriter(), stderr, runner);
            return (exitCode, stderr.ToString());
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
    public void NonTestProjectWithoutAnyCoverageEntry_ExitsOne_NamingTheProject()
    {
        var result = RunWithCoverage(CoberturaForOtherFile);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("error: no coverage data found for project FixtureApp", result.Stderr);
    }

    [Fact]
    public void ProjectWithCoverageForOneFile_DoesNotTriggerTheError()
    {
        var result = RunWithCoverage(File.ReadAllText(RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml")));

        Assert.Equal(0, result.ExitCode);
        Assert.DoesNotContain("no coverage data found for project", result.Stderr);
    }

    [Fact]
    public void TestProjectsWithoutCoverage_NeverTriggerTheError()
    {
        var result = RunWithCoverage(File.ReadAllText(RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml")));

        Assert.DoesNotContain("FixtureApp.Tests", result.Stderr);
    }
}
