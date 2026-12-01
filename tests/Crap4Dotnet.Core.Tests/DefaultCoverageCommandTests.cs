namespace Crap4Dotnet.Core.Tests;

public sealed class DefaultCoverageCommandTests : IDisposable
{
    // A fresh folder, so that no global.json selects a test runner.
    private readonly string _directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"crap4dotnet-command-{Guid.NewGuid():N}")).FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Theory]
    [InlineData("App.slnx")]
    [InlineData("My App & Tools.sln")]
    public void Solution_IsPassedAsOneArgument(string fileName)
    {
        var command = Runner.DefaultCoverageCommand(Path.Combine(Path.GetTempPath(), fileName), _directory, null, TextWriter.Null);

        Assert.Null(command.ShellCommand);
        Assert.Equal(["test", fileName, "--collect:XPlat Code Coverage"], command.DotnetArguments);
    }

    // With only --project there is no solution to name; `dotnet test` then
    // picks what it finds in the working directory.
    [Fact]
    public void NoSolution_RunsDotnetTestWithoutOne()
    {
        Assert.Equal(["test", "--collect:XPlat Code Coverage"], Runner.DefaultCoverageCommand(null, _directory, null, TextWriter.Null).DotnetArguments);
    }

    [Fact]
    public void Display_QuotesArgumentsWithSpaces()
    {
        Assert.Equal("dotnet test \"My App.sln\" \"--collect:XPlat Code Coverage\"", Runner.DefaultCoverageCommand("My App.sln", _directory, null, TextWriter.Null).ToString());
    }

    [Fact]
    public void MicrosoftTestingPlatform_PassesTheSolutionAsOneArgument()
    {
        File.WriteAllText(Path.Combine(_directory, "global.json"), """{ "test": { "runner": "Microsoft.Testing.Platform" } }""");

        var command = Runner.DefaultCoverageCommand(Path.Combine(_directory, "My App.slnx"), _directory, null, TextWriter.Null);

        Assert.Equal(
            ["test", "--solution", "My App.slnx", "--coverage", "--coverage-output-format", "cobertura", "--results-directory", "TestResults/crap4dotnet"],
            command.DotnetArguments);
    }
}
