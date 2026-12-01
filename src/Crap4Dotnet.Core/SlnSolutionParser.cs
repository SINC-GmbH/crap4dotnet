using System.Text.RegularExpressions;

namespace Crap4Dotnet.Core;

/// <summary>Classic .sln text format.</summary>
public sealed partial class SlnSolutionParser : ISolutionParser
{
    public IReadOnlyList<string> GetProjectPaths(string solutionPath) =>
        SolutionParser.ToFullCsprojPaths(
            solutionPath,
            ProjectLineRegex().Matches(File.ReadAllText(solutionPath)).Select(match => match.Groups[1].Value));

    [GeneratedRegex("Project\\(\"\\{[0-9A-Fa-f-]+\\}\"\\)\\s*=\\s*\"[^\"]+\",\\s*\"([^\"]+\\.csproj)\"")]
    private static partial Regex ProjectLineRegex();
}
