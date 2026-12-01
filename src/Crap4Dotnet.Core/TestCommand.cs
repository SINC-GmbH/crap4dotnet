namespace Crap4Dotnet.Core;

// The command that produces coverage. The default command starts `dotnet`
// directly with separate arguments, so no shell parses them. A custom
// `--coverage-command` is handed to the shell exactly as typed; quoting it
// for that shell is up to the caller (ADR-0005).
public sealed class TestCommand
{
    private TestCommand(string? shellCommand, IReadOnlyList<string> dotnetArguments)
    {
        ShellCommand = shellCommand;
        DotnetArguments = dotnetArguments;
    }

    // Null for a direct `dotnet` call.
    public string? ShellCommand { get; }

    public IReadOnlyList<string> DotnetArguments { get; }

    public static TestCommand Shell(string commandLine) => new(commandLine, []);

    public static TestCommand Dotnet(params string[] arguments) => new(null, arguments);

    // For messages only; quotes arguments with spaces so the line reads as
    // one command.
    public override string ToString() =>
        ShellCommand ?? "dotnet " + string.Join(' ', DotnetArguments.Select(argument => argument.Contains(' ') ? $"\"{argument}\"" : argument));
}
