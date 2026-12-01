namespace Crap4Dotnet.Core;

public static class SolutionParser
{
    // The XML format `.slnx` or the classic `.sln`, by extension.
    public static ISolutionParser For(string solutionPath) =>
        solutionPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)
            ? new SlnxSolutionParser()
            : new SlnSolutionParser();

    // Turns the project paths a solution file lists, relative to its folder
    // and with either separator, into full .csproj paths.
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
