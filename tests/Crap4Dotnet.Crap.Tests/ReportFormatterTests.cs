using Crap4Dotnet.Crap;

namespace Crap4Dotnet.Crap.Tests;

public class ReportFormatterTests
{
    private static readonly IReadOnlyList<CrapEntry> Entries =
    [
        new CrapEntry("High", "Sample", "Widget", 4, 7, 0.0, 20.0, "src/Widget.cs", 12),
        new CrapEntry("Unresolvable", "Sample", "Widget", 3, 2, null, null, "src/Widget.cs", 30),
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
    public void FormatTable_ShowsCogColumnRightAlignedDirectlyAfterCC()
    {
        var lines = ReportFormatter.FormatTable(Entries).Split(Environment.NewLine);

        var header = lines[2];
        var highRow = lines[4];
        Assert.Contains("   CC  Cog    Cov%", header);
        Assert.Contains("    4    7    0.0%", highRow);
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

    [Fact]
    public void FormatJson_AddsCognitiveComplexityDirectlyAfterComplexity()
    {
        var json = ReportFormatter.FormatJson(Entries);

        Assert.Contains("\"complexity\": 4,\n      \"cognitiveComplexity\": 7,\n      \"coverage\"", json.ReplaceLineEndings("\n"));
    }
}
