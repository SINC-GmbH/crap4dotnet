namespace Crap4Dotnet.Core;

public static class SolutionParser
{
    /// <summary>Picks the parser by file extension.</summary>
    public static ISolutionParser For(string solutionPath) =>
        solutionPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)
            ? new SlnxSolutionParser()
            : new SlnSolutionParser();

    internal static IReadOnlyList<string> ToFullCsprojPaths(string solutionPath, IEnumerable<string> relativeProjectPaths)
    {
        var solutionDirectory = Path.GetDirectoryName(Path.GetFullPath(solutionPath))!;

        return relativeProjectPaths
            .Select(relativePath => Path.GetFullPath(Path.Combine(solutionDirectory, relativePath.Replace('\\', Path.DirectorySeparatorChar))))
            .Where(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToList();
    }
}
