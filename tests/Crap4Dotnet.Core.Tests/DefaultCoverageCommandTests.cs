namespace Crap4Dotnet.Core.Tests;

public class DefaultCoverageCommandTests
{
    [Theory]
    [InlineData("App.slnx")]
    [InlineData("My App & Tools.sln")]
    public void Solution_IsPassedAsOneArgument(string fileName)
    {
        var command = Runner.DefaultCoverageCommand(Path.Combine(Path.GetTempPath(), fileName));

        Assert.Null(command.ShellCommand);
        Assert.Equal(["test", fileName, "--collect:XPlat Code Coverage"], command.DotnetArguments);
    }

    // With only --project there is no solution to name; `dotnet test` then
    // picks what it finds in the working directory.
    [Fact]
    public void NoSolution_RunsDotnetTestWithoutOne()
    {
        Assert.Equal(["test", "--collect:XPlat Code Coverage"], Runner.DefaultCoverageCommand(null).DotnetArguments);
    }

    [Fact]
    public void Display_QuotesArgumentsWithSpaces()
    {
        Assert.Equal("dotnet test \"My App.sln\" \"--collect:XPlat Code Coverage\"", Runner.DefaultCoverageCommand("My App.sln").ToString());
    }
}
