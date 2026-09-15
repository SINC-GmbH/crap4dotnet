using Crap4Dotnet.Core;

namespace Crap4Dotnet.Cli;

public static class ArgumentParser
{
    public const string HelpText = """
        crap4dotnet [module-filter ...]

          -h, --help                    Show this help text.
          -p, --project <path>          Path to a .csproj. May be repeated.
          -s, --solution <path>         Path to a .sln. Default: discover one in cwd.
              --use-existing-coverage   Skip running `dotnet test`; use existing coverage file.
              --coverage-path <path>    Cobertura XML to read. Default: newest **/TestResults/**/coverage.cobertura.xml.
              --lcov <path>             Read LCOV instead of Cobertura.
              --coverage-command <cmd>  Custom command to run instead of `dotnet test --collect:"XPlat Code Coverage"`.

          module-filter   optional project/namespace-name fragment(s) to restrict analysis
        """;

    private static readonly Dictionary<string, Action<MutableOptions, ArgCursor>> FlagHandlers = new()
    {
        ["-p"] = (o, c) => o.ProjectPaths.Add(c.TakeNext("-p/--project")),
        ["--project"] = (o, c) => o.ProjectPaths.Add(c.TakeNext("-p/--project")),
        ["-s"] = (o, c) => o.SolutionPath = c.TakeNext("-s/--solution"),
        ["--solution"] = (o, c) => o.SolutionPath = c.TakeNext("-s/--solution"),
        ["--use-existing-coverage"] = (o, _) => o.UseExistingCoverage = true,
        ["--coverage-path"] = (o, c) => o.CoveragePath = c.TakeNext("--coverage-path"),
        ["--lcov"] = (o, c) => o.LcovPath = c.TakeNext("--lcov"),
        ["--coverage-command"] = (o, c) => o.CoverageCommand = c.TakeNext("--coverage-command"),
    };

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

    private static bool BothCoverageSourcesGiven(MutableOptions options) =>
        options.CoveragePath is not null && options.LcovPath is not null;

    private static bool RequiresUseExistingCoverageOrCommand(MutableOptions options) =>
        HasExplicitCoveragePath(options) && !options.UseExistingCoverage && options.CoverageCommand is null;

    private static bool HasExplicitCoveragePath(MutableOptions options) =>
        options.CoveragePath is not null || options.LcovPath is not null;

    private static RunOptions ToRunOptions(MutableOptions options) => new()
    {
        ProjectPaths = options.ProjectPaths,
        SolutionPath = options.SolutionPath,
        ModuleFilters = options.ModuleFilters,
        UseExistingCoverage = options.UseExistingCoverage,
        CoveragePath = options.CoveragePath,
        LcovPath = options.LcovPath,
        CoverageCommand = options.CoverageCommand,
    };

    private sealed class MutableOptions
    {
        public List<string> ProjectPaths { get; } = [];
        public string? SolutionPath { get; set; }
        public string? CoveragePath { get; set; }
        public string? LcovPath { get; set; }
        public string? CoverageCommand { get; set; }
        public bool UseExistingCoverage { get; set; }
        public List<string> ModuleFilters { get; } = [];
    }

    private sealed class ArgCursor(string[] args)
    {
        public int Index { get; set; }

        public string Current => args[Index];

        private bool HasNext => Index + 1 < args.Length;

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
