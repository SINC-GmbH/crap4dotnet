namespace Crap4Dotnet.Core.Tests;

internal sealed class FakeTestCommandRunner : ITestCommandRunner
{
    private readonly int _exitCode;
    private readonly Action<string>? _onRun;

    // The command as text, for custom commands and messages.
    public string? LastCommand => LastTestCommand?.ToString();

    public TestCommand? LastTestCommand { get; private set; }

    public string? LastWorkingDirectory { get; private set; }

    public FakeTestCommandRunner(int exitCode = 0, Action<string>? onRun = null)
    {
        _exitCode = exitCode;
        _onRun = onRun;
    }

    public int Run(TestCommand command, string workingDirectory)
    {
        LastTestCommand = command;
        LastWorkingDirectory = workingDirectory;
        _onRun?.Invoke(workingDirectory);
        return _exitCode;
    }
}
