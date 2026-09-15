using Crap4Dotnet.Cli;
using Crap4Dotnet.Core;

try
{
    var result = ArgumentParser.Parse(args);

    if (result.ShowHelp)
    {
        Console.Out.WriteLine(ArgumentParser.HelpText);
        return 0;
    }

    if (result.ErrorMessage is not null)
    {
        Console.Error.WriteLine($"error: {result.ErrorMessage}");
        Console.Error.WriteLine();
        Console.Error.WriteLine(ArgumentParser.HelpText);
        return 1;
    }

    return Runner.Run(result.Options!, Console.Out, Console.Error);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 1;
}
