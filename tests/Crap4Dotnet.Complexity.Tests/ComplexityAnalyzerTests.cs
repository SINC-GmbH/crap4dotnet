using Crap4Dotnet.Complexity;

namespace Crap4Dotnet.Complexity.Tests;

public class ComplexityAnalyzerTests
{
    [Fact]
    public void TrivialMethod_HasComplexityOne()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public int Trivial()
                {
                    return 1;
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        var member = Assert.Single(members);
        Assert.Equal("Trivial", member.Name);
        Assert.Equal("Sample", member.Namespace);
        Assert.Equal("Widget", member.TypeName);
        Assert.Equal(1, member.ComplexityScore);
    }

    [Fact]
    public void MethodWithSingleIf_HasComplexityTwo()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public int WithIf(int value)
                {
                    if (value > 0)
                    {
                        return value;
                    }

                    return -value;
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        var member = Assert.Single(members);
        Assert.Equal(2, member.ComplexityScore);
    }
}
