using System.Text.RegularExpressions;

namespace Crap4Dotnet.Core;

public static partial class SolutionParser
{
    public static IReadOnlyList<string> GetProjectPaths(string solutionPath)
    {
        var solutionDirectory = Path.GetDirectoryName(Path.GetFullPath(solutionPath))!;
        var content = File.ReadAllText(solutionPath);

        return ProjectLineRegex()
            .Matches(content)
            .Select(match => Path.GetFullPath(Path.Combine(solutionDirectory, match.Groups[1].Value.Replace('\\', Path.DirectorySeparatorChar))))
            .Where(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToList();
    }

    [GeneratedRegex("Project\\(\"\\{[0-9A-Fa-f-]+\\}\"\\)\\s*=\\s*\"[^\"]+\",\\s*\"([^\"]+\\.csproj)\"")]
    private static partial Regex ProjectLineRegex();
}
