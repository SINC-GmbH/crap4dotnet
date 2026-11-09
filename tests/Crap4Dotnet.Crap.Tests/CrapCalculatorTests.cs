using Crap4Dotnet.Crap;

namespace Crap4Dotnet.Crap.Tests;

public class CrapCalculatorTests
{
    [Theory]
    [InlineData(1, 1.0, 1.0)]
    [InlineData(2, 0.0, 6.0)]
    [InlineData(4, 0.5, 6.0)]
    public void ComputeScore_MatchesFormula(int complexity, double coverage, double expected)
    {
        var score = CrapCalculator.ComputeScore(complexity, coverage);

        Assert.Equal(expected, score, precision: 6);
    }

    [Fact]
    public void Score_SortsWorstFirst_WithNullsLast()
    {
        var entries = new[]
        {
            new CrapEntry("Low", "Ns", "T", 1, 0, 1.0, null, "a.cs", 1),
            new CrapEntry("Unresolvable", "Ns", "T", 3, 0, null, null, "a.cs", 2),
            new CrapEntry("High", "Ns", "T", 4, 0, 0.0, null, "a.cs", 3),
        };

        var scored = CrapCalculator.ScoreAndSort(entries);

        Assert.Equal(["High", "Low", "Unresolvable"], scored.Select(e => e.Name));
        Assert.NotNull(scored[0].Score);
        Assert.NotNull(scored[1].Score);
        Assert.Null(scored[2].Score);
    }
}
