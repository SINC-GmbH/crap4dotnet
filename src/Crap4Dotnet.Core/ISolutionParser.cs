namespace Crap4Dotnet.Core;

/// <summary>Reads the .csproj paths of a solution file.</summary>
public interface ISolutionParser
{
    IReadOnlyList<string> GetProjectPaths(string solutionPath);
}
