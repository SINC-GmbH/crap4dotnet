namespace Crap4Dotnet.Core.Tests;

public sealed class DetectorTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"crap4dotnet-detect-{Guid.NewGuid():N}");

    public DetectorTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Theory]
    [InlineData("""<ItemGroup><PackageReference Include="TUnit" /></ItemGroup>""", true)]
    [InlineData("""<ItemGroup><PackageReference Include="TUnit.Core" Version="1.0.0" /></ItemGroup>""", true)]
    [InlineData("""<ItemGroup><PackageReference Include="xunit.v3" Version="4.0.4" /></ItemGroup>""", true)]
    [InlineData("""<PropertyGroup><IsTestProject>true</IsTestProject></PropertyGroup>""", true)]
    [InlineData("""<PropertyGroup><IsTestProject>false</IsTestProject></PropertyGroup>""", false)]
    [InlineData("""<ItemGroup><PackageReference Include="TUnit.Assertions" /></ItemGroup>""", false)]
    public void TestProjectDetector_RecognisesTUnitAndIsTestProject(string body, bool expected)
    {
        var csproj = Path.Combine(_directory, "Project.csproj");
        File.WriteAllText(csproj, $"""<Project Sdk="Microsoft.NET.Sdk">{body}</Project>""");

        Assert.Equal(expected, TestProjectDetector.IsTestProject(csproj));
    }

    [Fact]
    public void TestRunnerDetector_ReadsRunnerFromNearestGlobalJson()
    {
        var nested = Directory.CreateDirectory(Path.Combine(_directory, "a", "b")).FullName;
        File.WriteAllText(Path.Combine(_directory, "global.json"), """
            {
              // comments are allowed in global.json
              "sdk": { "version": "10.0.100" },
              "test": { "runner": "Microsoft.Testing.Platform" },
            }
            """);

        Assert.True(TestRunnerDetector.UsesMicrosoftTestingPlatform(nested));
    }

    [Fact]
    public void TestRunnerDetector_NearerGlobalJsonWithoutRunner_MeansVSTest()
    {
        var nested = Directory.CreateDirectory(Path.Combine(_directory, "a")).FullName;
        File.WriteAllText(Path.Combine(_directory, "global.json"), """{ "test": { "runner": "Microsoft.Testing.Platform" } }""");
        File.WriteAllText(Path.Combine(nested, "global.json"), """{ "sdk": { "version": "10.0.100" } }""");

        Assert.False(TestRunnerDetector.UsesMicrosoftTestingPlatform(nested));
    }

    [Fact]
    public void ConfigFile_ReadsExcludes()
    {
        File.WriteAllText(Path.Combine(_directory, ConfigFile.FileName), """{ "exclude": ["**/Migrations/**", "tests/**"] }""");

        Assert.Equal(["**/Migrations/**", "tests/**"], ConfigFile.ReadExcludes(_directory));
    }

    [Fact]
    public void ConfigFile_Missing_ReturnsNoExcludes()
    {
        Assert.Empty(ConfigFile.ReadExcludes(_directory));
    }

    [Fact]
    public void ConfigFile_UnknownProperty_FailsLoudly()
    {
        File.WriteAllText(Path.Combine(_directory, ConfigFile.FileName), """{ "excludes": ["tests/**"] }""");

        var exception = Assert.Throws<InvalidOperationException>(() => ConfigFile.ReadExcludes(_directory));
        Assert.Contains(ConfigFile.FileName, exception.Message);
    }
}
