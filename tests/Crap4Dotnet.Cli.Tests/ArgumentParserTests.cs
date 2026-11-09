using Crap4Dotnet.Cli;

namespace Crap4Dotnet.Cli.Tests;

public class ArgumentParserTests
{
    [Fact]
    public void Help_ShortFlag_ReturnsShowHelp()
    {
        var result = ArgumentParser.Parse(["-h"]);

        Assert.True(result.ShowHelp);
    }

    [Fact]
    public void Help_LongFlag_ReturnsShowHelp()
    {
        var result = ArgumentParser.Parse(["--help"]);

        Assert.True(result.ShowHelp);
    }

    [Fact]
    public void Project_ShortAndLongFlag_AreRepeatable()
    {
        var result = ArgumentParser.Parse(["-p", "a.csproj", "--project", "b.csproj"]);

        Assert.Equal(["a.csproj", "b.csproj"], result.Options!.ProjectPaths);
    }

    [Fact]
    public void Solution_ShortFlag_IsParsed()
    {
        var result = ArgumentParser.Parse(["-s", "My.sln"]);

        Assert.Equal("My.sln", result.Options!.SolutionPath);
    }

    [Fact]
    public void UseExistingCoverage_WithCoveragePath_IsParsed()
    {
        var result = ArgumentParser.Parse(["--use-existing-coverage", "--coverage-path", "a.xml"]);

        Assert.True(result.Options!.UseExistingCoverage);
        Assert.Equal("a.xml", result.Options.CoveragePath);
    }

    [Fact]
    public void Lcov_WithUseExistingCoverage_IsParsed()
    {
        var result = ArgumentParser.Parse(["--use-existing-coverage", "--lcov", "a.lcov"]);

        Assert.Equal("a.lcov", result.Options!.LcovPath);
    }

    [Fact]
    public void CoverageCommand_IsParsed()
    {
        var result = ArgumentParser.Parse(["--coverage-command", "echo hi"]);

        Assert.Equal("echo hi", result.Options!.CoverageCommand);
    }

    [Fact]
    public void PositionalArguments_BecomeModuleFilters()
    {
        var result = ArgumentParser.Parse(["Billing", "Orders"]);

        Assert.Equal(["Billing", "Orders"], result.Options!.ModuleFilters);
    }

    [Fact]
    public void UnknownOption_ReturnsError()
    {
        var result = ArgumentParser.Parse(["--bogus"]);

        Assert.Contains("unknown option", result.ErrorMessage);
    }

    [Theory]
    [InlineData("-p")]
    [InlineData("--project")]
    [InlineData("-s")]
    [InlineData("--solution")]
    [InlineData("--coverage-path")]
    [InlineData("--lcov")]
    [InlineData("--coverage-command")]
    public void MissingOptionValue_ReturnsError(string flag)
    {
        var result = ArgumentParser.Parse([flag]);

        Assert.Contains("missing value", result.ErrorMessage);
    }

    [Fact]
    public void CoveragePathAndLcov_AreMutuallyExclusive()
    {
        var result = ArgumentParser.Parse(["--use-existing-coverage", "--coverage-path", "a.xml", "--lcov", "b.lcov"]);

        Assert.Contains("mutually exclusive", result.ErrorMessage);
    }

    [Fact]
    public void CoveragePath_WithoutUseExistingCoverageOrCommand_ReturnsError()
    {
        var result = ArgumentParser.Parse(["--coverage-path", "a.xml"]);

        Assert.Contains("require --use-existing-coverage or --coverage-command", result.ErrorMessage);
    }

    [Fact]
    public void CoveragePath_WithCoverageCommand_IsAllowedWithoutUseExistingCoverage()
    {
        var result = ArgumentParser.Parse(["--coverage-path", "a.xml", "--coverage-command", "echo hi"]);

        Assert.Null(result.ErrorMessage);
        Assert.Equal("a.xml", result.Options!.CoveragePath);
    }

