namespace Crap4Dotnet.Coverage;

public static class LcovParser
{
    public static CoverageData Parse(string lcovContent)
    {
        var hitsByFile = new Dictionary<string, Dictionary<int, int>>();
        Dictionary<int, int>? currentFileHits = null;

        foreach (var rawLine in lcovContent.Split('\n'))
        {
            currentFileHits = ProcessLine(rawLine.Trim(), hitsByFile, currentFileHits);
        }

        return new CoverageData(hitsByFile);
    }

    private static Dictionary<int, int>? ProcessLine(
        string line, Dictionary<string, Dictionary<int, int>> hitsByFile, Dictionary<int, int>? currentFileHits)
    {
        if (line.StartsWith("SF:", StringComparison.Ordinal))
        {
            return StartFile(line, hitsByFile);
        }

        if (line.StartsWith("DA:", StringComparison.Ordinal))
        {
            RecordHit(line, currentFileHits);
            return currentFileHits;
        }

        return line == "end_of_record" ? null : currentFileHits;
    }

    private static Dictionary<int, int> StartFile(string line, Dictionary<string, Dictionary<int, int>> hitsByFile)
    {
        var fileName = line["SF:".Length..];
        var lineHits = new Dictionary<int, int>();
        hitsByFile[fileName] = lineHits;
        return lineHits;
    }

    private static void RecordHit(string line, Dictionary<int, int>? currentFileHits)
    {
        if (currentFileHits is null)
        {
            return;
        }

        var parts = line["DA:".Length..].Split(',');
        currentFileHits[int.Parse(parts[0])] = int.Parse(parts[1]);
    }
}
