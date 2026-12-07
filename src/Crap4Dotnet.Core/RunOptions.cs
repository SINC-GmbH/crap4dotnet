namespace Crap4Dotnet.Core;

public sealed class RunOptions
{
    public IReadOnlyList<string> ProjectPaths { get; init; } = [];

    public string? SolutionPath { get; init; }

    public IReadOnlyList<string> ModuleFilters { get; init; } = [];

    public required bool UseExistingCoverage { get; init; }

    /// <summary>Cobertura files or directories; all reports are merged.</summary>
    public IReadOnlyList<string> CoveragePaths { get; init; } = [];

    public string? LcovPath { get; init; }

    public string? CoverageCommand { get; init; }

    /// <summary>Microsoft.CodeCoverage settings file (ADR-0020).</summary>
    public string? CoverageSettingsPath { get; init; }

    // Null turns the cognitive complexity gate off (ADR-0014).
    public int? CognitiveThreshold { get; init; }

    // Null turns the CRAP gate off (ADR-0016).
    public int? CrapThreshold { get; init; }

    // An earlier crap.json; with the CRAP gate, only new or worse members offend (ADR-0016).
    public string? BaselinePath { get; init; }

    // Hides table entries with a lower CRAP score; never affects the report file or the gates.
    public double? MinCrap { get; init; }

    /// <summary>Added to the config file's excludes.</summary>
    public IReadOnlyList<string> Excludes { get; init; } = [];

    public string MetricsOutputPath { get; init; } = Path.Combine(".metrics", "crap.json");
}
