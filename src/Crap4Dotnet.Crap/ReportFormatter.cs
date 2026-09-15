using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crap4Dotnet.Crap;

public static class ReportFormatter
{
    public static string FormatTable(IReadOnlyList<CrapEntry> entries)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"{"Function",-24}{"Namespace",-20}{"CC",6}{"Cov%",8}{"CRAP",10}");

        foreach (var entry in entries)
        {
            var coverage = entry.Coverage is { } cov ? (cov * 100).ToString("0.#", CultureInfo.InvariantCulture) : "N/A";
            var score = entry.Score is { } crap ? crap.ToString("0.##", CultureInfo.InvariantCulture) : "N/A";
            builder.AppendLine($"{entry.Name,-24}{entry.Namespace,-20}{entry.Complexity,6}{coverage,8}{score,10}");
        }

        return builder.ToString();
    }

    public static string FormatJson(IReadOnlyList<CrapEntry> entries)
    {
        var payload = new JsonReport(
            entries
                .Select(entry => new JsonEntry(
                    entry.Name,
                    entry.Namespace,
                    entry.TypeName,
                    entry.Complexity,
                    entry.Coverage,
                    entry.Score))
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
        [property: JsonPropertyName("coverage")] double? Coverage,
        [property: JsonPropertyName("crap")] double? Crap);
}
