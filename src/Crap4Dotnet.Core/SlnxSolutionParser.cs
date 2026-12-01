using System.Xml;
using System.Xml.Linq;

namespace Crap4Dotnet.Core;

// The XML format: `<Project Path="..." />` elements, at the top level or in
// `<Folder>` elements.
public sealed class SlnxSolutionParser : ISolutionParser
{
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
