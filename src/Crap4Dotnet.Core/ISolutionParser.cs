namespace Crap4Dotnet.Core;

// Reads the C# projects of a solution file. `SolutionParser.For` picks the
// implementation for the file's format.
public interface ISolutionParser
{
    // Full paths of the solution's .csproj projects, without duplicates.
    IReadOnlyList<string> GetProjectPaths(string solutionPath);
}