    [Fact]
    public void NoOptions_ReturnsEmptyRunOptions()
    {
        var result = ArgumentParser.Parse([]);

        Assert.NotNull(result.Options);
        Assert.False(result.ShowHelp);
        Assert.Null(result.ErrorMessage);
        Assert.Empty(result.Options.ProjectPaths);
        Assert.Empty(result.Options.ModuleFilters);
        Assert.False(result.Options.UseExistingCoverage);
    }

    [Fact]
    public void CognitiveThreshold_NotGiven_IsNull()
    {
        var result = ArgumentParser.Parse([]);

        Assert.Null(result.Options!.CognitiveThreshold);
    }

    [Fact]
    public void CognitiveThreshold_BareAtEnd_Defaults15()
    {
        var result = ArgumentParser.Parse(["--cognitive-threshold"]);

        Assert.Equal(15, result.Options!.CognitiveThreshold);
    }

    [Fact]
    public void CognitiveThreshold_BareBeforeAnotherOption_Defaults15()
    {
        var result = ArgumentParser.Parse(["--cognitive-threshold", "--use-existing-coverage"]);

        Assert.Equal(15, result.Options!.CognitiveThreshold);
        Assert.True(result.Options.UseExistingCoverage);
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("25", 25)]
    public void CognitiveThreshold_WithInteger_IsParsed(string value, int expected)
    {
        var result = ArgumentParser.Parse(["--cognitive-threshold", value]);

        Assert.Equal(expected, result.Options!.CognitiveThreshold);
    }

    [Fact]
    public void CognitiveThreshold_WithNonInteger_ReturnsError_NotAModuleFilter()
    {
        var result = ArgumentParser.Parse(["--cognitive-threshold", "Billing"]);

        Assert.Equal("--cognitive-threshold expects an integer", result.ErrorMessage);
    }

    [Fact]
    public void CognitiveThreshold_WithPlusSign_ReturnsError()
    {
        var result = ArgumentParser.Parse(["--cognitive-threshold", "+5"]);

        Assert.Equal("--cognitive-threshold expects an integer", result.ErrorMessage);
    }

    [Fact]
    public void CognitiveThreshold_Negative_ReturnsError()
    {
        var result = ArgumentParser.Parse(["--cognitive-threshold", "-3"]);

        Assert.Contains("--cognitive-threshold", result.ErrorMessage);
        Assert.Contains("non-negative", result.ErrorMessage);
    }

    [Fact]
    public void CognitiveThreshold_AfterModuleFilters_KeepsTheFilters()
    {
        var result = ArgumentParser.Parse(["Billing", "Orders", "--cognitive-threshold", "10"]);

        Assert.Equal(["Billing", "Orders"], result.Options!.ModuleFilters);
        Assert.Equal(10, result.Options.CognitiveThreshold);
    }

    [Fact]
    public void CrapThreshold_NotGiven_IsNull()
    {
        Assert.Null(ArgumentParser.Parse([]).Options!.CrapThreshold);
    }

    [Fact]
    public void CrapThreshold_BareAtEnd_Defaults30()
    {
        Assert.Equal(30, ArgumentParser.Parse(["--crap-threshold"]).Options!.CrapThreshold);
    }

    [Fact]
    public void CrapThreshold_BareBeforeAnotherOption_Defaults30()
    {
        var result = ArgumentParser.Parse(["--crap-threshold", "--use-existing-coverage"]);

        Assert.Equal(30, result.Options!.CrapThreshold);
        Assert.True(result.Options.UseExistingCoverage);
    }

    [Fact]
    public void CrapThreshold_WithInteger_IsParsed()
    {
        Assert.Equal(12, ArgumentParser.Parse(["--crap-threshold", "12"]).Options!.CrapThreshold);
    }

    [Fact]
    public void CrapThreshold_WithNonInteger_ReturnsError_NotAModuleFilter()
    {
        var result = ArgumentParser.Parse(["--crap-threshold", "Billing"]);

        Assert.Equal("--crap-threshold expects an integer", result.ErrorMessage);
    }

    [Fact]
    public void CrapThreshold_Negative_ReturnsError()
    {
        var result = ArgumentParser.Parse(["--crap-threshold", "-3"]);

        Assert.Equal("--crap-threshold must be a non-negative integer", result.ErrorMessage);
    }
}
