namespace Crap4Dotnet.Core;

/// <summary>A direct <c>dotnet</c> call, or a shell command line run as typed (ADR-0005).</summary>
public sealed class TestCommand
{
    private TestCommand(string? shellCommand, IReadOnlyList<string> dotnetArguments)
    {
        ShellCommand = shellCommand;
        DotnetArguments = dotnetArguments;
    }

    /// <summary>Null for a direct <c>dotnet</c> call.</summary>
    public string? ShellCommand { get; }

    public IReadOnlyList<string> DotnetArguments { get; }

    public static TestCommand Shell(string commandLine) => new(commandLine, []);

    public static TestCommand Dotnet(params string[] arguments) => new(null, arguments);

    /// <summary>For messages only.</summary>
    public override string ToString() =>
        ShellCommand ?? "dotnet " + string.Join(' ', DotnetArguments.Select(argument => argument.Contains(' ') ? $"\"{argument}\"" : argument));
}
