using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Crap4Dotnet.Complexity;

// Cognitive complexity (SonarSource S3776, following sonar-dotnet's C#
// implementation). Kept separate from the cyclomatic scoring in
// ComplexityAnalyzer because the rules differ.
internal sealed class CognitiveComplexityWalker : CSharpSyntaxWalker
{
    private readonly HashSet<SyntaxNode> _continuedOperatorRuns = [];
    private readonly string _name;
    private readonly int? _parameterCount;
    private int _nesting;
    private int _score;
    private bool _isRecursive;

    private CognitiveComplexityWalker(string name, int? parameterCount, int startingNesting)
    {
        _name = name;
        _parameterCount = parameterCount;
        _nesting = startingNesting;
    }

    public static int Compute(SyntaxNode member, string name, int startingNesting)
    {
        var parameterCount = member.ChildNodes().OfType<ParameterListSyntax>().FirstOrDefault()?.Parameters.Count;
        var walker = new CognitiveComplexityWalker(name, parameterCount, startingNesting);

        // Visit the children, not the member itself, so a local function
        // being scored as its own row is not skipped by the scope boundary.
        foreach (var child in member.ChildNodes())
        {
            walker.Visit(child);
        }

        // Recursion adds 1 once per member, no matter how many self-calls.
        return walker._score + (walker._isRecursive ? 1 : 0);
    }

    // A local function's own row starts at the nesting level where it is
    // declared, plus 1, so moving nested code into a local function does not
    // hide its nesting. Enclosing structures, lambdas and outer local
    // functions all count. Every other member starts at 0.
    public static int StartingNestingFor(SyntaxNode member) =>
        member is LocalFunctionStatementSyntax
            ? 1 + member.Ancestors().Count(a => RaisesNesting(a) || a is LocalFunctionStatementSyntax)
            : 0;

    // Structures that add 1 plus the current nesting level and raise the
    // nesting level for everything inside them (sonar-dotnet nests the whole
    // node, including the condition). Switch sections, switch-expression
    // arms and `when` guards add nothing by themselves.
    private static readonly HashSet<Type> NestingStructureTypes =
    [
        typeof(IfStatementSyntax),
        typeof(ConditionalExpressionSyntax),
        typeof(SwitchStatementSyntax),
        typeof(SwitchExpressionSyntax),
        typeof(WhileStatementSyntax),
        typeof(DoStatementSyntax),
        typeof(ForStatementSyntax),
        typeof(ForEachStatementSyntax),
        typeof(ForEachVariableStatementSyntax),
        typeof(CatchClauseSyntax),
    ];

    // Raise nesting for their body but add nothing themselves.
    private static readonly HashSet<Type> NestingWithoutIncrementTypes =
    [
        typeof(SimpleLambdaExpressionSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(AnonymousMethodExpressionSyntax),
    ];

    public override void Visit(SyntaxNode? node)
    {
        // Same scope boundary as the cyclomatic walk (ADR-0004/0010): nested
        // local functions are their own report entry.
        if (node is null or LocalFunctionStatementSyntax)
        {
            return;
        }

        _score += IncrementFor(node) + IncrementForOperatorRun(node);
        _isRecursive |= IsSelfCall(node);

        if (!RaisesNesting(node))
        {
            base.Visit(node);
            return;
        }

        _nesting++;
        base.Visit(node);
        _nesting--;
    }

    // `goto` pays for nesting like a structure but does not raise nesting
    // (sonar-dotnet; the whitepaper gives it a flat +1). `else` and `else if`
    // are a flat +1: the `else` clause pays, its `if` does not.
    private int IncrementFor(SyntaxNode node)
    {
        if (IsNestingStructure(node) || node is GotoStatementSyntax)
        {
            return 1 + _nesting;
        }

        return node is ElseClauseSyntax ? 1 : 0;
    }

    private static readonly HashSet<SyntaxKind> LogicalOperatorKinds =
    [
        SyntaxKind.LogicalAndExpression,
        SyntaxKind.LogicalOrExpression,
        SyntaxKind.AndPattern,
        SyntaxKind.OrPattern,
    ];

    // A run of the same boolean operator (or pattern combinator) costs 1: a
    // node pays only when its left operand is not the same operator. A
    // same-kind right operand (`a && (b && c)`) continues the run. `!` and
    // parentheses around a different operator start a new run.
    private int IncrementForOperatorRun(SyntaxNode node)
    {
        if (!IsUncountedOperatorNode(node))
        {
            return 0;
        }

        var operands = node.ChildNodes().Select(StripParentheses).ToList();
        MarkContinuedRun(node, operands[1]);

        return operands[0].IsKind(node.Kind()) ? 0 : 1;
    }

    private bool IsUncountedOperatorNode(SyntaxNode node) =>
        LogicalOperatorKinds.Contains(node.Kind()) && !_continuedOperatorRuns.Contains(node);

    private void MarkContinuedRun(SyntaxNode node, SyntaxNode rightOperand)
    {
        if (rightOperand.IsKind(node.Kind()))
        {
            _continuedOperatorRuns.Add(rightOperand);
        }
    }

    // Syntax-only recursion detection: a plain `Name(...)` or
    // `this.Name(...)` call with the member's name and the same number of
    // arguments as the member has parameters. Members without a parameter
    // list (property accessors) never match. A constructor's `: this(...)`
    // initializer is not an invocation, so it is not recursion.
    private bool IsSelfCall(SyntaxNode node) =>
        node is InvocationExpressionSyntax invocation &&
        invocation.ArgumentList.Arguments.Count == _parameterCount &&
        CalledName(invocation.Expression) == _name;

    private static string? CalledName(ExpressionSyntax expression) => expression switch
    {
        IdentifierNameSyntax identifier => identifier.Identifier.Text,
        MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax, Name: IdentifierNameSyntax name } => name.Identifier.Text,
        _ => null,
    };

    private static SyntaxNode StripParentheses(SyntaxNode node)
    {
        while (node is ParenthesizedExpressionSyntax or ParenthesizedPatternSyntax)
        {
            node = node.ChildNodes().Single();
        }

        return node;
    }

    // The `if` of an `else if` neither pays nor nests: its body stays at the
    // same level as the body of the first `if` in the chain.
    private static bool IsNestingStructure(SyntaxNode node) =>
        NestingStructureTypes.Contains(node.GetType()) && !IsElseIf(node);

    private static bool IsElseIf(SyntaxNode node) =>
        node is IfStatementSyntax { Parent: ElseClauseSyntax };

    private static bool RaisesNesting(SyntaxNode node) =>
        IsNestingStructure(node) || NestingWithoutIncrementTypes.Contains(node.GetType());
}
