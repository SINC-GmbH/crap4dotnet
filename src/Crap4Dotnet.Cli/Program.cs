using Crap4Dotnet.Core;

var projectPaths = new List<string>();
string? solutionPath = null;
string? coveragePath = null;
string? lcovPath = null;
string? coverageCommand = null;
var useExistingCoverage = false;
var moduleFilters = new List<string>();

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "-p" or "--project":
            projectPaths.Add(args[++i]);
            break;
        case "-s" or "--solution":
            solutionPath = args[++i];
            break;
        case "--use-existing-coverage":
            useExistingCoverage = true;
            break;
        case "--coverage-path":
            coveragePath = args[++i];
            break;
        case "--lcov":
            lcovPath = args[++i];
            break;
        case "--coverage-command":
            coverageCommand = args[++i];
            break;
        default:
            moduleFilters.Add(args[i]);
            break;
    }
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
