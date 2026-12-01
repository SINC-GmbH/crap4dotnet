namespace Crap4Dotnet.Core;

/// <summary>
/// The command that produces coverage (ADR-0005).
/// </summary>
/// <remarks>
/// The default command starts <c>dotnet</c> directly with separate arguments, so
/// no shell parses them. A custom <c>--coverage-command</c> is handed to the
/// shell exactly as typed; quoting it for that shell is up to the caller.
/// </remarks>
public sealed class TestCommand
{
    private TestCommand(string? shellCommand, IReadOnlyList<string> dotnetArguments)
    {
        ShellCommand = shellCommand;
        DotnetArguments = dotnetArguments;
    }

    /// <summary>
    /// The command line for the shell, or <see langword="null"/> for a direct
    /// <c>dotnet</c> call.
    /// </summary>
    public string? ShellCommand { get; }

    /// <summary>
    /// The arguments of a direct <c>dotnet</c> call; empty for a shell command.
    /// </summary>
    public IReadOnlyList<string> DotnetArguments { get; }

    /// <summary>
    /// A command line run by <c>cmd.exe</c> on Windows or <c>/bin/sh</c> elsewhere, unchanged.
    /// </summary>
    public static TestCommand Shell(string commandLine) => new(commandLine, []);

    /// <summary>
    /// A direct <c>dotnet</c> call; each argument reaches <c>dotnet</c> as one argument.
    /// </summary>
    public static TestCommand Dotnet(params string[] arguments) => new(null, arguments);

    /// <summary>
    /// The command as text, for messages only. Arguments with spaces are quoted
    /// so that the line reads as one command.
    /// </summary>
    public override string ToString() =>
        ShellCommand ?? "dotnet " + string.Join(' ', DotnetArguments.Select(argument => argument.Contains(' ') ? $"\"{argument}\"" : argument));
}
