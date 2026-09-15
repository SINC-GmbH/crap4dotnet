using System.Diagnostics;

namespace Crap4Dotnet.Core;

public sealed class ProcessTestCommandRunner : ITestCommandRunner
{
    public int Run(string command, string workingDirectory)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = OperatingSystem.IsWindows() ? "cmd.exe" : "/bin/sh",
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
        };

        if (OperatingSystem.IsWindows())
        {
            startInfo.ArgumentList.Add("/c");
            startInfo.ArgumentList.Add(command);
        }
        else
        {
            startInfo.ArgumentList.Add("-c");
            startInfo.ArgumentList.Add(command);
        }

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException($"Failed to start coverage command: {command}");
        process.WaitForExit();
        return process.ExitCode;
    }
}
