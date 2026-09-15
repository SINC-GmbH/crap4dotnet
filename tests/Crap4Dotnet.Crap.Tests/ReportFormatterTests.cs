using Crap4Dotnet.Crap;

namespace Crap4Dotnet.Crap.Tests;

public class ReportFormatterTests
{
    private static readonly IReadOnlyList<CrapEntry> Entries =
    [
        new CrapEntry("High", "Sample", "Widget", 4, 0.0, 20.0),
        new CrapEntry("Unresolvable", "Sample", "Widget", 3, null, null),
    ];

    [Fact]
    public void FormatTable_ContainsHeaderAndEntries()
    {
        var table = ReportFormatter.FormatTable(Entries);

        Assert.Contains("Function", table);
        Assert.Contains("Namespace", table);
        Assert.Contains("CC", table);
        Assert.Contains("Cov%", table);
        Assert.Contains("CRAP", table);
        Assert.Contains("High", table);
        Assert.Contains("N/A", table);
    }

    [Fact]
    public void FormatJson_MatchesDocumentedShape()
    {
        var json = ReportFormatter.FormatJson(Entries);

        Assert.Contains("\"entries\"", json);
        Assert.Contains("\"name\"", json);
        Assert.Contains("\"namespace\"", json);
        Assert.Contains("\"typeName\"", json);
        Assert.Contains("\"complexity\"", json);
        Assert.Contains("\"coverage\"", json);
        Assert.Contains("\"crap\"", json);
        Assert.Contains("null", json);
    }
}
