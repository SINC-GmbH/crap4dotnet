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
            MergeDocument(XDocument.Parse(xmlContent), hitsByFile);
        }

        return new CoverageData(hitsByFile);
    }

    private static void MergeDocument(XDocument document, Dictionary<string, Dictionary<int, int>> hitsByFile)
    {
        foreach (var classElement in document.Descendants("class"))
        {
            MergeClass(classElement, hitsByFile);
        }
    }

    private static void MergeClass(XElement classElement, Dictionary<string, Dictionary<int, int>> hitsByFile)
    {
        var fileName = classElement.Attribute("filename")?.Value;
        var linesElement = classElement.Element("lines");
        if (fileName is null || linesElement is null)
        {
            return;
        }

        var lineHits = GetOrAddLineHits(hitsByFile, fileName);

        foreach (var lineElement in linesElement.Elements("line"))
        {
            MergeLine(lineHits, lineElement);
        }
    }

    // Different reports can record the same physical file under different
    // filename shapes (e.g. one project-relative, another bare). Reusing a
    // suffix-equivalent existing entry — rather than always keying strictly
    // by the exact recorded string — means MergeLine's per-line max actually
    // combines both reports' hits instead of silently splitting them across
    // two never-merged dictionary entries.
    private static Dictionary<int, int> GetOrAddLineHits(Dictionary<string, Dictionary<int, int>> hitsByFile, string fileName)
    {
        var normalized = CoveragePathMatcher.Normalize(fileName);

        if (hitsByFile.TryGetValue(normalized, out var exact))
        {
            return exact;
        }

        return FindSuffixEquivalent(hitsByFile, normalized) ?? AddNewFile(hitsByFile, normalized);
    }

    private static Dictionary<int, int>? FindSuffixEquivalent(Dictionary<string, Dictionary<int, int>> hitsByFile, string normalized)
    {
        foreach (var (recordedPath, lineHits) in hitsByFile)
        {
            if (CoveragePathMatcher.MatchesBySuffix(CoveragePathMatcher.Normalize(recordedPath), normalized))
            {
                return lineHits;
            }
        }

        return null;
    }

    private static Dictionary<int, int> AddNewFile(Dictionary<string, Dictionary<int, int>> hitsByFile, string fileName)
    {
        var lineHits = new Dictionary<int, int>();
        hitsByFile[fileName] = lineHits;
        return lineHits;
    }

    private static void MergeLine(Dictionary<int, int> lineHits, XElement lineElement)
    {
        var number = int.Parse(lineElement.Attribute("number")!.Value);
        var hits = int.Parse(lineElement.Attribute("hits")!.Value);
        lineHits[number] = lineHits.TryGetValue(number, out var existing) ? Math.Max(existing, hits) : hits;
    }
}
