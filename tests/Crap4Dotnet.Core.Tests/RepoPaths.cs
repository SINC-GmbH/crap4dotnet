namespace Crap4Dotnet.Core.Tests;

internal static class RepoPaths
{
    public static string Resolve(string relativePathFromRepoRoot)
    {
        var directory = AppContext.BaseDirectory;

        while (directory is not null && !File.Exists(Path.Combine(directory, "crap4dotnet.sln")))
        {
            directory = Path.GetDirectoryName(directory);
        }

        if (directory is null)
        {
            throw new InvalidOperationException("Could not locate repo root (crap4dotnet.sln) above " + AppContext.BaseDirectory);
        }

        return Path.Combine(directory, relativePathFromRepoRoot);
    }
}
