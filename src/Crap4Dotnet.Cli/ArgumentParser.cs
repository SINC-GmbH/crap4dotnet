using System.Globalization;
using Crap4Dotnet.Core;

namespace Crap4Dotnet.Cli;

public static class ArgumentParser
{
    public const string HelpText = """
        crap4dotnet [module-filter ...]

          -h, --help                    Show this help text.
          -p, --project <path>          Path to a .csproj. May be repeated.
          -s, --solution <path>         Path to a .sln or .slnx. Default: discover one in cwd.
              --use-existing-coverage   Skip running `dotnet test`; use existing coverage files.
              --coverage-path <path>    Cobertura XML file, or directory searched for *.cobertura.xml. May be repeated;
                                        all reports are merged. Default: all **/TestResults/**/*.cobertura.xml.
              --lcov <path>             Read LCOV instead of Cobertura.
              --coverage-command <cmd>  Custom command to run instead of the default `dotnet test` coverage run
                                        (VSTest `--collect:"XPlat Code Coverage"`, or `--coverage` under
                                        Microsoft.Testing.Platform per global.json).
                                        Passed to the shell (cmd /c or sh -c) as given.
              --coverage-settings <path> Microsoft.CodeCoverage settings (.xml or .runsettings), passed to the
                                        default Microsoft.Testing.Platform run. Members the coverage report then
                                        omits are left out instead of shown as N/A.
              --exclude <glob>          Skip projects and source files whose path relative to the solution
                                        folder matches. May be repeated; adds to `exclude` in .crap4dotnet.json.
              --cognitive-threshold [n] Fail (exit 2) if any member's cognitive complexity exceeds n. Default n: 15.
              --crap-threshold [n]      Fail (exit 2) if any member's CRAP score exceeds n. Default n: 30.
              --baseline <path>         With --crap-threshold: fail only on members that are new or worse than in <path>.
              --output <path>           Write the report to <path>. Default: .metrics/crap.json.
              --min-crap <n>            Hide entries with a CRAP score below n in the table only (report file and gates see all entries).

          module-filter   optional project/namespace-name fragment(s) to restrict analysis
        """;

    private static readonly Dictionary<string, Action<MutableOptions, ArgCursor>> FlagHandlers = new()
    {
        ["-p"] = (o, c) => o.ProjectPaths.Add(c.TakeNext("-p/--project")),
        ["--project"] = (o, c) => o.ProjectPaths.Add(c.TakeNext("-p/--project")),
        ["-s"] = (o, c) => o.SolutionPath = c.TakeNext("-s/--solution"),
        ["--solution"] = (o, c) => o.SolutionPath = c.TakeNext("-s/--solution"),
        ["--use-existing-coverage"] = (o, _) => o.UseExistingCoverage = true,
        ["--coverage-path"] = (o, c) => o.CoveragePaths.Add(c.TakeNext("--coverage-path")),
        ["--lcov"] = (o, c) => o.LcovPath = c.TakeNext("--lcov"),
        ["--coverage-command"] = (o, c) => o.CoverageCommand = c.TakeNext("--coverage-command"),
        ["--coverage-settings"] = (o, c) => o.CoverageSettingsPath = c.TakeNext("--coverage-settings"),
        ["--exclude"] = (o, c) => o.Excludes.Add(c.TakeNext("--exclude")),
        ["--cognitive-threshold"] = (o, c) => o.CognitiveThreshold = TakeThreshold(c, "--cognitive-threshold", DefaultCognitiveThreshold),
        ["--crap-threshold"] = (o, c) => o.CrapThreshold = TakeThreshold(c, "--crap-threshold", DefaultCrapThreshold),
        ["--baseline"] = (o, c) => o.BaselinePath = c.TakeNext("--baseline"),
        ["--output"] = (o, c) => o.MetricsOutputPath = c.TakeNext("--output"),
        ["--min-crap"] = (o, c) => o.MinCrap = TakeMinCrap(c),
    };

    private const int DefaultCognitiveThreshold = 15;
    private const int DefaultCrapThreshold = 30;

    public static ParseResult Parse(string[] args)
    {
        var options = new MutableOptions();
        var cursor = new ArgCursor(args);

        try
        {
            for (cursor.Index = 0; cursor.Index < args.Length; cursor.Index++)
            {
                ProcessArgument(cursor.Current, options, cursor);
            }

            ValidateCoverageFlags(options);
            ValidateBaselineFlag(options);
        }
        catch (HelpRequestedException)
        {
            return ParseResult.Help();
        }
        catch (CliUsageException ex)
        {
            return ParseResult.Error(ex.Message);
        }

        return ParseResult.Success(ToRunOptions(options));
    }

    private static void ProcessArgument(string arg, MutableOptions options, ArgCursor cursor)
    {
        if (arg is "-h" or "--help")
        {
            throw new HelpRequestedException();
        }

        if (FlagHandlers.TryGetValue(arg, out var handler))
        {
            handler(options, cursor);
            return;
        }

        ProcessPositional(arg, options);
    }

    private static void ProcessPositional(string arg, MutableOptions options)
    {
        if (arg.StartsWith('-'))
        {
            throw new CliUsageException($"unknown option '{arg}'");
        }

        options.ModuleFilters.Add(arg);
    }

