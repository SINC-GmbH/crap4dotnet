namespace Crap4Dotnet.Core;

/// <summary>Applies the exclude globs (ADR-0019).</summary>
public sealed class AnalysisScope(string root, ExcludeMatcher excludeMatcher)
{
    public bool IncludesProject(string projectPath) =>
        !excludeMatcher.IsExcluded(Path.GetRelativePath(root, projectPath));

    public bool IncludesSourceFile(string filePath) =>
        !excludeMatcher.IsExcluded(Path.GetRelativePath(root, filePath));
}
