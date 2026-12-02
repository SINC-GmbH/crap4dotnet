namespace Crap4Dotnet.Core.Tests;

/// <summary>
/// A private copy of the fixture solution in a temp folder, deleted on dispose. Tests that write
/// into the solution folder use it, so that they never race with tests that read the shared fixture.
/// </summary>
internal sealed class FixtureCopy : IDisposable
{
    private static readonly string[] SkippedFolders = ["bin", "obj", "TestResults"];

    public FixtureCopy()
    {
        try
        {
            CopyFixture();
        }
        catch
        {
            // A constructor that throws gets no Dispose call. Cleanup is best effort,
            // so that the copy error is the one that surfaces.
            try
            {
                Directory.Delete(Root, recursive: true);
            }
            catch (IOException)
            {
            }

            throw;
        }
    }

    private void CopyFixture()
    {
        var source = RepoPaths.Resolve("tests/fixtures/FixtureSolution");
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var relativePath = Path.GetRelativePath(source, file);
            if (relativePath.Split(Path.DirectorySeparatorChar).Intersect(SkippedFolders).Any())
            {
                continue;
            }

            var target = Path.Combine(Root, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    public string Root { get; } = Path.Combine(Path.GetTempPath(), $"crap4dotnet-fixture-{Guid.NewGuid():N}");

    public string SolutionPath => Path.Combine(Root, "FixtureSolution.sln");

    public string CoberturaPath => Path.Combine(Root, "coverage.cobertura.xml");

    public string MetricsPath => Path.Combine(Root, "crap.json");

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
