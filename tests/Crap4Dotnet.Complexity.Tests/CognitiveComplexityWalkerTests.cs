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
        var cancellationToken = TestContext.Current.CancellationToken;
        var method = CSharpSyntaxTree.ParseText("class W { void M(bool a) { if (a) { } } }", cancellationToken: cancellationToken).GetCompilationUnitRoot(cancellationToken)
            .DescendantNodes().OfType<MethodDeclarationSyntax>().Single();

        Assert.Equal(3, CognitiveComplexityWalker.Compute(method, "M", startingNesting: 2));
    }

    [Fact]
    public void ElseIfChain_AtTopLevel_ScoresOneEach()
    {
        const string body = """
            if (a) { }       // +1
            else if (b) { }  // +1
            else { }         // +1
            return 0;
            """;

        Assert.Equal(3, Score(body));
    }

    [Fact]
    public void ElseIfChain_Nested_PaysNestingOnlyOnTheFirstIf()
    {
        const string body = """
            while (c)             // +1
            {
                if (a) { }        // +2
                else if (b) { }   // +1
                else { }          // +1
            }
            return 0;
            """;

        Assert.Equal(5, Score(body));
    }

    [Fact]
    public void ElseIfBody_IsAtTheSameNestingAsTheFirstIfBody()
    {
        const string body = """
            if (a) { }
            else if (b)
            {
                if (c) { }   // +2, same as inside the first if
            }
            return 0;
            """;

        Assert.Equal(1 + 1 + 2, Score(body));
    }

    [Fact]
    public void IfInsideElseBlock_IsScoredAsNested()
    {
        const string body = """
            if (a) { }        // +1
            else              // +1
            {
                if (b) { }    // +2
            }
            return 0;
            """;

        Assert.Equal(4, Score(body));
    }

    [Theory]
    [InlineData("return a ? 1 : 0;", 1)]
    [InlineData("if (a) { return b ? 1 : 0; } return 0;", 1 + 2)]
    [InlineData("return a ? (b ? 1 : 2) : 0;", 1 + 2)]
    public void Ternary_ScoresOnePlusNesting_AndNestsItsOperands(string body, int expected)
    {
        Assert.Equal(expected, Score(body));
    }

    [Theory]
    [InlineData("switch (value) { case 1: return 1; default: return 0; }", 1)]
    [InlineData("switch (value) { case 1: return 1; case 2: return 2; case 3: return 3; case 4: return 4; default: return 0; }", 1)]
    [InlineData("if (a) { switch (value) { case 1: return 1; } } return 0;", 1 + 2)]
    [InlineData("switch (value) { case 1: if (a) { return 1; } break; } return 0;", 1 + 2)]
    [InlineData("switch (o) { case int i when i > 0: return 1; default: return 0; }", 1)]
    public void SwitchStatement_ScoresOncePlusNesting_RegardlessOfCases(string body, int expected)
    {
        Assert.Equal(expected, Score(body));
    }

    [Theory]
    [InlineData("return value switch { 1 => 1, _ => 0 };", 1)]
    [InlineData("return value switch { 1 => 1, 2 => 2, 3 => 3, 4 => 4, _ => 0 };", 1)]
    [InlineData("if (a) { return value switch { 1 => 1, _ => 0 }; } return 0;", 1 + 2)]
    [InlineData("return o switch { int i when i > 0 => 1, _ => 0 };", 1)]
    [InlineData("return value switch { 1 => a ? 1 : 2, _ => 0 };", 1 + 2)]
    public void SwitchExpression_ScoresOncePlusNesting_RegardlessOfArms(string body, int expected)
    {
        Assert.Equal(expected, Score(body));
    }

    [Theory]
    [InlineData("try { return 1; } catch (System.Exception) { return 0; }", 1)]
    [InlineData("try { return 1; } catch (System.ArgumentException) { return 0; } catch (System.Exception) { return 2; }", 2)]
    [InlineData("if (a) { try { } catch (System.Exception) { } } return 0;", 1 + 2)]
    [InlineData("try { return 1; } catch (System.Exception ex) when (ex is System.ArgumentException) { return 0; }", 1)]
    [InlineData("try { return 1; } catch (System.Exception) { if (a) { } return 0; }", 1 + 2)]
    [InlineData("try { if (a) { } } finally { } return 0;", 1)]
    public void Catch_ScoresOnePlusNesting_FilterAddsNothing(string body, int expected)
    {
        Assert.Equal(expected, Score(body));
    }

    [Theory]
    [InlineData("goto end; end: return 0;", 1)]
    [InlineData("if (a) { goto end; } end: return 0;", 1 + 2)]
    [InlineData("if (a) { goto end; if (b) { } } end: return 0;", 1 + 2 + 2)]
    [InlineData("switch (value) { case 1: goto case 2; case 2: goto default; default: return 0; }", 1 + 2 + 2)]
    public void Goto_ScoresOnePlusNesting_WithoutRaisingNesting(string body, int expected)
    {
        Assert.Equal(expected, Score(body));
    }

    [Theory]
    [InlineData("return o is string ? 1 : 0;", 1)]
    [InlineData("return o is not string ? 1 : 0;", 1)]
    [InlineData("return o is string { Length: > 2 } ? 1 : 0;", 1)]
    [InlineData("var s = o as string; return (s ?? \"\").Length;", 0)]
    [InlineData("string? s = null; s ??= \"x\"; return s.Length;", 0)]
    [InlineData("var s = o as string; return s?.Length ?? 0;", 0)]
    [InlineData("var arr = o as int[]; return arr?[0] ?? 0;", 0)]
    [InlineData("while (a) { if (b) break; if (c) continue; if (d) throw new System.Exception(); return 1; } return 0;", 1 + 2 + 2 + 2)]
    public void NullHandling_PatternsAndJumps_AddNothing(string body, int expected)
    {
        Assert.Equal(expected, Score(body));
    }

    [Theory]
    [InlineData("return a && b;", 1)]
    [InlineData("return a || b;", 1)]
    [InlineData("return a && b && c && d && e;", 1)]
    [InlineData("return a || b || c || d || e;", 1)]
    [InlineData("return a && b || c;", 2)]
    [InlineData("return a && (b && c);", 1)]
    [InlineData("return a && !(b && c) && d;", 2)]
    [InlineData("return d || a && (!b || !c);", 3)]
    public void BooleanOperators_ScoreOnePerRunOfTheSameOperator(string body, int expected)
    {
        Assert.Equal(expected, Score(body));
    }

    [Fact]
    public void WhitepaperMixedOperatorExample_ScoresFourIncludingTheIf()
    {
        // SonarSource whitepaper: +1 for the `if`, +1 for each of the three
        // operator runs (`&& &&`, `|| ||`, `&&`).
        Assert.Equal(4, Score("if (a && b && c || d || e && f) { } return 0;"));
    }

    [Theory]
    [InlineData("return o is 1 or 2;", 1)]
    [InlineData("return o is 1 or 2 or 3;", 1)]
    [InlineData("return o is > 1 and < 5 or 9;", 2)]
    [InlineData("return (o is 1 or 2) || (o is 3 or 5);", 3)]
    [InlineData("return o is not string;", 0)]
    [InlineData("return o is not (1 or 2);", 1)]
    public void PatternCombinators_ScoreOnePerRunOfTheSameCombinator(string body, int expected)
    {
        Assert.Equal(expected, Score(body));
    }

    [Theory]
    [InlineData("switch (o) { case int i when i > 0 && i < 9: return 1; default: return 0; }", 1 + 1)]
    [InlineData("return o switch { int i when i > 0 || i < -9 => 1, _ => 0 };", 1 + 1)]
    [InlineData("try { return 1; } catch (System.Exception ex) when (a && ex is System.ArgumentException) { return 0; }", 1 + 1)]
    public void OperatorRunsInsideWhenGuards_AreCounted(string body, int expected)
    {
        Assert.Equal(expected, Score(body));
    }

    [Theory]
    [InlineData("System.Func<int, int> f = x => { if (x > 0) { return 1; } return 0; }; return f(value);", 2)]
    [InlineData("System.Func<int, int> f = (x) => x > 0 ? 1 : 0; return f(value);", 2)]
    [InlineData("System.Func<int, int> f = delegate (int x) { if (x > 0) { return 1; } return 0; }; return f(value);", 2)]
    [InlineData("System.Func<int> f = () => 1; return f();", 0)]
    [InlineData("while (a) { System.Func<int, int> f = x => x > 0 ? 1 : 0; } return 0;", 1 + 3)]
    [InlineData("System.Func<int, System.Func<int, int>> f = x => y => y > x ? 1 : 0; return 0;", 3)]
    public void LambdasAndAnonymousMethods_RaiseNestingWithoutAnIncrement(string body, int expected)
    {
        Assert.Equal(expected, Score(body));
    }

    private static int ScoreFact(string body)
    {
        var source = $$"""
            public class Widget
            {
                private Widget _other;

                public int Fact(int n)
                {
                    {{body}}
                }

                public int Fact(int n, int acc) => acc;

                public int Other(int n) => Fact(n - 1);   // indirect recursion via Other is not detected
            }
            """;

        var method = CSharpSyntaxTree.ParseText(source).GetCompilationUnitRoot()
            .DescendantNodes().OfType<MethodDeclarationSyntax>().First();

        return CognitiveComplexityWalker.Compute(method, "Fact", startingNesting: 0);
    }

    [Theory]
    [InlineData("return Fact(n - 1);", 1)]
    [InlineData("return Fact(n - 1) + Fact(n - 2) + Fact(n - 3);", 1)]
    [InlineData("return this.Fact(n - 1);", 1)]
    [InlineData("return Fact(n - 1, n);", 0)]
    [InlineData("return _other.Fact(n - 1);", 0)]
    [InlineData("System.Func<int> f = () => Fact(n - 1); return f();", 1)]
    [InlineData("return Other(n);", 0)]
    public void Recursion_AddsOnceForADirectSelfCallWithTheSameArgumentCount(string body, int expected)
    {
        Assert.Equal(expected, ScoreFact(body));
    }

    [Theory]
    [InlineData("if (a) { } else while (b) { } return 0;", 1 + 1 + 2)]
    [InlineData("if (a) { } else for (;;) { } return 0;", 1 + 1 + 2)]
    [InlineData("if (a) { } else switch (value) { case 1: break; } return 0;", 1 + 1 + 2)]
    [InlineData("if (a) { } else try { } catch (System.Exception) { } return 0;", 1 + 1 + 2)]
    public void StructureOtherThanIfDirectlyAfterElse_IsScoredAsNested(string body, int expected)
    {
        Assert.Equal(expected, Score(body));
    }
}
