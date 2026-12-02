namespace Crap4Dotnet.Core.Tests;

// Builds a throwaway solution on disk shaped like a .NET 10 repo on
// Microsoft.Testing.Platform: .slnx only, a TUnit test project, a helper
// project and EF-style migrations.
public sealed class SlnxSolutionTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"crap4dotnet-slnx-{Guid.NewGuid():N}");

    private string SolutionPath => Path.Combine(_root, "App.slnx");

    private string MetricsPath => Path.Combine(_root, "out", "crap.json");

    // Line 7 is the body of Widget.Method. FakeClock needs an entry, or the
    // helper project counts as a project without coverage (ADR-0016).
    private const string CoberturaContent = """
        <?xml version="1.0" encoding="utf-8"?>
        <coverage line-rate="1" branch-rate="1" version="1.9" timestamp="1700000000">
          <packages>
            <package name="App">
              <classes>
                <class name="App.Widget" filename="src/App/Widget.cs">
                  <lines>
                    <line number="7" hits="3" branch="false" />
                  </lines>
                </class>
                <class name="App.Testing.FakeClock" filename="tests/App.Testing/FakeClock.cs">
                  <lines>
                    <line number="1" hits="1" branch="false" />
                  </lines>
                </class>
              </classes>
            </package>
          </packages>
        </coverage>
        """;

    public SlnxSolutionTests()
    {
        WriteFile("App.slnx", """
            <Solution>
              <Folder Name="/src/">
                <Project Path="src/App/App.csproj" />
              </Folder>
              <Folder Name="/tests/">
                <Project Path="tests/App.Tests/App.Tests.csproj" />
                <Project Path="tests/App.Testing/App.Testing.csproj" />
              </Folder>
            </Solution>
            """);
        WriteFile("src/App/App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        WriteFile("src/App/Widget.cs", """
            namespace App;

            public class Widget
            {
                public int Method(int value)
                {
                    return value > 0 ? 1 : 0;
                }
            }
            """);
        WriteFile("src/App/Migrations/20261023145311_Init.cs", """
            namespace App.Migrations;

            public partial class Init
            {
                protected void Up(bool flag)
                {
                    if (flag) { }
                }
            }
            """);
        WriteFile("src/App/Migrations/20261023145311_Init.Designer.cs", """
            namespace App.Migrations;

            public partial class Init
            {
                protected void BuildTargetModel(bool flag)
                {
                    if (flag) { }
                }
            }
            """);
        WriteFile("tests/App.Tests/App.Tests.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><PackageReference Include="TUnit" /></ItemGroup>
            </Project>
            """);
        WriteFile("tests/App.Tests/WidgetTests.cs", "namespace App.Tests; public class WidgetTests { public void Test() { } }");
        WriteFile("tests/App.Testing/App.Testing.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        WriteFile("tests/App.Testing/FakeClock.cs", "namespace App.Testing; public class FakeClock { public int Now() { return 1; } }");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void WriteFile(string relativePath, string content)
    {
        var path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private FakeTestCommandRunner RunnerWritingMtpCoverage() => new(exitCode: 0, onRun: workingDirectory =>
        WriteFile(Path.Combine("TestResults", "crap4dotnet", $"{Guid.NewGuid()}.cobertura.xml"), CoberturaContent));

    private (int ExitCode, string Stdout, string Stderr) Run(RunOptions options, ITestCommandRunner? testCommandRunner = null)
    {
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var exitCode = Runner.Run(options, stdout, stderr, testCommandRunner);
        return (exitCode, stdout.ToString(), stderr.ToString());
    }

    [Fact]
    public void Run_UnderMicrosoftTestingPlatform_UsesCoverageSwitchAndGuidNamedReports()
    {
        WriteFile("global.json", """{ "test": { "runner": "Microsoft.Testing.Platform" } }""");
        var testCommandRunner = RunnerWritingMtpCoverage();

        var (exitCode, stdout, _) = Run(
            new RunOptions { SolutionPath = SolutionPath, UseExistingCoverage = false, MetricsOutputPath = MetricsPath },
            testCommandRunner);

        Assert.Equal(0, exitCode);
        Assert.Equal(
            "dotnet test --solution App.slnx --coverage --coverage-output-format cobertura --results-directory TestResults/crap4dotnet",
            testCommandRunner.LastCommand);
        Assert.Equal(_root, testCommandRunner.LastWorkingDirectory);
        Assert.Contains("100.0", stdout);
    }

    [Fact]
    public void Run_WithoutMtpRunner_KeepsVSTestCollectCommand()
    {
        var testCommandRunner = RunnerWritingMtpCoverage();

        Run(new RunOptions { SolutionPath = SolutionPath, UseExistingCoverage = false, MetricsOutputPath = MetricsPath }, testCommandRunner);

        Assert.Equal(["test", "App.slnx", "--collect:XPlat Code Coverage"], testCommandRunner.LastTestCommand!.DotnetArguments);
    }

    [Fact]
    public void Run_ExcludesTUnitProjectAndDesignerFile_ButReportsUnmarkedMigrationAndHelper()
    {
        WriteFile("coverage/a.cobertura.xml", CoberturaContent);

        var (exitCode, _, _) = Run(new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = true,
            CoveragePaths = [Path.Combine(_root, "coverage")],
            MetricsOutputPath = MetricsPath,
        });

        Assert.Equal(0, exitCode);
        var json = File.ReadAllText(MetricsPath);
        Assert.Contains("\"Widget\"", json);
        Assert.Contains("\"Up\"", json);
        Assert.Contains("\"FakeClock\"", json);
        Assert.DoesNotContain("BuildTargetModel", json);
        Assert.DoesNotContain("WidgetTests", json);
    }

    [Fact]
    public void Run_WithConfigFileAndExcludeOption_SkipsMatchingFilesAndProjects()
    {
        WriteFile(".crap4dotnet.json", """{ "exclude": ["**/Migrations/**"] }""");
        WriteFile("coverage/a.cobertura.xml", CoberturaContent);

        var (exitCode, _, stderr) = Run(new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = true,
            CoveragePaths = [Path.Combine(_root, "coverage", "a.cobertura.xml")],
            Excludes = ["tests/**"],
            MetricsOutputPath = MetricsPath,
        });

        Assert.Equal(0, exitCode);
        var json = File.ReadAllText(MetricsPath);
        Assert.Contains("\"Widget\"", json);
        Assert.DoesNotContain("\"Up\"", json);
        Assert.DoesNotContain("FakeClock", json);
        Assert.DoesNotContain("warning", stderr);
    }

    [Fact]
    public void Run_WithEveryProjectExcluded_FailsBeforeRunningTests()
    {
        var testCommandRunner = new FakeTestCommandRunner();

        var (exitCode, _, stderr) = Run(
            new RunOptions { SolutionPath = SolutionPath, UseExistingCoverage = false, Excludes = ["**"], MetricsOutputPath = MetricsPath },
            testCommandRunner);

        Assert.Equal(1, exitCode);
        Assert.Contains("error: no projects to analyze", stderr);
        Assert.Null(testCommandRunner.LastCommand);
    }

    [Fact]
    public void Run_WithNoMemberLeft_FailsWithoutWritingMetrics()
    {
        WriteFile("coverage/a.cobertura.xml", CoberturaContent);

        var (exitCode, _, stderr) = Run(new RunOptions
        {
            SolutionPath = SolutionPath,
            UseExistingCoverage = true,
            CoveragePaths = [Path.Combine(_root, "coverage")],
            ModuleFilters = ["NoSuchModule"],
            MetricsOutputPath = MetricsPath,
        });

        Assert.Equal(1, exitCode);
        Assert.Contains("error: no members to report", stderr);
        Assert.False(File.Exists(MetricsPath));
    }
}
