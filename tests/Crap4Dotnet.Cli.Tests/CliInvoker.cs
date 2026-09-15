using System.Diagnostics;

namespace Crap4Dotnet.Cli.Tests;

internal static class CliInvoker
{
    public static (int ExitCode, string Stdout, string Stderr) Run(string workingDirectory, params string[] args)
    {
        var dllPath = FindCliDll();

        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add(dllPath);
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using var process = Process.Start(startInfo)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        return (process.ExitCode, stdout, stderr);
    }

    private static string FindCliDll()
    {
        var repoRoot = RepoPaths.Resolve(".");
        var candidates = Directory.GetFiles(
            Path.Combine(repoRoot, "src", "Crap4Dotnet.Cli", "bin"),
            "crap4dotnet.dll",
            SearchOption.AllDirectories);

        if (candidates.Length == 0)
        {
            throw new InvalidOperationException("crap4dotnet.dll not found; build src/Crap4Dotnet.Cli first.");
        }

        return candidates.OrderByDescending(File.GetLastWriteTimeUtc).First();
    }
}
