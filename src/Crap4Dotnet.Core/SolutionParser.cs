using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Crap4Dotnet.Core;

public static partial class SolutionParser
{
    public static IReadOnlyList<string> GetProjectPaths(string solutionPath)
    {
        var solutionDirectory = Path.GetDirectoryName(Path.GetFullPath(solutionPath))!;
        var content = File.ReadAllText(solutionPath);

        return ReadRelativeProjectPaths(solutionPath, content)
            .Select(relativePath => Path.GetFullPath(Path.Combine(solutionDirectory, relativePath.Replace('\\', Path.DirectorySeparatorChar))))
            .Where(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToList();
    }

    private static IEnumerable<string> ReadRelativeProjectPaths(string solutionPath, string content) =>
        IsSlnx(solutionPath)
            ? ReadSlnxProjectPaths(solutionPath, content)
            : ProjectLineRegex().Matches(content).Select(match => match.Groups[1].Value);

    private static List<string> ReadSlnxProjectPaths(string solutionPath, string content)
    {
        try
        {
            return XDocument.Parse(content).Descendants("Project").Select(element => element.Attribute("Path")?.Value).OfType<string>().ToList();
        }
        catch (System.Xml.XmlException ex)
        {
            throw new InvalidOperationException($"invalid solution file {solutionPath}: {ex.Message}", ex);
        }
    }

    private static bool IsSlnx(string solutionPath) =>
        solutionPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex("Project\\(\"\\{[0-9A-Fa-f-]+\\}\"\\)\\s*=\\s*\"[^\"]+\",\\s*\"([^\"]+\\.csproj)\"")]
    private static partial Regex ProjectLineRegex();
}
