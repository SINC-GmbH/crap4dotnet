namespace Crap4Dotnet.Core;

public sealed class RunOptions
{
    public IReadOnlyList<string> ProjectPaths { get; init; } = [];

    public string? SolutionPath { get; init; }

    public IReadOnlyList<string> ModuleFilters { get; init; } = [];

    public required bool UseExistingCoverage { get; init; }

    public string? CoveragePath { get; init; }

    public string? LcovPath { get; init; }

    public string? CoverageCommand { get; init; }

    public string MetricsOutputPath { get; init; } = Path.Combine(".metrics", "crap.json");
}
