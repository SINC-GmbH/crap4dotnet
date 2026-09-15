namespace Crap4Dotnet.Coverage;

public sealed class CoverageData
{
    private readonly Dictionary<string, Dictionary<int, int>> _hitsByFile;

    internal CoverageData(Dictionary<string, Dictionary<int, int>> hitsByFile)
    {
        _hitsByFile = hitsByFile;
    }

    public double? GetRangeCoverage(string fileName, int startLine, int endLine)
    {
        if (!_hitsByFile.TryGetValue(fileName, out var lineHits))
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
}
