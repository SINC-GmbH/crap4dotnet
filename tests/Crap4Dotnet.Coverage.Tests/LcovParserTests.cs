using Crap4Dotnet.Coverage;

namespace Crap4Dotnet.Coverage.Tests;

public class LcovParserTests
{
    private const string Lcov = """
        SF:Widget.cs
        DA:5,3
        DA:6,3
        DA:10,0
        DA:11,0
        end_of_record
        SF:Other.cs
        DA:1,1
        end_of_record
        """;

    [Fact]
    public void FullyCoveredRange_ReturnsOneHundredPercent()
    {
        var data = LcovParser.Parse(Lcov);

        var coverage = data.GetRangeCoverage("Widget.cs", startLine: 5, endLine: 6);

        Assert.Equal(1.0, coverage);
    }

    [Fact]
    public void PartiallyCoveredRange_ReturnsFraction()
    {
        var data = LcovParser.Parse(Lcov);

        var coverage = data.GetRangeCoverage("Widget.cs", startLine: 5, endLine: 11);

        Assert.Equal(0.5, coverage);
    }

    [Fact]
    public void FullyUncoveredRange_ReturnsZeroPercent()
    {
        var data = LcovParser.Parse(Lcov);

        var coverage = data.GetRangeCoverage("Widget.cs", startLine: 10, endLine: 11);

        Assert.Equal(0.0, coverage);
    }

    [Fact]
    public void RangeWithNoCoverageData_IsUnresolvable()
    {
        var data = LcovParser.Parse(Lcov);

        var coverage = data.GetRangeCoverage("Widget.cs", startLine: 20, endLine: 25);

        Assert.Null(coverage);
    }
}
