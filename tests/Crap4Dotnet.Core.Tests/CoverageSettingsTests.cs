namespace Crap4Dotnet.Core.Tests;

public sealed class CoverageSettingsTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"crap4dotnet-settings-{Guid.NewGuid():N}.xml");

    public void Dispose() => File.Delete(_path);

    private CoverageSettings Load(string xml)
    {
        File.WriteAllText(_path, xml);
        return CoverageSettings.Load(_path);
    }

    private const string OrbitSettings = """
        <?xml version="1.0" encoding="utf-8"?>
        <Configuration>
          <CodeCoverage>
            <ModulePaths>
              <Include><ModulePath>.*[\\/]Orbit\.[^\\/]*\.dll$</ModulePath></Include>
              <Exclude>
                <ModulePath>.*[\\/]Orbit\.[^\\/]*Tests\.dll$</ModulePath>
                <ModulePath>.*[\\/]Orbit\.AppHost\.dll$</ModulePath>
              </Exclude>
            </ModulePaths>
            <Sources><Exclude><Source>.*[\\/]Migrations[\\/].*</Source></Exclude></Sources>
          </CodeCoverage>
        </Configuration>
        """;

    [Theory]
    [InlineData(@"D:\repo\artifacts\bin\Orbit.Api\debug\Orbit.Api.dll", true)]
    [InlineData(@"D:\repo\artifacts\bin\Orbit.AppHost\debug\Orbit.AppHost.dll", false)]
    [InlineData(@"D:\repo\artifacts\bin\Orbit.Api.Tests\debug\Orbit.Api.Tests.dll", false)]
    [InlineData(@"D:\repo\src\Other\bin\Other.dll", false)]
    [InlineData("/repo/artifacts/bin/orbit.domain/debug/ORBIT.DOMAIN.DLL", true)]
    public void ModulePaths_IncludeThenExclude_IgnoringCase(string modulePath, bool expected)
    {
        Assert.Equal(expected, Load(OrbitSettings).IncludesModule(modulePath));
    }

    [Fact]
    public void NoModulePaths_IncludesEveryModule()
    {
        var settings = Load("<Configuration><CodeCoverage><Sources /></CodeCoverage></Configuration>");

        Assert.True(settings.IncludesModule(@"D:\repo\bin\Anything.dll"));
    }

    [Fact]
    public void RunSettingsFile_IsReadFromDataCollectorConfiguration()
    {
        var settings = Load("""
            <RunSettings><DataCollectionRunSettings><DataCollectors>
              <DataCollector friendlyName="Code Coverage"><Configuration><CodeCoverage>
                <ModulePaths><Exclude><ModulePath>.*Generated\.dll$</ModulePath></Exclude></ModulePaths>
              </CodeCoverage></Configuration></DataCollector>
            </DataCollectors></DataCollectionRunSettings></RunSettings>
            """);

        Assert.False(settings.IncludesModule("/repo/bin/Api.Generated.dll"));
    }

    [Fact]
    public void InvalidRegexOrMissingCodeCoverage_FailsWithPath()
    {
        var invalid = Assert.Throws<InvalidOperationException>(() =>
            Load("<Configuration><CodeCoverage><ModulePaths><Exclude><ModulePath>(</ModulePath></Exclude></ModulePaths></CodeCoverage></Configuration>"));
        Assert.Contains(_path, invalid.Message);

        var missing = Assert.Throws<InvalidOperationException>(() => Load("<Configuration />"));
        Assert.Contains(_path, missing.Message);
    }

    [Fact]
    public void MsBuildTargetPathResolver_ReturnsTheProjectsAssemblyPath()
    {
        var projectPath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureApp/FixtureApp.csproj");

        var targetPath = new MsBuildTargetPathResolver().Resolve(projectPath);

        Assert.NotNull(targetPath);
        Assert.EndsWith($"{Path.DirectorySeparatorChar}FixtureApp.dll", targetPath);
        Assert.True(Path.IsPathRooted(targetPath));
    }

    [Fact]
    public void MsBuildTargetPathResolver_MultiTargetingProject_UsesTheFirstTargetFramework()
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"crap4dotnet-multi-{Guid.NewGuid():N}")).FullName;
        var projectPath = Path.Combine(directory, "Multi.csproj");
        File.WriteAllText(projectPath, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFrameworks>net10.0;net9.0</TargetFrameworks></PropertyGroup>
            </Project>
            """);

        try
        {
            var targetPath = new MsBuildTargetPathResolver().Resolve(projectPath);

            Assert.NotNull(targetPath);
            Assert.EndsWith(Path.Combine("net10.0", "Multi.dll"), targetPath);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
