namespace Crap4Dotnet.Core.Tests;

// Builds a throwaway solution on disk shaped like a .NET 10 repo on
// Microsoft.Testing.Platform: .slnx only and a TUnit test project.
public sealed class SlnxSolutionTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"crap4dotnet-slnx-{Guid.NewGuid():N}");

    private string SolutionPath => Path.Combine(_root, "App.slnx");

    private string MetricsPath => Path.Combine(_root, "out", "crap.json");

    // Line 7 is the body of Widget.Method.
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
        WriteFile("tests/App.Tests/App.Tests.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><PackageReference Include="TUnit" /></ItemGroup>
            </Project>
            """);
        WriteFile("tests/App.Tests/WidgetTests.cs", "namespace App.Tests; public class WidgetTests { public void Test() { } }");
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
    public void Run_ExcludesTUnitProject()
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
        Assert.DoesNotContain("WidgetTests", json);
    }
}
