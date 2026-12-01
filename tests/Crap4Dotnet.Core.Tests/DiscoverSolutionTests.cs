namespace Crap4Dotnet.Core.Tests;

public class DiscoverSolutionTests
{
    [Fact]
    public void SingleSolutionFile_IsDiscovered()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"crap4dotnet-discover-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var solutionPath = Path.Combine(directory, "Only.sln");
        File.WriteAllText(solutionPath, string.Empty);

        try
        {
            Assert.Equal(solutionPath, Runner.DiscoverSolution(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void NoSolutionFile_ReturnsNull()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"crap4dotnet-discover-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        try
        {
            Assert.Null(Runner.DiscoverSolution(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void MultipleSolutionFiles_ReturnsNull()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"crap4dotnet-discover-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "A.sln"), string.Empty);
        File.WriteAllText(Path.Combine(directory, "B.sln"), string.Empty);

        try
        {
            Assert.Null(Runner.DiscoverSolution(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SingleSlnxFile_IsDiscovered()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"crap4dotnet-discover-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var solutionPath = Path.Combine(directory, "Only.slnx");
        File.WriteAllText(solutionPath, "<Solution />");

        try
        {
            Assert.Equal(solutionPath, Runner.DiscoverSolution(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // `dotnet sln migrate` leaves the .sln next to the new .slnx.
    [Theory]
    [InlineData(new[] { "A.sln", "A.slnx" }, "A.slnx")]
    [InlineData(new[] { "A.SLN", "A.SLNX" }, "A.SLNX")]
    [InlineData(new[] { "A.sln", "a.SLNX" }, "a.SLNX")]
    [InlineData(new[] { "A.sln", "B.slnx" }, null)]
    [InlineData(new[] { "A.slnx", "B.slnx" }, null)]
    [InlineData(new[] { "A.sln", "A.slnx", "B.sln" }, null)]
    [InlineData(new[] { "A.sln", "A.sln.bak" }, "A.sln")]
    public void SeveralFiles_OnlyAMigratedPairResolves(string[] fileNames, string? expected)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"crap4dotnet-discover-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        foreach (var fileName in fileNames)
        {
            File.WriteAllText(Path.Combine(directory, fileName), string.Empty);
        }

        try
        {
            var discovered = Runner.DiscoverSolution(directory);

            Assert.Equal(expected, discovered is null ? null : Path.GetFileName(discovered));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
