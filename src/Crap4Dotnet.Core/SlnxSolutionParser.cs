using System.Xml;
using System.Xml.Linq;

namespace Crap4Dotnet.Core;

/// <summary>
/// Reads the .slnx XML format: <c>&lt;Project Path="..." /&gt;</c> elements, at
/// the top level or inside <c>&lt;Folder&gt;</c> elements.
/// </summary>
public sealed class SlnxSolutionParser : ISolutionParser
{
    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">The file is not valid XML; the message names the file.</exception>
    public IReadOnlyList<string> GetProjectPaths(string solutionPath) =>
        SolutionParser.ToFullCsprojPaths(solutionPath, ReadRelativeProjectPaths(solutionPath));

    private static List<string> ReadRelativeProjectPaths(string solutionPath)
    {
        try
        {
            return XDocument.Load(solutionPath).Descendants("Project").Select(element => element.Attribute("Path")?.Value).OfType<string>().ToList();
        }
        catch (XmlException ex)
        {
            throw new InvalidOperationException($"invalid solution file {solutionPath}: {ex.Message}", ex);
        }
    }
}
