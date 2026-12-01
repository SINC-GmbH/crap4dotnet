namespace Crap4Dotnet.Core;

public interface ITestCommandRunner
{
    int Run(TestCommand command, string workingDirectory);
}
