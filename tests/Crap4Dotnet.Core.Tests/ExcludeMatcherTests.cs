namespace Crap4Dotnet.Core.Tests;

public class ExcludeMatcherTests
{
    [Theory]
    [InlineData("**/Migrations/**", "src/MyApp.Infrastructure/Persistence/Migrations/20261023_Init.cs", true)]
    [InlineData("**/Migrations/**", "Migrations/Init.cs", true)]
    [InlineData("**/Migrations/**", "src/MigrationsHelper.cs", false)]
    [InlineData("tests/**", "tests/MyApp.Testing/MyApp.Testing.csproj", true)]
    [InlineData("tests/**", "src/tests.cs", false)]
    [InlineData("src/*.cs", "src/Widget.cs", true)]
    [InlineData("src/*.cs", "src/Sub/Widget.cs", false)]
    [InlineData("src/Widget?.cs", "src/Widget1.cs", true)]
    [InlineData("**/*.Designer.cs", "src/Form1.designer.cs", true)]
    [InlineData("SRC/**", "src/Widget.cs", true)]
    public void IsExcluded_MatchesGlobAgainstRelativePath(string glob, string path, bool expected)
    {
        Assert.Equal(expected, new ExcludeMatcher([glob]).IsExcluded(path));
    }

    [Fact]
    public void IsExcluded_AcceptsBackslashesInPathAndGlob()
    {
        var matcher = new ExcludeMatcher([@"src\Generated\**"]);

        Assert.True(matcher.IsExcluded(@"src\Generated\Api.cs"));
    }

    [Fact]
    public void IsExcluded_WithoutGlobs_ExcludesNothing()
    {
        Assert.False(new ExcludeMatcher([]).IsExcluded("src/Widget.cs"));
    }
}
