namespace Crap4Dotnet.Core;

/// <summary>
/// Reads the C# projects of a solution file. <see cref="SolutionParser.For"/>
/// picks the implementation for the file's format.
/// </summary>
public interface ISolutionParser
{
    /// <summary>
    /// Returns the full paths of the solution's .csproj projects, without duplicates.
    /// </summary>
    /// <param name="solutionPath">Path of the solution file.</param>
    IReadOnlyList<string> GetProjectPaths(string solutionPath);
}
