namespace Crap4Dotnet.Coverage;

public sealed class CoverageData
{
    private readonly Dictionary<string, Dictionary<int, int>> _hitsByFile;

    internal CoverageData(Dictionary<string, Dictionary<int, int>> hitsByFile)
    {
        _hitsByFile = hitsByFile;
    }

    public bool HasFile(string fileName) => FindLineHits(fileName) is not null;

    public double? GetRangeCoverage(string fileName, int startLine, int endLine)
    {
        var lineHits = FindLineHits(fileName);
        if (lineHits is null)
        {
            return null;
        }

        var linesInRange = lineHits
            .Where(entry => entry.Key >= startLine && entry.Key <= endLine)
            .ToList();

        if (linesInRange.Count == 0)
        {
            return null;
        }

        var coveredCount = linesInRange.Count(entry => entry.Value > 0);
        return (double)coveredCount / linesInRange.Count;
    }

    // Coverage tools record file paths in varying shapes relative to
    // different roots: our hand-written fixtures use a path relative to the
    // solution root; Coverlet's real Cobertura output has been observed
    // using an absolute path in some layouts and a path relative to a
    // project's parent directory (dropping intermediate folders like `src/`)
    // in others. Matching by path suffix in either direction lets a
    // solution-relative query resolve against any of these shapes without
    // needing to know which one produced it.
    private Dictionary<int, int>? FindLineHits(string fileName)
    {
        var normalizedQuery = CoveragePathMatcher.Normalize(fileName);

        return _hitsByFile.TryGetValue(normalizedQuery, out var exactMatch)
            ? exactMatch
            : FindBySuffix(normalizedQuery);
    }

    private Dictionary<int, int>? FindBySuffix(string normalizedQuery)
    {
        foreach (var (recordedPath, lineHits) in _hitsByFile)
        {
            if (CoveragePathMatcher.MatchesBySuffix(CoveragePathMatcher.Normalize(recordedPath), normalizedQuery))
            {
                return lineHits;
            }
        }

        return null;
    }
}