    // Flags with an optional value (ADR-0014, ADR-0016): an integer after it is
    // the threshold; nothing, or another option, means the default. Anything
    // else is an error, never a module filter.
    private static int TakeThreshold(ArgCursor cursor, string flag, int defaultValue)
    {
        if (TryParseThreshold(cursor.PeekNext(), out var threshold))
        {
            cursor.Index++;
            return RequireNonNegative(threshold, flag);
        }

        return DefaultUnlessValueGiven(cursor.PeekNext(), flag, defaultValue);
    }

    private static double TakeMinCrap(ArgCursor cursor)
    {
        var value = cursor.TakeNext("--min-crap");
        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var min) && min >= 0
            ? min
            : throw new CliUsageException("--min-crap expects a non-negative number");
    }

    // A leading `-` is parsed so a negative value gets its own error; a
    // leading `+` is not an integer here.
    private static bool TryParseThreshold(string? next, out int threshold) =>
        int.TryParse(next, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out threshold) &&
        !next!.StartsWith('+');

    private static int RequireNonNegative(int threshold, string flag) =>
        threshold >= 0
            ? threshold
            : throw new CliUsageException($"{flag} must be a non-negative integer");

    private static int DefaultUnlessValueGiven(string? next, string flag, int defaultValue) =>
        next is null || next.StartsWith('-')
            ? defaultValue
            : throw new CliUsageException($"{flag} expects an integer");

    private static void ValidateCoverageFlags(MutableOptions options)
    {
        if (BothCoverageSourcesGiven(options))
        {
            throw new CliUsageException("--coverage-path and --lcov are mutually exclusive");
        }

        if (RequiresUseExistingCoverageOrCommand(options))
        {
            throw new CliUsageException("--coverage-path and --lcov require --use-existing-coverage or --coverage-command (otherwise the default `dotnet test` run would overwrite the path you gave)");
        }
    }

    private static void ValidateBaselineFlag(MutableOptions options)
    {
        if (options.BaselinePath is not null && options.CrapThreshold is null)
        {
            throw new CliUsageException("--baseline requires --crap-threshold");
        }
    }

    private static bool BothCoverageSourcesGiven(MutableOptions options) =>
        options.CoveragePaths.Count > 0 && options.LcovPath is not null;

    private static bool RequiresUseExistingCoverageOrCommand(MutableOptions options) =>
        HasExplicitCoveragePath(options) && !options.UseExistingCoverage && options.CoverageCommand is null;

    private static bool HasExplicitCoveragePath(MutableOptions options) =>
        options.CoveragePaths.Count > 0 || options.LcovPath is not null;

    private static RunOptions ToRunOptions(MutableOptions options) => new()
    {
        ProjectPaths = options.ProjectPaths,
        SolutionPath = options.SolutionPath,
        ModuleFilters = options.ModuleFilters,
        UseExistingCoverage = options.UseExistingCoverage,
        CoveragePaths = options.CoveragePaths,
        LcovPath = options.LcovPath,
        CoverageCommand = options.CoverageCommand,
        CoverageSettingsPath = options.CoverageSettingsPath,
        CognitiveThreshold = options.CognitiveThreshold,
        CrapThreshold = options.CrapThreshold,
        BaselinePath = options.BaselinePath,
        MinCrap = options.MinCrap,
        MetricsOutputPath = options.MetricsOutputPath,
        Excludes = options.Excludes,
    };

    private sealed class MutableOptions
    {
        public List<string> ProjectPaths { get; } = [];
        public string? SolutionPath { get; set; }
        public List<string> CoveragePaths { get; } = [];
        public string? LcovPath { get; set; }
        public string? CoverageCommand { get; set; }
        public string? CoverageSettingsPath { get; set; }
        public bool UseExistingCoverage { get; set; }
        public int? CognitiveThreshold { get; set; }
        public int? CrapThreshold { get; set; }
        public string? BaselinePath { get; set; }
        public double? MinCrap { get; set; }
        public string MetricsOutputPath { get; set; } = new RunOptions { UseExistingCoverage = false }.MetricsOutputPath;
        public List<string> ModuleFilters { get; } = [];
        public List<string> Excludes { get; } = [];
    }

    private sealed class ArgCursor(string[] args)
    {
        public int Index { get; set; }

        public string Current => args[Index];

        private bool HasNext => Index + 1 < args.Length;

        public string? PeekNext() => HasNext ? args[Index + 1] : null;

        public string TakeNext(string optionName)
        {
            if (!HasNext)
            {
                throw new CliUsageException($"missing value for option '{optionName}'");
            }

            Index++;
            return args[Index];
        }
    }

    private sealed class HelpRequestedException : Exception;
}

public sealed class ParseResult
{
    public bool ShowHelp { get; private init; }

    public RunOptions? Options { get; private init; }

    public string? ErrorMessage { get; private init; }

    public static ParseResult Help() => new() { ShowHelp = true };

    public static ParseResult Success(RunOptions options) => new() { Options = options };

    public static ParseResult Error(string message) => new() { ErrorMessage = message };
}

internal sealed class CliUsageException(string message) : Exception(message);
