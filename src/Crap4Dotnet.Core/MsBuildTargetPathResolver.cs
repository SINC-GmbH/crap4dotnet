using System.Diagnostics;

namespace Crap4Dotnet.Core;

/// <summary>MSBuild's <c>TargetPath</c>; for a multi-targeting project, that of its first framework.</summary>
public sealed class MsBuildTargetPathResolver : ITargetPathResolver
{
    public string? Resolve(string projectPath)
    {
        var targetPath = GetProperty(projectPath, "TargetPath");
        if (!string.IsNullOrEmpty(targetPath))
        {
            return targetPath;
        }

        var firstFramework = GetProperty(projectPath, "TargetFrameworks")?.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
        return firstFramework is null ? null : NullIfEmpty(GetProperty(projectPath, "TargetPath", $"-p:TargetFramework={firstFramework}"));
    }

    private static string? GetProperty(string projectPath, string property, params string[] extraArguments)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(projectPath))!,
        };
        startInfo.ArgumentList.Add("msbuild");
        startInfo.ArgumentList.Add(Path.GetFullPath(projectPath));
        startInfo.ArgumentList.Add($"-getProperty:{property}");
        startInfo.ArgumentList.Add("-nologo");
        foreach (var argument in extraArguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo);
        if (process is null)
        {
            return null;
        }

        var errorOutput = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        _ = errorOutput.Result;

        return process.ExitCode == 0 ? output : null;
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;
}
