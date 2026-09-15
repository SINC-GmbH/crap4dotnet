namespace Crap4Dotnet.Coverage;

// Shared by CoberturaParser (to merge per-line hits recorded under different
// filename shapes for the same physical file across multiple reports) and
// CoverageData (to resolve a solution-relative query against whichever shape
// a report recorded).
internal static class CoveragePathMatcher
{
    public static string Normalize(string path) => path.Replace('\\', '/');

    public static bool MatchesBySuffix(string a, string b) =>
        a.EndsWith("/" + b, StringComparison.Ordinal) ||
        b.EndsWith("/" + a, StringComparison.Ordinal);
}
