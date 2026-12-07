using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crap4Dotnet.Core;

/// <summary>Optional <c>.crap4dotnet.json</c> in the analysis root (ADR-0019).</summary>
public static class ConfigFile
{
    public const string FileName = ".crap4dotnet.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static IReadOnlyList<string> ReadExcludes(string rootDirectory)
    {
        var path = Path.Combine(rootDirectory, FileName);
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            var config = JsonSerializer.Deserialize<ConfigDocument>(File.ReadAllText(path), SerializerOptions);
            return config?.Exclude ?? [];
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"invalid {path}: {ex.Message}", ex);
        }
    }

    private sealed class ConfigDocument
    {
        public List<string>? Exclude { get; init; }
    }
}
