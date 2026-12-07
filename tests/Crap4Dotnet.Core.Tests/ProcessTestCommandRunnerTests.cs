using System.Text;

namespace Crap4Dotnet.Core.Tests;

public class ProcessTestCommandRunnerTests
{
    [Fact]
    public void Run_SuccessfulCommand_ReturnsZero()
    {
        var runner = new ProcessTestCommandRunner();

        var exitCode = runner.Run(TestCommand.Shell("exit 0"), Path.GetTempPath());

        Assert.Equal(0, exitCode);
    }

    [Fact]
    public void Run_FailingCommand_ReturnsItsExitCode()
    {
        var runner = new ProcessTestCommandRunner();

        var exitCode = runner.Run(TestCommand.Shell("exit 3"), Path.GetTempPath());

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
            runner.Run(TestCommand.Shell("echo hi > marker.txt"), directory);

            Assert.True(File.Exists(markerFile));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // The command line must reach the shell with its quotes intact.
    [Fact]
    public void Run_ShellCommandWithQuotedArgument_KeepsTheQuotes()
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"crap4dotnet-quote-{Guid.NewGuid():N}")).FullName;
        File.WriteAllText(Path.Combine(directory, "a b.txt"), "x");
        var command = OperatingSystem.IsWindows() ? "type \"a b.txt\" > copy.txt" : "cat \"a b.txt\" > copy.txt";

        try
        {
            var exitCode = new ProcessTestCommandRunner().Run(TestCommand.Shell(command), directory);

            Assert.Equal(0, exitCode);
            Assert.Equal("x", File.ReadAllText(Path.Combine(directory, "copy.txt")).Trim());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Run_DotnetCommand_StartsDotnetWithSeparateArguments()
    {
        var exitCode = new ProcessTestCommandRunner().Run(TestCommand.Dotnet("--version"), Path.GetTempPath());

        Assert.Equal(0, exitCode);
    }

    [Fact]
    public void Run_CopiesCommandStdoutToGivenStream()
    {
        var output = new MemoryStream();

        new ProcessTestCommandRunner(output).Run(TestCommand.Shell("echo from-the-child"), Path.GetTempPath());

        Assert.Contains("from-the-child", Encoding.UTF8.GetString(output.ToArray()));
    }

    // Progress bars redraw with a lone \r, and the child's encoding is unknown: copy bytes, never lines.
    [Fact]
    public void Run_CopiesCommandStdoutByteForByte()
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"crap4dotnet-bytes-{Guid.NewGuid():N}")).FullName;
        byte[] expected = [.. Encoding.UTF8.GetBytes("Grüße 10%\r50%\rdone\n"), 0xFC, (byte)'\n'];
        File.WriteAllBytes(Path.Combine(directory, "progress.txt"), expected);
        var command = OperatingSystem.IsWindows() ? "type progress.txt" : "cat progress.txt";
        var output = new MemoryStream();

        try
        {
            new ProcessTestCommandRunner(output).Run(TestCommand.Shell(command), directory);

            Assert.Equal(expected, output.ToArray());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
