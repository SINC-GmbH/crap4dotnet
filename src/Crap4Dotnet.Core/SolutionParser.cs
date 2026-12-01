namespace Crap4Dotnet.Core;

/// <summary>
/// Selects the <see cref="ISolutionParser"/> for a solution file.
/// </summary>
public static class SolutionParser
{
    /// <summary>
    /// Returns <see cref="SlnxSolutionParser"/> for a .slnx file, ignoring case,
    /// and <see cref="SlnSolutionParser"/> for anything else.
    /// </summary>
    public static ISolutionParser For(string solutionPath) =>
        solutionPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)
            ? new SlnxSolutionParser()
            : new SlnSolutionParser();

    /// <summary>
    /// Turns the project paths a solution file lists, relative to its folder and
    /// with either separator, into full .csproj paths without duplicates.
    /// </summary>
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
