using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crap4Dotnet.Crap;

// Counts cover all members, also those hidden from the table by --min-crap.
public sealed record TableSummary(int MemberCount, int? CrapThreshold = null, int AboveLimitCount = 0, int OffenderCount = 0);

public static class ReportFormatter
{
    public static string FormatTable(IReadOnlyList<CrapEntry> entries, TableSummary? summary = null)
    {
        var header = $"{"Function",-30} {"Namespace",-35} {"CC",4} {"Cog",4} {"Cov%",7} {"CRAP",8}";
        var separator = new string('-', header.Length);

        var builder = new StringBuilder();
        builder.AppendLine("CRAP Report");
        builder.AppendLine("===========");
        builder.AppendLine(header);
        builder.AppendLine(separator);

        foreach (var entry in entries)
        {
            builder.AppendLine($"{entry.Name,-30} {entry.Namespace,-35} {entry.Complexity,4} {entry.CognitiveComplexity,4} {FormatCoverage(entry.Coverage),7} {FormatScore(entry.Score),8}");
        }

        if (summary is not null)
        {
            builder.AppendLine(FormatSummary(summary));
        }

        return builder.ToString();
    }

    private static string FormatSummary(TableSummary summary) =>
        summary.CrapThreshold is { } limit
            ? $"Members: {summary.MemberCount}, above CRAP limit {limit}: {summary.AboveLimitCount}, offenders: {summary.OffenderCount}"
            : $"Members: {summary.MemberCount}";

    private static string FormatCoverage(double? coverage) =>
        coverage is { } cov
            ? (cov * 100).ToString("F1", CultureInfo.InvariantCulture) + "%"
            : "N/A";

    private static string FormatScore(double? score) =>
        score is { } crap
            ? crap.ToString("F1", CultureInfo.InvariantCulture)
            : "N/A";

    public static string FormatJson(IReadOnlyList<CrapEntry> entries)
    {
        var payload = new JsonReport(
            entries
                .Select(entry => new JsonEntry(
                    entry.Name,
                    entry.Namespace,
                    entry.TypeName,
                    entry.Complexity,
                    entry.CognitiveComplexity,
                    entry.Coverage,
                    entry.Score,
                    entry.FilePath,
                    entry.Line))
                .ToList());

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    private sealed record JsonReport([property: JsonPropertyName("entries")] IReadOnlyList<JsonEntry> Entries);

    private sealed record JsonEntry(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("namespace")] string Namespace,
        [property: JsonPropertyName("typeName")] string TypeName,
        [property: JsonPropertyName("complexity")] int Complexity,
        [property: JsonPropertyName("cognitiveComplexity")] int CognitiveComplexity,
        [property: JsonPropertyName("coverage")] double? Coverage,
        [property: JsonPropertyName("crap")] double? Crap,
        [property: JsonPropertyName("filePath")] string FilePath,
        [property: JsonPropertyName("line")] int Line);
}
