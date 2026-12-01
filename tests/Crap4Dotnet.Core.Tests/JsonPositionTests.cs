using System.Text.Json;

namespace Crap4Dotnet.Core.Tests;

[Collection("TestResults")]
public class JsonPositionTests
{
    private static List<JsonElement> RunFixtureEntries()
    {
        var metricsPath = Path.Combine(Path.GetTempPath(), $"crap-{Guid.NewGuid():N}.json");
        var options = new RunOptions
        {
            SolutionPath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/FixtureSolution.sln"),
            UseExistingCoverage = true,
            CoveragePath = RepoPaths.Resolve("tests/fixtures/FixtureSolution/coverage.cobertura.xml"),
            MetricsOutputPath = metricsPath,
        };

        try
        {
            Runner.Run(options, TextWriter.Null, TextWriter.Null);
            using var document = JsonDocument.Parse(File.ReadAllText(metricsPath));
            return document.RootElement.GetProperty("entries").EnumerateArray().Select(e => e.Clone()).ToList();
        }
        finally
        {
            File.Delete(metricsPath);
        }
    }

    [Fact]
    public void EveryEntry_HasSolutionRelativeForwardSlashFilePath_AndStartLine()
    {
        var entries = RunFixtureEntries();

        var single = entries.Single(e => e.GetProperty("name").GetString() == "SingleIfMethod");
        Assert.Equal("FixtureApp/Widget.cs", single.GetProperty("filePath").GetString());
        Assert.Equal(10, single.GetProperty("line").GetInt32());
        Assert.All(entries, e =>
        {
            Assert.DoesNotContain('\\', e.GetProperty("filePath").GetString()!);
            Assert.True(e.GetProperty("line").GetInt32() > 0);
        });
    }

    [Fact]
    public void Overloads_AreSeparateEntries_DifferingByLine()
    {
        var overloads = RunFixtureEntries().Where(e => e.GetProperty("name").GetString() == "Overload").ToList();

        Assert.Equal(2, overloads.Count);
        Assert.Equal(2, overloads.Select(e => e.GetProperty("line").GetInt32()).Distinct().Count());
    }
}
