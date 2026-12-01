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
            new SlnxSolutionParser().GetProjectPaths(slnx));
    }

    [Fact]
    public void Slnx_WithoutProjects_ReturnsNoProjects()
    {
        var slnx = Path.Combine(_directory, "Empty.slnx");
        File.WriteAllText(slnx, "<Solution />");

        Assert.Empty(new SlnxSolutionParser().GetProjectPaths(slnx));
    }

    [Fact]
    public void MalformedSlnx_FailsWithTheFileName()
    {
        var slnx = Path.Combine(_directory, "Broken.slnx");
        File.WriteAllText(slnx, "<Solution>");

        var exception = Assert.Throws<InvalidOperationException>(() => new SlnxSolutionParser().GetProjectPaths(slnx));
        Assert.Contains("Broken.slnx", exception.Message);
    }

    [Fact]
    public void Sln_ReadsCsprojProjectLines()
    {
        var sln = Path.Combine(_directory, "App.sln");
        File.WriteAllText(sln, """
            Microsoft Visual Studio Solution File, Format Version 12.00
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "App", "src\App\App.csproj", "{11111111-1111-1111-1111-111111111111}"
            EndProject
            Project("{F2A71F9B-5D33-465A-A702-920D77279786}") = "Script", "tools\Script.fsproj", "{22222222-2222-2222-2222-222222222222}"
            EndProject
            """);

        Assert.Equal([Path.Combine(_directory, "src", "App", "App.csproj")], new SlnSolutionParser().GetProjectPaths(sln));
    }

    [Theory]
    [InlineData("App.sln", typeof(SlnSolutionParser))]
    [InlineData("App.slnx", typeof(SlnxSolutionParser))]
    [InlineData("App.SLNX", typeof(SlnxSolutionParser))]
    public void For_PicksTheParserByExtension(string fileName, Type expected)
    {
        Assert.IsType(expected, SolutionParser.For(fileName));
    }
}
