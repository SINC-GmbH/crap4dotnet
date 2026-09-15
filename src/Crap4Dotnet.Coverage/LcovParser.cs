namespace Crap4Dotnet.Coverage;

public static class LcovParser
{
    public static CoverageData Parse(string lcovContent)
    {
        var hitsByFile = new Dictionary<string, Dictionary<int, int>>();
        Dictionary<int, int>? currentFileHits = null;

        foreach (var rawLine in lcovContent.Split('\n'))
        {
            var line = rawLine.Trim();

            if (line.StartsWith("SF:", StringComparison.Ordinal))
            {
                var fileName = line["SF:".Length..];
                currentFileHits = new Dictionary<int, int>();
                hitsByFile[fileName] = currentFileHits;
            }
            else if (line.StartsWith("DA:", StringComparison.Ordinal) && currentFileHits is not null)
            {
                var parts = line["DA:".Length..].Split(',');
                var number = int.Parse(parts[0]);
                var hits = int.Parse(parts[1]);
                currentFileHits[number] = hits;
            }
            else if (line == "end_of_record")
            {
                currentFileHits = null;
            }
        }

        return new CoverageData(hitsByFile);
    }
}
