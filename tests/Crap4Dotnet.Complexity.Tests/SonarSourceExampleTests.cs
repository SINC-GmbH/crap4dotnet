using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Crap4Dotnet.Complexity.Tests;

// Examples from the SonarSource Cognitive Complexity whitepaper (v1.7),
// ported to C#.
public class SonarSourceExampleTests
{
    private static int Score(string source, string methodName)
    {
        var method = CSharpSyntaxTree.ParseText(source).GetCompilationUnitRoot()
            .DescendantNodes().OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.Text == methodName);

        return CognitiveComplexityWalker.Compute(method, methodName, startingNesting: 0);
    }

    [Fact]
    public void GetWords_SwitchWithFourCases_ScoresOne()
    {
        const string source = """
            public class Words
            {
                public string GetWords(int number)
                {
                    switch (number)             // +1
                    {
                        case 1:
                            return "one";
                        case 2:
                            return "a couple";
                        case 3:
                            return "a few";
                        default:
                            return "lots";
                    }
                }
            }
            """;

        Assert.Equal(1, Score(source, "GetWords"));
    }

    [Fact]
    public void SumOfPrimes_PortedWithGoto_ScoresTen()
    {
        // The whitepaper scores the Java original 7, with a flat +1 for
        // `continue OUT`. C# has no labelled `continue`, so the port uses
        // `goto`. sonar-dotnet adds the nesting level to `goto`, and here it
        // sits at nesting 3, so it adds 4 instead of 1: 1 + 2 + 3 + 4 = 10.
        const string source = """
            public class Primes
            {
                public int SumOfPrimes(int max)
                {
                    var total = 0;
                    for (var i = 1; i <= max; ++i)      // +1
                    {
                        for (var j = 2; j < i; ++j)     // +2
                        {
                            if (i % j == 0)             // +3
                            {
                                goto nextI;             // +4
                            }
                        }

                        total += i;
                    nextI:;
                    }

                    return total;
                }
            }
            """;

        Assert.Equal(10, Score(source, "SumOfPrimes"));
    }
}
