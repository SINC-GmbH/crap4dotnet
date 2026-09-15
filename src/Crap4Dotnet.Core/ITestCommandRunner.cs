namespace Crap4Dotnet.Core;

public interface ITestCommandRunner
{
    int Run(string command, string workingDirectory);
}
