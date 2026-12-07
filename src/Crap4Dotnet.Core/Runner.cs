using System.Globalization;
using System.Text.Json;
using Crap4Dotnet.Coverage;
using Crap4Dotnet.Crap;

namespace Crap4Dotnet.Core;

public static class Runner
{
    public static int Run(
        RunOptions options, TextWriter stdout, TextWriter stderr,
        ITestCommandRunner? testCommandRunner = null, ITargetPathResolver? targetPathResolver = null)
    {
        var baselineLoad = LoadBaseline(options.BaselinePath, stderr);
        if (baselineLoad.ExitCode is { } baselineExitCode)
        {
            return baselineExitCode;
        }

        var analysis = Analyze(options, testCommandRunner, targetPathResolver, stderr);
        if (analysis.ExitCode is { } analysisExitCode)
        {
            return analysisExitCode;
        }

        var entries = analysis.Entries!;
        var crapOffenders = FindCrapOffenders(options.CrapThreshold, entries, baselineLoad.Scores);
        WriteReport(options, entries.Select(e => e.Entry), stdout, BuildSummary(options, entries, crapOffenders));

        // Both gates report before the exit code is decided (ADR-0016).
        var offenderCount = CheckCognitiveGate(options.CognitiveThreshold, entries, stderr) +
                            ReportCrapOffenders(options.CrapThreshold, crapOffenders, stderr);

        ReportSkippedMembers(options.CrapThreshold, entries, stderr);

        return GateExitCode(offenderCount);
    }

    private static int GateExitCode(int offenderCount) => offenderCount > 0 ? 2 : 0;

    private readonly record struct Analysis(List<LocatedEntry>? Entries, int? ExitCode);

    private static Analysis Analyze(
        RunOptions options, ITestCommandRunner? testCommandRunner, ITargetPathResolver? targetPathResolver, TextWriter stderr)
    {
        var solutionPath = ResolveSolutionPath(options);
        var analysisRoot = ResolveCoverageRoot(solutionPath);
        var coverageSettings = LoadCoverageSettings(options.CoverageSettingsPath);
        var scope = new AnalysisScope(analysisRoot, new ExcludeMatcher(ConfigFile.ReadExcludes(analysisRoot).Concat(options.Excludes)));
        var projectPaths = ResolveProjectPaths(options, solutionPath, scope);

        if (projectPaths.Count == 0)
        {
            stderr.WriteLine($"error: no projects to analyze; found no single *.sln or *.slnx in {analysisRoot}, or every project is a test project or excluded. Pass -s or -p.");
            return new Analysis(null, 1);
        }

        var coverageResolution = ResolveCoverage(options, solutionPath, testCommandRunner, stderr);
        if (coverageResolution.ExitCode is { } exitCode)
        {
            return new Analysis(null, exitCode);
        }

        var coverageReportFilter = coverageSettings is null
            ? null
            : new CoverageReportFilter(coverageSettings, targetPathResolver ?? new MsBuildTargetPathResolver());
        return BuildAnalysis(options, solutionPath, scope, projectPaths, coverageResolution.CoverageData!, coverageReportFilter, stderr);
    }

    private static CoverageSettings? LoadCoverageSettings(string? path) =>
        path is null ? null : CoverageSettings.Load(path);

    private sealed record CoverageReportFilter(CoverageSettings Settings, ITargetPathResolver TargetPathResolver);

    private static Analysis BuildAnalysis(
        RunOptions options, string? solutionPath, AnalysisScope scope, List<string> projectPaths, CoverageData coverageData,
        CoverageReportFilter? coverageReportFilter, TextWriter stderr)
    {
        var entries = BuildEntries(options, solutionPath, scope, projectPaths, coverageData);
        var leftOutProjects = new HashSet<string>();
        if (coverageReportFilter is not null)
        {
            entries = ApplyCoverageReportExclusions(entries, coverageReportFilter.Settings, coverageReportFilter.TargetPathResolver, leftOutProjects, stderr);
        }

        if (FindProjectWithoutCoverage(solutionPath, scope, projectPaths.Except(leftOutProjects), coverageData) is { } uncovered)
        {
            stderr.WriteLine($"error: no coverage data found for project {uncovered}");
            return new Analysis(null, 1);
        }

        WarnAboutMissingCoverage(entries, stderr);
        if (entries.Count == 0)
        {
            stderr.WriteLine("error: no members to report; every source file is generated or excluded, or no member matches the module filters");
            return new Analysis(null, 1);
        }

        return new Analysis(entries, null);
    }

