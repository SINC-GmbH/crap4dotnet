namespace Crap4Dotnet.Core;

/// <summary>
/// Runs the coverage command.
/// </summary>
public interface ITestCommandRunner
{
    /// <summary>
    /// Runs <paramref name="command"/> in <paramref name="workingDirectory"/> and
    /// returns its exit code.
    /// </summary>
    int Run(TestCommand command, string workingDirectory);
}
