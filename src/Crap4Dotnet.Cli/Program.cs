using Crap4Dotnet.Core;

string? projectPath = null;
string? coveragePath = null;
string? lcovPath = null;
var useExistingCoverage = false;

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "-p" or "--project":
            projectPath = args[++i];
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
    }
}

if (projectPath is null)
{
    Console.Error.WriteLine("error: --project <path> is required");
    return 1;
}

var options = new RunOptions
{
    ProjectPath = projectPath,
    UseExistingCoverage = useExistingCoverage,
    CoveragePath = coveragePath,
    LcovPath = lcovPath,
};

return Runner.Run(options, Console.Out, Console.Error);
