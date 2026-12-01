using System.Text.RegularExpressions;

namespace Crap4Dotnet.Core;

/// <summary>
/// Reads the classic .sln text format: one
/// <c>Project("{type}") = "Name", "path", "{id}"</c> line per project.
/// </summary>
public sealed partial class SlnSolutionParser : ISolutionParser
{
    /// <inheritdoc/>
    public IReadOnlyList<string> GetProjectPaths(string solutionPath) =>
        SolutionParser.ToFullCsprojPaths(
            solutionPath,
            ProjectLineRegex().Matches(File.ReadAllText(solutionPath)).Select(match => match.Groups[1].Value));

    [GeneratedRegex("Project\\(\"\\{[0-9A-Fa-f-]+\\}\"\\)\\s*=\\s*\"[^\"]+\",\\s*\"([^\"]+\\.csproj)\"")]
    private static partial Regex ProjectLineRegex();
}
