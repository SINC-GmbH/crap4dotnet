using System.Text.Json;

namespace Crap4Dotnet.Core;

/// <summary>Reads the test runner from the nearest global.json, as the SDK does (ADR-0005).</summary>
public static class TestRunnerDetector
{
    private const string MicrosoftTestingPlatform = "Microsoft.Testing.Platform";

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static bool UsesMicrosoftTestingPlatform(string workingDirectory)
    {
        var globalJsonPath = FindGlobalJson(workingDirectory);
        return globalJsonPath is not null && SelectsMicrosoftTestingPlatform(File.ReadAllText(globalJsonPath));
    }

    private static bool SelectsMicrosoftTestingPlatform(string globalJson)
    {
        using var document = JsonDocument.Parse(globalJson, DocumentOptions);
        return TryGetObjectProperty(document.RootElement, "test", out var test) &&
               test.TryGetProperty("runner", out var runner) &&
               string.Equals(runner.GetString(), MicrosoftTestingPlatform, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryGetObjectProperty(JsonElement element, string name, out JsonElement value)
    {
        value = default;
        return element.ValueKind == JsonValueKind.Object &&
               element.TryGetProperty(name, out value) &&
               value.ValueKind == JsonValueKind.Object;
    }

    private static string? FindGlobalJson(string directory)
    {
        for (var current = new DirectoryInfo(directory); current is not null; current = current.Parent)
        {
            var candidate = Path.Combine(current.FullName, "global.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