    // Members without coverage are skipped by the CRAP gate (ADR-0016); the
    // count keeps coverage exclusions visible.
    private static void ReportSkippedMembers(int? crapThreshold, IEnumerable<LocatedEntry> entries, TextWriter stderr)
    {
        if (crapThreshold is null)
        {
            return;
        }

        var skipped = entries.Count(e => e.Entry.Coverage is null);
        if (skipped > 0)
        {
            stderr.WriteLine($"gate: skipped {skipped} {(skipped == 1 ? "member" : "members")} without coverage data");
        }
    }

    /// <summary>A report entry with its member, file and project.</summary>
    private sealed record LocatedEntry(Complexity.ScoreableMember Member, string RelativePath, string ProjectPath, CrapEntry Entry);

    /// <summary>
    /// Lets the coverage report decide what the settings excluded; adds left-out projects to <c>leftOutProjects</c>
    /// (ADR-0020).
    /// </summary>
    private static List<LocatedEntry> ApplyCoverageReportExclusions(
        List<LocatedEntry> entries, CoverageSettings settings, ITargetPathResolver targetPathResolver,
        HashSet<string> leftOutProjects, TextWriter stderr)
    {
        var kept = new List<LocatedEntry>();
        var membersWithoutLines = 0;

        foreach (var project in entries.GroupBy(entry => entry.ProjectPath))
        {
            if (project.Any(entry => entry.Entry.Coverage is not null))
            {
                kept.AddRange(project.Where(entry => entry.Entry.Coverage is not null));
                membersWithoutLines += project.Count(entry => entry.Entry.Coverage is null);
            }
            else if (IsExcludedModule(project.Key, settings, targetPathResolver, stderr))
            {
                leftOutProjects.Add(project.Key);
                stderr.WriteLine($"note: left out {Path.GetFileName(project.Key)}: ModulePaths in the coverage settings exclude its assembly");
            }
            else
            {
                kept.AddRange(project);
            }
        }

        ReportMembersWithoutLines(membersWithoutLines, stderr);
        return kept;
    }

    private static void ReportMembersWithoutLines(int count, TextWriter stderr)
    {
        if (count > 0)
        {
            var noun = count == 1 ? "member" : "members";
            stderr.WriteLine($"note: left out {count} {noun} that the coverage report has no lines for (excluded by the coverage settings)");
        }
    }

    private static bool IsExcludedModule(string projectPath, CoverageSettings settings, ITargetPathResolver targetPathResolver, TextWriter stderr)
    {
        var targetPath = targetPathResolver.Resolve(projectPath);
        if (targetPath is null)
        {
            stderr.WriteLine($"warning: could not determine the assembly path of {Path.GetFileName(projectPath)}; ModulePaths not applied to it");
            return false;
        }

        return !settings.IncludesModule(targetPath);
    }

    private static void WarnAboutMissingCoverage(IEnumerable<LocatedEntry> entries, TextWriter stderr)
    {
        foreach (var entry in entries.Where(entry => entry.Entry.Coverage is null))
        {
            stderr.WriteLine($"warning: no coverage data for {Identity(entry.Member)} {Location(entry.Member, entry.RelativePath)}");
        }
    }

