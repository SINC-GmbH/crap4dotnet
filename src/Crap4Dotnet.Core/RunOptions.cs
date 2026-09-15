namespace Crap4Dotnet.Core;

public sealed class RunOptions
{
    public required string ProjectPath { get; init; }

    public required bool UseExistingCoverage { get; init; }

    public string? CoveragePath { get; init; }

    public string? LcovPath { get; init; }

    public string MetricsOutputPath { get; init; } = Path.Combine(".metrics", "crap.json");
}
