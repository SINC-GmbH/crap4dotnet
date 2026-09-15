using Crap4Dotnet.Coverage;
using Crap4Dotnet.Crap;

namespace Crap4Dotnet.Core;

public static class Runner
{
    public static int Run(RunOptions options, TextWriter stdout, TextWriter stderr, ITestCommandRunner? testCommandRunner = null)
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

        var explicitCoveragePath = options.CoveragePath;
        var explicitLcovPath = options.LcovPath;
        IReadOnlyList<string>? discoveredCoveragePaths = null;

        if (!options.UseExistingCoverage)
        {
            var searchRoot = solutionPath is not null
                ? Path.GetDirectoryName(Path.GetFullPath(solutionPath))!
                : Directory.GetCurrentDirectory();

            DeleteStaleCoverageOutput(searchRoot);

            var command = options.CoverageCommand ?? "dotnet test --collect:\"XPlat Code Coverage\"";
            var exitCode = (testCommandRunner ?? new ProcessTestCommandRunner()).Run(command, searchRoot);

            if (exitCode != 0)
            {
                stderr.WriteLine($"error: coverage command failed with exit code {exitCode}: {command}");
                return exitCode;
            }

            explicitLcovPath = null;
            explicitCoveragePath = null;
            discoveredCoveragePaths = FindAllCoberturaFiles(searchRoot);
            if (discoveredCoveragePaths.Count == 0)
            {
                stderr.WriteLine($"error: no coverage.cobertura.xml found under {searchRoot} after running tests");
                return 1;
            }
        }
        else if (explicitCoveragePath is null && explicitLcovPath is null)
        {
            var searchRoot = solutionPath is not null
                ? Path.GetDirectoryName(Path.GetFullPath(solutionPath))!
                : Directory.GetCurrentDirectory();

            discoveredCoveragePaths = FindAllCoberturaFiles(searchRoot);
            if (discoveredCoveragePaths.Count == 0)
            {
                stderr.WriteLine($"error: no coverage.cobertura.xml found under {searchRoot}; pass --coverage-path or --lcov, or omit --use-existing-coverage to run tests");
                return 1;
            }
        }

        // A solution with multiple test projects produces one coverage.cobertura.xml
        // per project; each only records hits for what that project's own tests
        // executed in-process. Discovered reports are merged (CoberturaParser.Parse
        // takes the max hit count per file+line across all of them) rather than
        // picking a single "newest" file, whose blind spots would otherwise
        // silently win over every other project's real coverage data.
        var coverageData = explicitLcovPath is not null
            ? LcovParser.Parse(File.ReadAllText(explicitLcovPath))
            : explicitCoveragePath is not null
                ? CoberturaParser.Parse(File.ReadAllText(explicitCoveragePath))
                : CoberturaParser.Parse(discoveredCoveragePaths!.Select(File.ReadAllText));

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
                    if (!MatchesFilters(options.ModuleFilters, projectName, member.Namespace))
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

    private static bool MatchesFilters(IReadOnlyList<string> filters, string projectName, string ns)
    {
        if (filters.Count == 0)
        {
            return true;
        }

        return filters.Any(filter =>
            projectName.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
            ns.Contains(filter, StringComparison.OrdinalIgnoreCase));
    }

    private static string? DiscoverSolution(string directory)
    {
        var solutionFiles = Directory.GetFiles(directory, "*.sln");
        return solutionFiles.Length == 1 ? solutionFiles[0] : null;
    }

    private static void DeleteStaleCoverageOutput(string searchRoot)
    {
        foreach (var testResultsDirectory in Directory.EnumerateDirectories(searchRoot, "TestResults", SearchOption.AllDirectories))
        {
            Directory.Delete(testResultsDirectory, recursive: true);
        }
    }

    private static IReadOnlyList<string> FindAllCoberturaFiles(string searchRoot)
    {
        return Directory
            .EnumerateFiles(searchRoot, "coverage.cobertura.xml", SearchOption.AllDirectories)
            .Where(path => path.Split(Path.DirectorySeparatorChar).Contains("TestResults"))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToList();
    }
}
