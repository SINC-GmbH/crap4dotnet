using Crap4Dotnet.Coverage;
using Crap4Dotnet.Crap;

namespace Crap4Dotnet.Core;

public static class Runner
{
    public static int Run(RunOptions options, TextWriter stdout, TextWriter stderr)
    {
        var solutionPath = options.SolutionPath;
        if (solutionPath is null && options.ProjectPaths.Count == 0)
        {
            solutionPath = DiscoverSolution(Directory.GetCurrentDirectory());
        }

        var projectPaths = options.ProjectPaths
            .Select(path => Path.GetFullPath(path))
            .ToList();

        if (solutionPath is not null)
        {
            projectPaths.AddRange(SolutionParser.GetProjectPaths(solutionPath));
        }

        projectPaths = projectPaths
            .Distinct()
            .Where(path => !TestProjectDetector.IsTestProject(path))
            .ToList();

        var coverageData = options.LcovPath is not null
            ? LcovParser.Parse(File.ReadAllText(options.LcovPath))
            : CoberturaParser.Parse(File.ReadAllText(options.CoveragePath!));

        var entries = new List<CrapEntry>();

        foreach (var projectPath in projectPaths)
        {
            var projectDirectory = Path.GetDirectoryName(projectPath)!;
            var coverageRootDirectory = solutionPath is not null
                ? Path.GetDirectoryName(Path.GetFullPath(solutionPath))!
                : Path.GetDirectoryName(projectDirectory)!;
            var projectName = Path.GetFileNameWithoutExtension(projectPath);

            foreach (var file in Directory.EnumerateFiles(projectDirectory, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") ||
                    file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
                {
                    continue;
                }

                var relativePath = Path.GetRelativePath(coverageRootDirectory, file).Replace(Path.DirectorySeparatorChar, '/');
                var members = Complexity.ComplexityAnalyzer.Analyze(File.ReadAllText(file));

                foreach (var member in members)
                {
                    if (!MatchesFilters(options.ModuleFilters, projectName, member.Namespace, member.TypeName))
                    {
                        continue;
                    }

                    var coverage = coverageData.GetRangeCoverage(relativePath, member.StartLine, member.EndLine);
                    if (coverage is null)
                    {
                        stderr.WriteLine($"warning: no coverage data for {member.Namespace}.{member.TypeName}.{member.Name} ({relativePath}:{member.StartLine}-{member.EndLine})");
                    }

                    entries.Add(new CrapEntry(member.Name, member.Namespace, member.TypeName, member.ComplexityScore, coverage, null));
                }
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

    private static bool MatchesFilters(IReadOnlyList<string> filters, string projectName, string ns, string typeName)
    {
        if (filters.Count == 0)
        {
            return true;
        }

        return filters.Any(filter =>
            projectName.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
            ns.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
            typeName.Contains(filter, StringComparison.OrdinalIgnoreCase));
    }

    private static string? DiscoverSolution(string directory)
    {
        var solutionFiles = Directory.GetFiles(directory, "*.sln");
        return solutionFiles.Length == 1 ? solutionFiles[0] : null;
    }
}
