using Crap4Dotnet.Core;

const string HelpText = """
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

var projectPaths = new List<string>();
string? solutionPath = null;
string? coveragePath = null;
string? lcovPath = null;
string? coverageCommand = null;
var useExistingCoverage = false;
var moduleFilters = new List<string>();

try
{
    for (var i = 0; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "-h" or "--help":
                Console.Out.WriteLine(HelpText);
                return 0;
            case "-p" or "--project":
                projectPaths.Add(RequireValue(args, ref i, "-p/--project"));
                break;
            case "-s" or "--solution":
                solutionPath = RequireValue(args, ref i, "-s/--solution");
                break;
            case "--use-existing-coverage":
                useExistingCoverage = true;
                break;
            case "--coverage-path":
                coveragePath = RequireValue(args, ref i, "--coverage-path");
                break;
            case "--lcov":
                lcovPath = RequireValue(args, ref i, "--lcov");
                break;
            case "--coverage-command":
                coverageCommand = RequireValue(args, ref i, "--coverage-command");
                break;
            default:
                if (args[i].StartsWith('-'))
                {
                    throw new CliUsageException($"unknown option '{args[i]}'");
                }

                moduleFilters.Add(args[i]);
                break;
        }
    }

    if (coveragePath is not null && lcovPath is not null)
    {
        throw new CliUsageException("--coverage-path and --lcov are mutually exclusive");
    }

    if ((coveragePath is not null || lcovPath is not null) && !useExistingCoverage && coverageCommand is null)
    {
        throw new CliUsageException("--coverage-path and --lcov require --use-existing-coverage or --coverage-command (otherwise the default `dotnet test` run would overwrite the path you gave)");
    }

    var options = new RunOptions
    {
        ProjectPaths = projectPaths,
        SolutionPath = solutionPath,
        ModuleFilters = moduleFilters,
        UseExistingCoverage = useExistingCoverage,
        CoveragePath = coveragePath,
        LcovPath = lcovPath,
        CoverageCommand = coverageCommand,
    };

    return Runner.Run(options, Console.Out, Console.Error);
}
catch (CliUsageException ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    Console.Error.WriteLine();
    Console.Error.WriteLine(HelpText);
    return 1;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 1;
}

static string RequireValue(string[] args, ref int index, string optionName)
{
    if (index + 1 >= args.Length)
    {
        throw new CliUsageException($"missing value for option '{optionName}'");
    }

    return args[++index];
}

internal sealed class CliUsageException(string message) : Exception(message);