    // Opt-in gate (ADR-0014): runs after the full report is written, fails
    // only when a score is strictly greater than the threshold.
    private static int CheckCognitiveGate(int? threshold, IEnumerable<LocatedEntry> entries, TextWriter stderr)
    {
        if (threshold is not { } limit)
        {
            return 0;
        }

        var offenders = entries.Where(e => e.Member.CognitiveComplexityScore > limit).ToList();

        foreach (var offender in offenders)
        {
            var member = offender.Member;
            stderr.WriteLine($"gate: {Identity(member)} has cognitive complexity {member.CognitiveComplexityScore}, above threshold {limit} {Location(member, offender.RelativePath)}");
        }

        return offenders.Count;
    }

    private static TableSummary BuildSummary(RunOptions options, IReadOnlyList<LocatedEntry> entries, IReadOnlyList<(LocatedEntry Located, double? Score)> crapOffenders) =>
        options.CrapThreshold is { } limit
            ? new TableSummary(entries.Count, limit, entries.Count(e => CrapScore(e.Entry) > limit), crapOffenders.Count)
            : new TableSummary(entries.Count);

    // Opt-in gate (ADR-0016): members without coverage have no score and are skipped.
    // With a baseline, only the worst entry per identity key can offend, and only
    // when the key is new or that entry is worse than the baseline worst.
    private static List<(LocatedEntry Located, double? Score)> FindCrapOffenders(
        int? threshold, IEnumerable<LocatedEntry> entries, IReadOnlyDictionary<string, double?>? baseline)
    {
        if (threshold is not { } limit)
        {
            return [];
        }

        var scored = entries
            .Select(e => (Located: e, Score: CrapScore(e.Entry)))
            .Where(e => e.Score is not null)
            .ToList();
        var candidates = baseline is null ? scored : WorseThanBaseline(WorstPerKey(scored), baseline);

        return candidates.Where(e => e.Score > limit).ToList();
    }

    private static IEnumerable<(LocatedEntry Located, double? Score)> WorstPerKey(
        IEnumerable<(LocatedEntry Located, double? Score)> scored) =>
        scored
            .GroupBy(e => IdentityKey(e.Located.Entry.Namespace, e.Located.Entry.TypeName, e.Located.Entry.Name))
            .Select(g => g.MaxBy(e => e.Score));

    // A key is new when the baseline lacks it or holds no score for it.
    private static IEnumerable<(LocatedEntry Located, double? Score)> WorseThanBaseline(
        IEnumerable<(LocatedEntry Located, double? Score)> worst, IReadOnlyDictionary<string, double?> baseline) =>
        worst.Where(e =>
            baseline.GetValueOrDefault(IdentityKey(e.Located.Entry.Namespace, e.Located.Entry.TypeName, e.Located.Entry.Name)) is not { } baselineScore
            || e.Score > baselineScore);

    private static string IdentityKey(string? ns, string? typeName, string? name) => $"{ns}.{typeName}.{name}";

    private static double? WorseOf(double? a, double? b) =>
        a is null ? b : b is null ? a : Math.Max(a.Value, b.Value);

    private readonly record struct BaselineLoad(IReadOnlyDictionary<string, double?>? Scores, int? ExitCode);

