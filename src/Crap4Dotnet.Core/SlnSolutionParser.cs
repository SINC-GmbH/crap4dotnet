using System.Text.RegularExpressions;

namespace Crap4Dotnet.Core;

// The classic text format: one `Project("{type}") = "Name", "path", "{id}"`
// line per project.
public sealed partial class SlnSolutionParser : ISolutionParser
{
    public IReadOnlyList<string> GetProjectPaths(string solutionPath) =>
        SolutionParser.ToFullCsprojPaths(
            solutionPath,
            ProjectLineRegex().Matches(File.ReadAllText(solutionPath)).Select(match => match.Groups[1].Value));

    [GeneratedRegex("Project\\(\"\\{[0-9A-Fa-f-]+\\}\"\\)\\s*=\\s*\"[^\"]+\",\\s*\"([^\"]+\\.csproj)\"")]
    private static partial Regex ProjectLineRegex();
}
