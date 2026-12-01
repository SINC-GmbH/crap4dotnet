namespace Crap4Dotnet.Core.Tests;

public sealed class SolutionParserTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"crap4dotnet-solution-{Guid.NewGuid():N}");

    public SolutionParserTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void Slnx_ReadsProjectsFromAllFolders()
    {
        var slnx = Path.Combine(_directory, "App.slnx");
        File.WriteAllText(slnx, """
            <Solution>
              <Folder Name="/src/">
                <Project Path="src/App/App.csproj" />
              </Folder>
              <Project Path="tests\App.Tests\App.Tests.csproj" />
              <Project Path="tools/Script.fsproj" />
            </Solution>
            """);

        Assert.Equal(
            [Path.Combine(_directory, "src", "App", "App.csproj"), Path.Combine(_directory, "tests", "App.Tests", "App.Tests.csproj")],
            SolutionParser.GetProjectPaths(slnx));
    }

    [Fact]
    public void Slnx_WithoutProjects_ReturnsNoProjects()
    {
        var slnx = Path.Combine(_directory, "Empty.slnx");
        File.WriteAllText(slnx, "<Solution />");

        Assert.Empty(SolutionParser.GetProjectPaths(slnx));
    }

    [Fact]
    public void MalformedSlnx_FailsWithTheFileName()
    {
        var slnx = Path.Combine(_directory, "Broken.slnx");
        File.WriteAllText(slnx, "<Solution>");

        var exception = Assert.Throws<InvalidOperationException>(() => SolutionParser.GetProjectPaths(slnx));
        Assert.Contains("Broken.slnx", exception.Message);
    }
}
