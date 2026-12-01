using System.Diagnostics;

namespace Crap4Dotnet.Core;

public sealed class ProcessTestCommandRunner : ITestCommandRunner
{
    public int Run(TestCommand command, string workingDirectory)
    {
        var startInfo = command.ShellCommand is null ? DotnetStartInfo(command.DotnetArguments) : ShellStartInfo(command.ShellCommand);
        startInfo.WorkingDirectory = workingDirectory;
        startInfo.UseShellExecute = false;

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException($"Failed to start coverage command: {command}");
        process.WaitForExit();
        return process.ExitCode;
    }

    private static ProcessStartInfo DotnetStartInfo(IReadOnlyList<string> arguments)
    {
        var startInfo = new ProcessStartInfo("dotnet");
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return startInfo;
    }

    // The command line reaches the shell unchanged. On Windows it is not put
    // into ArgumentList, which would escape its quotes as \" — a form cmd.exe
    // does not understand. `cmd /s /c "<line>"` strips only the outer quotes.
    private static ProcessStartInfo ShellStartInfo(string commandLine)
    {
        if (OperatingSystem.IsWindows())
        {
            return new ProcessStartInfo("cmd.exe", $"/s /c \"{commandLine}\"");
        }

        var startInfo = new ProcessStartInfo("/bin/sh");
        startInfo.ArgumentList.Add("-c");
        startInfo.ArgumentList.Add(commandLine);
        return startInfo;
    }
}
