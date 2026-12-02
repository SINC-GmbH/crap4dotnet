using System.Diagnostics;

namespace Crap4Dotnet.Core;

/// <summary>
/// Copies the command's stdout to <c>output</c>, so crap4dotnet's stdout holds only the report (ADR-0005).
/// </summary>
public sealed class ProcessTestCommandRunner(TextWriter output) : ITestCommandRunner
{
    public ProcessTestCommandRunner()
        : this(Console.Error)
    {
    }

    public int Run(TestCommand command, string workingDirectory)
    {
        var startInfo = command.ShellCommand is null ? DotnetStartInfo(command.DotnetArguments) : ShellStartInfo(command.ShellCommand);
        startInfo.WorkingDirectory = workingDirectory;
        startInfo.UseShellExecute = false;
        startInfo.RedirectStandardOutput = true;

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException($"Failed to start coverage command: {command}");
        string? line;
        while ((line = process.StandardOutput.ReadLine()) is not null)
        {
            output.WriteLine(line);
        }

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

    /// <summary>
    /// On Windows not via ArgumentList, which escapes quotes as <c>\"</c>; cmd.exe does not understand that.
    /// </summary>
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
