using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Crap4Dotnet.Complexity.Tests;

public class CognitiveComplexityWalkerTests
{
    private static int Score(string body)
    {
        var source = $$"""
            public class Widget
            {
                public int Method(int value, bool a, bool b, bool c, bool d, bool e, bool f, object o)
                {
                    {{body}}
                }
            }
            """;

        var method = CSharpSyntaxTree.ParseText(source).GetCompilationUnitRoot()
            .DescendantNodes().OfType<MethodDeclarationSyntax>().Single();

        return CognitiveComplexityWalker.Compute(method, "Method", startingNesting: 0);
    }

    [Fact]
    public void TrivialMember_ScoresZero()
    {
        Assert.Equal(0, Score("return 1;"));
    }

    [Theory]
    [InlineData("if (a) { }")]
    [InlineData("for (var i = 0; i < value; i++) { }")]
    [InlineData("foreach (var x in new[] { value }) { }")]
    [InlineData("while (a) { }")]
    [InlineData("do { } while (a);")]
    public void StructuralStatement_AtTopLevel_ScoresOne(string statement)
    {
        Assert.Equal(1, Score(statement + " return 0;"));
    }

    [Fact]
    public void NestedLoops_ScoreHigherThanTheSameLoopsInSequence()
    {
        const string flat = """
            for (var i = 0; i < value; i++) { }
            while (a) { }
            if (b) { }
            return 0;
            """;
        const string nested = """
            for (var i = 0; i < value; i++)
            {
                while (a)
                {
                    if (b) { }
                }
            }
            return 0;
            """;

        Assert.Equal(3, Score(flat));
        Assert.Equal(1 + 2 + 3, Score(nested));
    }

    [Fact]
    public void StartingNesting_IsAddedToEachStructuralIncrement()
    {
        var method = CSharpSyntaxTree.ParseText("class W { void M(bool a) { if (a) { } } }").GetCompilationUnitRoot()
            .DescendantNodes().OfType<MethodDeclarationSyntax>().Single();

        Assert.Equal(3, CognitiveComplexityWalker.Compute(method, "M", startingNesting: 2));
    }
}
