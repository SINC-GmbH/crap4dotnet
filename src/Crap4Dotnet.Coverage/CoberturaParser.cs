using System.Xml.Linq;

namespace Crap4Dotnet.Coverage;

public static class CoberturaParser
{
    public static CoverageData Parse(string xmlContent) => Parse([xmlContent]);

    // A solution with multiple test projects produces one coverage.cobertura.xml
    // per project. Each one only records hits for code executed in-process by
    // that project's own tests (e.g. a test project that drives the CLI as a
    // subprocess records zero hits for everything the subprocess did). Merging
    // every discovered report — taking the max hit count per file+line — means
    // a line counts as covered if *any* report says so, instead of one
    // arbitrarily chosen report's blind spots silently winning.
    public static CoverageData Parse(IEnumerable<string> xmlContents)
    {
        var hitsByFile = new Dictionary<string, Dictionary<int, int>>();

        foreach (var xmlContent in xmlContents)
        {
            var document = XDocument.Parse(xmlContent);

            foreach (var classElement in document.Descendants("class"))
            {
                var fileName = classElement.Attribute("filename")?.Value;
                if (fileName is null)
                {
                    continue;
                }

                if (!hitsByFile.TryGetValue(fileName, out var lineHits))
                {
                    lineHits = new Dictionary<int, int>();
                    hitsByFile[fileName] = lineHits;
                }

                var linesElement = classElement.Element("lines");
                if (linesElement is null)
                {
                    continue;
                }

                foreach (var lineElement in linesElement.Elements("line"))
                {
                    var number = int.Parse(lineElement.Attribute("number")!.Value);
                    var hits = int.Parse(lineElement.Attribute("hits")!.Value);
                    lineHits[number] = lineHits.TryGetValue(number, out var existing) ? Math.Max(existing, hits) : hits;
                }
            }
        }

        return new CoverageData(hitsByFile);
    }
}
