namespace Crap4Dotnet.Core.Tests;

public class ProcessTestCommandRunnerTests
{
    [Fact]
    public void Run_SuccessfulCommand_ReturnsZero()
    {
        var runner = new ProcessTestCommandRunner();

        var exitCode = runner.Run("exit 0", Path.GetTempPath());

        Assert.Equal(0, exitCode);
    }

    [Fact]
    public void Run_FailingCommand_ReturnsItsExitCode()
    {
        var runner = new ProcessTestCommandRunner();

        var exitCode = runner.Run("exit 3", Path.GetTempPath());

        Assert.Equal(3, exitCode);
    }

    [Fact]
    public void Run_ExecutesInGivenWorkingDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"crap4dotnet-cwd-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var markerFile = Path.Combine(directory, "marker.txt");

        var runner = new ProcessTestCommandRunner();

        try
        {
            runner.Run("echo hi > marker.txt", directory);

            Assert.True(File.Exists(markerFile));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