    // Worst CRAP score per identity key; a key with no score at all maps to
    // null and is treated like a new key.
    private static BaselineLoad LoadBaseline(string? path, TextWriter stderr)
    {
        if (path is null)
        {
            return new BaselineLoad(null, null);
        }

        try
        {
            return new BaselineLoad(ParseBaseline(File.ReadAllText(path)), null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            stderr.WriteLine($"error: cannot read baseline {path}: {ex.Message}");
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            stderr.WriteLine($"error: invalid baseline {path}: {ex.Message}");
        }

        return new BaselineLoad(null, 1);
    }

    private static Dictionary<string, double?> ParseBaseline(string content)
    {
        using var document = JsonDocument.Parse(content);
        var scores = new Dictionary<string, double?>();
        foreach (var entry in document.RootElement.GetProperty("entries").EnumerateArray())
        {
            var key = IdentityKey(
                entry.GetProperty("namespace").GetString(),
                entry.GetProperty("typeName").GetString(),
                entry.GetProperty("name").GetString());
            var crap = entry.GetProperty("crap");
            double? score = crap.ValueKind == JsonValueKind.Number ? crap.GetDouble() : null;
            scores[key] = WorseOf(scores.GetValueOrDefault(key), score);
        }

        return scores;
    }

    private static int ReportCrapOffenders(int? threshold, IReadOnlyList<(LocatedEntry Located, double? Score)> offenders, TextWriter stderr)
    {
        foreach (var (offender, score) in offenders)
        {
            var member = offender.Member;
            stderr.WriteLine($"gate: {Identity(member)} has CRAP score {score!.Value.ToString("F2", CultureInfo.InvariantCulture)}, above threshold {threshold} {Location(member, offender.RelativePath)}");
        }

        return offenders.Count;
    }

    private static double? CrapScore(CrapEntry entry) =>
        entry.Coverage is { } coverage ? CrapCalculator.ComputeScore(entry.Complexity, coverage) : null;

    private static string? ResolveSolutionPath(RunOptions options)
    {
        if (options.SolutionPath is not null || options.ProjectPaths.Count > 0)
        {
            return options.SolutionPath;
        }

        return DiscoverSolution(Directory.GetCurrentDirectory());
    }

    private static List<string> ResolveProjectPaths(RunOptions options, string? solutionPath, AnalysisScope scope)
    {
        var projectPaths = options.ProjectPaths.Select(Path.GetFullPath).ToList();

        if (solutionPath is not null)
        {
            projectPaths.AddRange(SolutionParser.For(solutionPath).GetProjectPaths(solutionPath));
        }

        return projectPaths
            .Distinct()
            .Where(path => !TestProjectDetector.IsTestProject(path))
            .Where(scope.IncludesProject)
            .ToList();
    }

    private static string ResolveCoverageRoot(string? solutionPath) =>
        solutionPath is not null
            ? Path.GetDirectoryName(Path.GetFullPath(solutionPath))!
            : Directory.GetCurrentDirectory();

    private readonly record struct CoverageResolution(CoverageData? CoverageData, int? ExitCode);

    // A solution with multiple test projects produces one coverage.cobertura.xml
    // per project; each only records hits for what that project's own tests
    // executed in-process. Discovered reports are merged (CoberturaParser.Parse
    // takes the max hit count per file+line across all of them) rather than
    // picking a single "newest" file, whose blind spots would otherwise
    // silently win over every other project's real coverage data.
    private static CoverageResolution ResolveCoverage(
        RunOptions options, string? solutionPath, ITestCommandRunner? testCommandRunner, TextWriter stderr)
    {
        if (!options.UseExistingCoverage)
        {
            return RunCoverageCommandAndDiscover(options, solutionPath, testCommandRunner, stderr);
        }

        if (options.CoveragePaths.Count > 0)
        {
            return ReadExplicitCoverage(options.CoveragePaths, stderr);
        }

        if (options.LcovPath is not null)
        {
            return new CoverageResolution(LcovParser.Parse(File.ReadAllText(options.LcovPath)), null);
        }

        return DiscoverExistingCoverage(solutionPath, stderr);
    }

    private static CoverageResolution RunCoverageCommandAndDiscover(
        RunOptions options, string? solutionPath, ITestCommandRunner? testCommandRunner, TextWriter stderr)
    {
        var searchRoot = ResolveCoverageRoot(solutionPath);
        DeleteStaleCoverageOutput(searchRoot);

        var command = SelectCoverageCommand(options, solutionPath, searchRoot, stderr);
        var exitCode = (testCommandRunner ?? new ProcessTestCommandRunner(stderr)).Run(command, searchRoot);

        // A non-zero exit code alone doesn't mean coverage collection failed:
        // `dotnet test` also exits non-zero when any test fails, even though it
        // still writes a coverage.cobertura.xml for the tests that did run.
        var coveragePaths = FindAllCoberturaFiles(searchRoot);
        if (coveragePaths.Count == 0)
        {
            if (exitCode != 0)
            {
                stderr.WriteLine($"error: coverage command failed with exit code {exitCode}: {command}");
                return new CoverageResolution(null, exitCode);
            }

            stderr.WriteLine($"error: no *.cobertura.xml found under a TestResults folder in {searchRoot} after running tests: {command}");
            return new CoverageResolution(null, 1);
        }

        if (exitCode != 0)
        {
            stderr.WriteLine($"warning: coverage command exited with code {exitCode} (some tests may have failed); using the coverage report it produced anyway: {command}");
        }

        return new CoverageResolution(CoberturaParser.Parse(coveragePaths.Select(File.ReadAllText)), null);
    }

    /// <summary>A custom command runs in the shell exactly as typed; quoting is the caller's job.</summary>
    private static TestCommand SelectCoverageCommand(RunOptions options, string? solutionPath, string workingDirectory, TextWriter stderr) =>
        options.CoverageCommand is { } customCommand
            ? TestCommand.Shell(customCommand)
            : DefaultCoverageCommand(solutionPath, workingDirectory, options.CoverageSettingsPath, stderr);

    /// <summary>
    /// Names the solution: <c>dotnet test</c> fails without one next to both a .sln and a .slnx (ADR-0005). Coverlet
    /// ignores coverage settings files (ADR-0020).
    /// </summary>
    private static TestCommand VsTestCoverageCommand(string? solutionPath, string? coverageSettingsPath, TextWriter stderr)
    {
        if (coverageSettingsPath is not null)
        {
            stderr.WriteLine("note: the VSTest coverage run (Coverlet) does not read --coverage-settings; only its ModulePaths list is applied, to the report");
        }

        return solutionPath is not null
            ? TestCommand.Dotnet("test", Path.GetFileName(solutionPath), "--collect:XPlat Code Coverage")
            : TestCommand.Dotnet("test", "--collect:XPlat Code Coverage");
    }

    private static CoverageResolution DiscoverExistingCoverage(string? solutionPath, TextWriter stderr)
    {
        var searchRoot = ResolveCoverageRoot(solutionPath);
        var coveragePaths = FindAllCoberturaFiles(searchRoot);

        if (coveragePaths.Count == 0)
        {
            stderr.WriteLine($"error: no *.cobertura.xml found under a TestResults folder in {searchRoot}; pass --coverage-path or --lcov, or omit --use-existing-coverage to run tests");
            return new CoverageResolution(null, 1);
        }

        return new CoverageResolution(CoberturaParser.Parse(coveragePaths.Select(File.ReadAllText)), null);
    }

    // A non-test project with no coverage entry for any of its files means
    // the coverage run is broken (ADR-0016); test projects are already
    // excluded from projectPaths.
    private static string? FindProjectWithoutCoverage(
        string? solutionPath, AnalysisScope scope, IEnumerable<string> projectPaths, CoverageData coverageData)
    {
        foreach (var projectPath in projectPaths)
        {
            var projectDirectory = Path.GetDirectoryName(projectPath)!;
            var rootDirectory = solutionPath is not null
                ? Path.GetDirectoryName(Path.GetFullPath(solutionPath))!
                : Path.GetDirectoryName(projectDirectory)!;

            var hasCoverage = EnumerateSourceFiles(projectDirectory, scope).Any(file =>
                coverageData.HasFile(Path.GetRelativePath(rootDirectory, file).Replace(Path.DirectorySeparatorChar, '/')));

            if (!hasCoverage)
            {
                return Path.GetFileNameWithoutExtension(projectPath);
            }
        }

        return null;
    }

    /// <summary>
    /// Uses <c>--coverage</c> under Microsoft.Testing.Platform, where <c>--collect</c> does not exist (ADR-0005).
    /// </summary>
    internal static TestCommand DefaultCoverageCommand(
        string? solutionPath, string workingDirectory, string? coverageSettingsPath, TextWriter stderr) =>
        TestRunnerDetector.UsesMicrosoftTestingPlatform(workingDirectory)
            ? MtpCoverageCommand(solutionPath, coverageSettingsPath)
            : VsTestCoverageCommand(solutionPath, coverageSettingsPath, stderr);

    private static TestCommand MtpCoverageCommand(string? solutionPath, string? coverageSettingsPath)
    {
        var arguments = new List<string> { "test" };
        if (solutionPath is not null)
        {
            arguments.AddRange(["--solution", Path.GetFileName(solutionPath)]);
        }

        arguments.AddRange(["--coverage", "--coverage-output-format", "cobertura", "--results-directory", "TestResults/crap4dotnet"]);
        if (coverageSettingsPath is not null)
        {
            arguments.AddRange(["--coverage-settings", Path.GetFullPath(coverageSettingsPath)]);
        }

        return TestCommand.Dotnet([.. arguments]);
    }

    private static CoverageResolution ReadExplicitCoverage(IReadOnlyList<string> coveragePaths, TextWriter stderr)
    {
        var errors = coveragePaths.Select(FindCoveragePathError).OfType<string>().ToList();
        if (errors.Count > 0)
        {
            foreach (var error in errors)
            {
                stderr.WriteLine(error);
            }

            return new CoverageResolution(null, 1);
        }

        // Overlapping paths (a directory and a report inside it) must not read the same file twice.
        var files = coveragePaths.SelectMany(ExpandCoveragePath).Select(Path.GetFullPath).Distinct(StringComparer.Ordinal);
        return new CoverageResolution(CoberturaParser.Parse(files.Select(File.ReadAllText)), null);
    }

    // Each path must yield at least one report: an empty directory fails even next to valid reports.
    private static string? FindCoveragePathError(string path)
    {
        if (File.Exists(path))
        {
            return null;
        }

        if (!Directory.Exists(path))
        {
            return $"error: coverage path not found: {path}";
        }

        return EnumerateCoberturaFiles(path).Any() ? null : $"error: no *.cobertura.xml found in {path}";
    }

    private static IEnumerable<string> ExpandCoveragePath(string path) =>
        Directory.Exists(path) ? EnumerateCoberturaFiles(path) : [path];

    private static List<LocatedEntry> BuildEntries(
        RunOptions options, string? solutionPath, AnalysisScope scope,
        IEnumerable<string> projectPaths, CoverageData coverageData)
    {
        var entries = new List<LocatedEntry>();

        foreach (var projectPath in projectPaths)
        {
            entries.AddRange(BuildEntriesForProject(options, solutionPath, scope, projectPath, coverageData));
        }

        return entries;
    }

    private static IEnumerable<LocatedEntry> BuildEntriesForProject(
        RunOptions options, string? solutionPath, AnalysisScope scope,
        string projectPath, CoverageData coverageData)
    {
        var projectDirectory = Path.GetDirectoryName(projectPath)!;
        var coverageRootDirectory = solutionPath is not null
            ? Path.GetDirectoryName(Path.GetFullPath(solutionPath))!
            : Path.GetDirectoryName(projectDirectory)!;
        foreach (var file in EnumerateSourceFiles(projectDirectory, scope))
        {
            foreach (var entry in BuildEntriesForFile(options, coverageRootDirectory, projectPath, file, coverageData))
            {
                yield return entry;
            }
        }
    }

    private static IEnumerable<string> EnumerateSourceFiles(string projectDirectory, AnalysisScope scope) =>
        Directory
            .EnumerateFiles(projectDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(file => IsAnalyzedSourceFile(file, scope));

    private static bool IsAnalyzedSourceFile(string file, AnalysisScope scope) =>
        !IsBuildOutputPath(file) &&
        !Complexity.GeneratedCodeDetector.IsGeneratedFileName(file) &&
        scope.IncludesSourceFile(file);

    private static bool IsBuildOutputPath(string file) =>
        file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") ||
        file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}");

    private static IEnumerable<LocatedEntry> BuildEntriesForFile(
        RunOptions options, string coverageRootDirectory, string projectPath, string file, CoverageData coverageData)
    {
        var projectName = Path.GetFileNameWithoutExtension(projectPath);
        var relativePath = Path.GetRelativePath(coverageRootDirectory, file).Replace(Path.DirectorySeparatorChar, '/');
        var members = Complexity.ComplexityAnalyzer.Analyze(File.ReadAllText(file));

        foreach (var member in members)
        {
            if (!MatchesFilters(options.ModuleFilters, projectName, member.Namespace))
            {
                continue;
            }

            yield return new LocatedEntry(member, relativePath, projectPath, BuildEntry(member, relativePath, coverageData));
        }
    }

    private static CrapEntry BuildEntry(Complexity.ScoreableMember member, string relativePath, CoverageData coverageData)
    {
        var coverage = coverageData.GetRangeCoverage(relativePath, member.StartLine, member.EndLine);
        return new CrapEntry(member.Name, member.Namespace, member.TypeName, member.ComplexityScore, member.CognitiveComplexityScore, coverage, null, relativePath, member.StartLine);
    }

    private static string Identity(Complexity.ScoreableMember member) =>
        $"{member.Namespace}.{member.TypeName}.{member.Name}";

    private static string Location(Complexity.ScoreableMember member, string relativePath) =>
        $"({relativePath}:{member.StartLine}-{member.EndLine})";

    private static void WriteReport(RunOptions options, IEnumerable<CrapEntry> entries, TextWriter stdout, TableSummary summary)
    {
        var scored = CrapCalculator.ScoreAndSort(entries);
        var displayed = scored
            .Where(e => options.MinCrap is not { } min || e.Score is null || e.Score >= min)
            .ToList();
        stdout.Write(ReportFormatter.FormatTable(displayed, summary));

        var metricsDirectory = Path.GetDirectoryName(options.MetricsOutputPath);
        if (!string.IsNullOrEmpty(metricsDirectory))
        {
            Directory.CreateDirectory(metricsDirectory);
        }

        File.WriteAllText(options.MetricsOutputPath, ReportFormatter.FormatJson(scored));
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

    /// <summary>The only .sln or .slnx, or the .slnx of a same-named pair; otherwise null.</summary>
    internal static string? DiscoverSolution(string directory)
    {
        var solutionFiles = Directory.GetFiles(directory)
            .Where(path => IsSolutionExtension(Path.GetExtension(path)))
            .ToList();

        return solutionFiles.Count switch
        {
            1 => solutionFiles[0],
            2 => MigratedSlnx(solutionFiles),
            _ => null,
        };
    }

    private static bool IsSolutionExtension(string extension) =>
        extension.Equals(".sln", StringComparison.OrdinalIgnoreCase) ||
        extension.Equals(".slnx", StringComparison.OrdinalIgnoreCase);

    private static string? MigratedSlnx(List<string> solutionFiles)
    {
        var slnxFiles = solutionFiles.Where(path => Path.GetExtension(path).Equals(".slnx", StringComparison.OrdinalIgnoreCase)).ToList();
        var sameName = solutionFiles.Select(Path.GetFileNameWithoutExtension).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1;
        return sameName && slnxFiles.Count == 1 ? slnxFiles[0] : null;
    }

    private static void DeleteStaleCoverageOutput(string searchRoot)
    {
        foreach (var testResultsDirectory in Directory.EnumerateDirectories(searchRoot, "TestResults", SearchOption.AllDirectories))
        {
            Directory.Delete(testResultsDirectory, recursive: true);
        }
    }

    /// <summary>
    /// Coverlet writes coverage.cobertura.xml, Microsoft.Testing.Platform &lt;guid&gt;.cobertura.xml.
    /// </summary>
    private static IReadOnlyList<string> FindAllCoberturaFiles(string searchRoot)
    {
        return EnumerateCoberturaFiles(searchRoot)
            .Where(path => path.Split(Path.DirectorySeparatorChar).Contains("TestResults"))
            .ToList();
    }

    private static IEnumerable<string> EnumerateCoberturaFiles(string directory) =>
        Directory
            .EnumerateFiles(directory, "*.cobertura.xml", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.Ordinal);
}
