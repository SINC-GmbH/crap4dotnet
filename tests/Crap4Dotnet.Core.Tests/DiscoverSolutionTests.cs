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
}
