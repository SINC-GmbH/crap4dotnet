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

    [Theory]
    [InlineData("if (value > 0) { return value; } return -value;", 2)]
    [InlineData("while (value > 0) { value--; } return value;", 2)]
    [InlineData("do { value--; } while (value > 0); return value;", 2)]
    [InlineData("for (var i = 0; i < value; i++) { } return value;", 2)]
    [InlineData("foreach (var x in new[] { value }) { } return value;", 2)]
    [InlineData("var result = value > 0 && value < 10; return result ? 1 : 0;", 3)]
    [InlineData("var result = value > 0 || value < 10; return result ? 1 : 0;", 3)]
    [InlineData("try { return value; } catch (System.Exception) { return -1; }", 2)]
    public void DecisionPointCategories_EachAddsOneToComplexity(string body, int expectedComplexity)
    {
        var source = $$"""
            namespace Sample;

            public class Widget
            {
                public int Method(int value)
                {
                    {{body}}
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        var member = Assert.Single(members);
        Assert.Equal(expectedComplexity, member.ComplexityScore);
    }

    [Fact]
    public void SwitchStatement_CountsEachCaseLabel()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public int Method(int value)
                {
                    switch (value)
                    {
                        case 1:
                            return 1;
                        case 2:
                            return 2;
                        default:
                            return 0;
                    }
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        var member = Assert.Single(members);
        Assert.Equal(3, member.ComplexityScore);
    }

    [Fact]
    public void SwitchExpression_CountsOnePointPerArm_RegardlessOfWhenGuardOrPatternCombinators()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public int Method(int value)
                {
                    return value switch
                    {
                        1 or 2 => 1,
                        > 2 and < 10 => 2,
                        int v when v > 100 => 3,
                        _ => 0,
                    };
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        var member = Assert.Single(members);
        // base 1 + 4 arms; an arm's own when-guard or or/and pattern does not
        // add extra points on top of the arm (matches crap4clj's cond/case/
        // condp clauses, which count one point per clause, never per
        // sub-condition inside it).
        Assert.Equal(5, member.ComplexityScore);
    }

    [Fact]
    public void CatchFilter_DoesNotAddExtraPointBeyondTheCatchClauseItself()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public int Method(int value)
                {
                    try
                    {
                        return value;
                    }
                    catch (System.Exception ex) when (value > 0)
                    {
                        return -1;
                    }
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        var member = Assert.Single(members);
        Assert.Equal(2, member.ComplexityScore);
    }

    [Fact]
    public void NullCoalescing_IsExcludedFromComplexity()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public string Method(string? value)
                {
                    return value ?? "default";
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        var member = Assert.Single(members);
        Assert.Equal(1, member.ComplexityScore);
    }

    [Fact]
    public void Constructor_IsScoredAsItsOwnEntry()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public Widget(int value)
                {
                    if (value < 0)
                    {
                        throw new System.ArgumentException();
                    }
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        var member = Assert.Single(members);
        Assert.Equal("Widget", member.Name);
        Assert.Equal(2, member.ComplexityScore);
    }

    [Fact]
    public void LocalFunction_GetsOwnEntry_SeparateFromEnclosingMethod()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public int Method(int value)
                {
                    int LocalHelper(int x)
                    {
                        if (x > 0)
                        {
                            return x;
                        }

                        return -x;
                    }

                    return LocalHelper(value);
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        Assert.Equal(2, members.Count);
        var method = Assert.Single(members, m => m.Name == "Method");
        var localFunction = Assert.Single(members, m => m.Name == "LocalHelper");
        Assert.Equal(1, method.ComplexityScore);
        Assert.Equal(2, localFunction.ComplexityScore);
    }

    [Fact]
    public void LambdaBranches_CountTowardEnclosingMember_NotOwnEntry()
    {
        const string source = """
            using System.Linq;

            namespace Sample;

            public class Widget
            {
                public int Method(int[] values)
                {
                    return values.Count(x => x > 0 ? 1 : 0);
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        var member = Assert.Single(members);
        Assert.Equal("Method", member.Name);
        Assert.Equal(2, member.ComplexityScore);
    }

    [Fact]
    public void AutoProperty_IsSkipped()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public int Value { get; set; }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        Assert.Empty(members);
    }

    [Fact]
    public void BranchingPropertyAccessor_IsScored()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                private int _value;

                public int Value
                {
                    get
                    {
                        if (_value > 0)
                        {
                            return _value;
                        }

                        return 0;
                    }
                    set { _value = value; }
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        var member = Assert.Single(members);
        Assert.Equal("Value", member.Name);
        Assert.Equal(2, member.ComplexityScore);
    }

    [Fact]
    public void BranchingExpressionBodiedProperty_IsScored()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                private int _value;

                public int Value => _value > 0 ? _value : 0;
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        var member = Assert.Single(members);
        Assert.Equal("Value", member.Name);
        Assert.Equal(2, member.ComplexityScore);
    }

    [Fact]
    public void TrivialExpressionBodiedProperty_IsSkipped()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                private int _value;

                public int Value => _value;
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        Assert.Empty(members);
    }

    [Fact]
    public void Overloads_EachProduceIndependentEntry_SharingSameName()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public int Overload(int value)
                {
                    return value * 2;
                }

                public int Overload(int value, int multiplier)
                {
                    if (multiplier > 1)
                    {
                        return value * multiplier;
                    }

                    return value;
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        Assert.Equal(2, members.Count);
        Assert.All(members, m => Assert.Equal("Overload", m.Name));
        Assert.Contains(members, m => m.ComplexityScore == 1);
        Assert.Contains(members, m => m.ComplexityScore == 2);
    }

    [Fact]
    public void EveryMemberKind_CarriesACognitiveScore()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                private int _field;

                public Widget(int value)
                {
                    if (value > 0) { _field = value; }
                }

                public int Method(int value)
                {
                    for (var i = 0; i < value; i++)
                    {
                        if (i > 2) { }
                    }

                    return Local();

                    int Local()
                    {
                        while (value > 0) { value--; }
                        return value;
                    }
                }

                public int Accessor
                {
                    get
                    {
                        if (_field > 0) { return _field; }
                        return 0;
                    }
                }

                public int Arrow => _field > 0 && _field < 10 ? 1 : 0;
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        Assert.Equal(1, members.Single(m => m.Name == "Widget").CognitiveComplexityScore);
        Assert.Equal(3, members.Single(m => m.Name == "Method").CognitiveComplexityScore);
        Assert.Equal(1, members.Single(m => m.Name == "Accessor").CognitiveComplexityScore);
        Assert.Contains(members, m => m.Name == "Local");
        Assert.Contains(members, m => m.Name == "Arrow");
        Assert.Equal(5, members.Count);
    }

    [Fact]
    public void LocalFunction_CognitiveRowStartsAtDeclaredDepthPlusOne_AndIsExcludedFromEnclosingMember()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public int Method(int value)
                {
                    if (value > 0)                         // +1
                    {
                        System.Func<int, int> f = x =>
                        {
                            int Local(int y)               // declared at depth 2
                            {
                                if (y > 0) { return 1; }   // +1 + 3
                                return 0;
                            }

                            return Local(x);
                        };

                        return f(value);
                    }

                    return 0;
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        Assert.Equal(1, members.Single(m => m.Name == "Method").CognitiveComplexityScore);
        Assert.Equal(4, members.Single(m => m.Name == "Local").CognitiveComplexityScore);
    }

    [Theory]
    [InlineData("")]
    [InlineData("static ")]
    public void LocalFunctionAtTopLevel_StartsAtNestingOne_StaticOrNot(string modifier)
    {
        var source = $$"""
            namespace Sample;

            public class Widget
            {
                public int Method(int value)
                {
                    return Local(value);

                    {{modifier}}int Local(int y)
                    {
                        if (y > 0) { return 1; }   // +1 + 1
                        return 0;
                    }
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        Assert.Equal(0, members.Single(m => m.Name == "Method").CognitiveComplexityScore);
        Assert.Equal(2, members.Single(m => m.Name == "Local").CognitiveComplexityScore);
    }

    [Fact]
    public void LocalFunctionInsideLocalFunction_AccumulatesDepth()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public int Method(int value)
                {
                    return Outer(value);

                    int Outer(int x)                       // starts at 1
                    {
                        for (var i = 0; i < x; i++)        // +1 + 1
                        {
                            int Inner(int y)               // declared at depth 2, starts at 3
                            {
                                while (y > 0) { y--; }     // +1 + 3
                                return y;
                            }

                            x = Inner(x);
                        }

                        return x;
                    }
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        Assert.Equal(0, members.Single(m => m.Name == "Method").CognitiveComplexityScore);
        Assert.Equal(2, members.Single(m => m.Name == "Outer").CognitiveComplexityScore);
        Assert.Equal(4, members.Single(m => m.Name == "Inner").CognitiveComplexityScore);
    }

    [Fact]
    public void LocalFunctionCallingItself_GetsRecursionIncrementInItsOwnRow()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                public int Method(int value)
                {
                    return Countdown(value);

                    int Countdown(int n) => n == 0 ? 0 : Countdown(n - 1);   // ternary +2, recursion +1
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        Assert.Equal(0, members.Single(m => m.Name == "Method").CognitiveComplexityScore);
        Assert.Equal(3, members.Single(m => m.Name == "Countdown").CognitiveComplexityScore);
    }

    [Fact]
    public void ConstructorThisInitializer_IsNotRecursion()
    {
        const string source = """
            namespace Sample;

            public class Widget
            {
                private readonly int _value;

                public Widget(int value)
                {
                    _value = value;
                }

                public Widget() : this(0)
                {
                }
            }
            """;

        var members = ComplexityAnalyzer.Analyze(source);

        Assert.All(members, m => Assert.Equal(0, m.CognitiveComplexityScore));
    }
}
