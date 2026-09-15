using System.Xml.Linq;

namespace Crap4Dotnet.Coverage;

public static class CoberturaParser
{
    public static CoverageData Parse(string xmlContent)
    {
        var document = XDocument.Parse(xmlContent);
        var hitsByFile = new Dictionary<string, Dictionary<int, int>>();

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
                lineHits[number] = hits;
            }
        }

        return new CoverageData(hitsByFile);
    }
}
