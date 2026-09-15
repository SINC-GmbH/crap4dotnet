namespace Crap4Dotnet.Crap;

public static class CrapCalculator
{
    public static double ComputeScore(int complexity, double coverage)
    {
        return complexity * complexity * Math.Pow(1 - coverage, 3) + complexity;
    }

    public static IReadOnlyList<CrapEntry> ScoreAndSort(IEnumerable<CrapEntry> entries)
    {
        var scored = entries
            .Select(entry => entry with
            {
                Score = entry.Coverage is { } coverage
                    ? ComputeScore(entry.Complexity, coverage)
                    : null,
            })
            .ToList();

        return scored
            .OrderByDescending(entry => entry.Score.HasValue)
            .ThenByDescending(entry => entry.Score ?? double.MinValue)
            .ToList();
    }
}
