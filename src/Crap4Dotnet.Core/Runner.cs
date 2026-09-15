using Crap4Dotnet.Coverage;
using Crap4Dotnet.Crap;

namespace Crap4Dotnet.Core;

public static class Runner
{
    public static int Run(RunOptions options, TextWriter stdout, TextWriter stderr)
    {
        var projectDirectory = Path.GetDirectoryName(Path.GetFullPath(options.ProjectPath))!;
        var solutionRootDirectory = Path.GetDirectoryName(projectDirectory)!;

        var coverageData = options.LcovPath is not null
            ? LcovParser.Parse(File.ReadAllText(options.LcovPath))
            : CoberturaParser.Parse(File.ReadAllText(options.CoveragePath!));

        var entries = new List<CrapEntry>();

        foreach (var file in Directory.EnumerateFiles(projectDirectory, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") ||
                file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(solutionRootDirectory, file).Replace(Path.DirectorySeparatorChar, '/');
            var members = Complexity.ComplexityAnalyzer.Analyze(File.ReadAllText(file));

            foreach (var member in members)
            {
                var coverage = coverageData.GetRangeCoverage(relativePath, member.StartLine, member.EndLine);
                if (coverage is null)
                {
                    stderr.WriteLine($"warning: no coverage data for {member.Namespace}.{member.TypeName}.{member.Name} ({relativePath}:{member.StartLine}-{member.EndLine})");
                }

                entries.Add(new CrapEntry(member.Name, member.Namespace, member.TypeName, member.ComplexityScore, coverage, null));
            }
        }

        var scored = CrapCalculator.ScoreAndSort(entries);

        stdout.Write(ReportFormatter.FormatTable(scored));

        var metricsDirectory = Path.GetDirectoryName(options.MetricsOutputPath);
        if (!string.IsNullOrEmpty(metricsDirectory))
        {
            Directory.CreateDirectory(metricsDirectory);
        }

        File.WriteAllText(options.MetricsOutputPath, ReportFormatter.FormatJson(scored));

        return 0;
    }
}
