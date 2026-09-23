using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Crap4Dotnet.Complexity;

public static class ComplexityAnalyzer
{
    public static IReadOnlyList<ScoreableMember> Analyze(string sourceText)
    {
        var root = CSharpSyntaxTree.ParseText(sourceText).GetCompilationUnitRoot();

        var members = new List<ScoreableMember>();
        members.AddRange(AnalyzeNamedMembers<MethodDeclarationSyntax>(root, m => m.Identifier));
        members.AddRange(AnalyzeNamedMembers<ConstructorDeclarationSyntax>(root, c => c.Identifier));
        members.AddRange(AnalyzeNamedMembers<LocalFunctionStatementSyntax>(root, l => l.Identifier));
        members.AddRange(AnalyzeProperties(root));

        return members;
    }

    // Methods, constructors, and local functions are all scored the same
    // way (ADR-0004): skip if trivial (no body), otherwise score as their
    // own entry named after their identifier.
    private static IEnumerable<ScoreableMember> AnalyzeNamedMembers<TNode>(
        CompilationUnitSyntax root, Func<TNode, SyntaxToken> identifierSelector)
        where TNode : SyntaxNode
    {
        foreach (var node in root.DescendantNodes().OfType<TNode>())
        {
            if (HasBody(node))
            {
                yield return CreateMember(node, identifierSelector(node).Text);
            }
        }
    }

    private static IEnumerable<ScoreableMember> AnalyzeProperties(CompilationUnitSyntax root)
    {
        foreach (var propertyNode in root.DescendantNodes().OfType<PropertyDeclarationSyntax>())
        {
            foreach (var member in AnalyzeProperty(propertyNode))
            {
                yield return member;
            }
        }
    }

    private static IEnumerable<ScoreableMember> AnalyzeProperty(PropertyDeclarationSyntax propertyNode) =>
        propertyNode.ExpressionBody is not null
            ? AnalyzeExpressionBodiedProperty(propertyNode)
            : AnalyzeAccessorListProperty(propertyNode);

    private static IEnumerable<ScoreableMember> AnalyzeExpressionBodiedProperty(PropertyDeclarationSyntax propertyNode)
    {
        if (ComputeComplexity(propertyNode) > 1)
        {
            yield return CreateMember(propertyNode, propertyNode.Identifier.Text);
        }
    }

    private static IEnumerable<ScoreableMember> AnalyzeAccessorListProperty(PropertyDeclarationSyntax propertyNode)
    {
        if (propertyNode.AccessorList is null)
        {
            yield break;
        }

        foreach (var accessor in propertyNode.AccessorList.Accessors)
        {
            if (QualifiesAsBranchingAccessor(accessor))
            {
                yield return CreateMember(accessor, propertyNode.Identifier.Text);
            }
        }
    }

    private static bool QualifiesAsBranchingAccessor(AccessorDeclarationSyntax accessor) =>
        HasBody(accessor) && ComputeComplexity(accessor) > 1;

    // A method/constructor/local function/accessor "has a body" exactly when
    // it has a block body or an expression body as a direct child — true
    // regardless of which of those declaration kinds `node` is, so no
    // per-kind dispatch is needed.
    private static bool HasBody(SyntaxNode node) =>
        node.ChildNodes().Any(IsBodyNode);

    private static bool IsBodyNode(SyntaxNode node) =>
        node is BlockSyntax or ArrowExpressionClauseSyntax;

    private static ScoreableMember CreateMember(SyntaxNode node, string name)
    {
        var lineSpan = node.GetLocation().GetLineSpan();
        return new ScoreableMember(
            Name: name,
            Namespace: GetNamespace(node),
            TypeName: GetContainingTypeName(node),
            StartLine: lineSpan.StartLinePosition.Line + 1,
            EndLine: lineSpan.EndLinePosition.Line + 1,
            ComplexityScore: ComputeComplexity(node),
            CognitiveComplexityScore: CognitiveComplexityWalker.Compute(node, name, CognitiveComplexityWalker.StartingNestingFor(node)));
    }

    private static int ComputeComplexity(SyntaxNode memberNode)
    {
        var complexity = 1;

        foreach (var node in DescendantsWithinScope(memberNode))
        {
            if (IsDecisionPoint(node))
            {
                complexity++;
            }
        }

        return complexity;
    }

    // Node kinds that are always a decision point on their own (ADR-0008),
    // checked via a type-set lookup rather than a per-kind switch so this
    // stays a single comparison no matter how many kinds are in the set.
    private static readonly HashSet<Type> UnconditionalDecisionPointTypes =
    [
        typeof(IfStatementSyntax),
        typeof(WhileStatementSyntax),
        typeof(DoStatementSyntax),
        typeof(ForStatementSyntax),
        typeof(ForEachStatementSyntax),
        typeof(ForEachVariableStatementSyntax),
        typeof(CaseSwitchLabelSyntax),
        typeof(CasePatternSwitchLabelSyntax),
        typeof(SwitchExpressionArmSyntax),
        typeof(CatchClauseSyntax),
        typeof(ConditionalExpressionSyntax),
    ];

    private static bool IsDecisionPoint(SyntaxNode node) =>
        UnconditionalDecisionPointTypes.Contains(node.GetType()) || IsLogicalAndOr(node);

    private static bool IsLogicalAndOr(SyntaxNode node) =>
        node is BinaryExpressionSyntax binary &&
        (binary.IsKind(SyntaxKind.LogicalAndExpression) || binary.IsKind(SyntaxKind.LogicalOrExpression));

    // Yields descendants of a scoreable member's body, stopping at nested
    // local functions (ADR-0004/0010): their decision points belong to
    // their own report entry, not the enclosing member's.
    private static IEnumerable<SyntaxNode> DescendantsWithinScope(SyntaxNode node)
    {
        foreach (var child in node.ChildNodes())
        {
            yield return child;

            if (child is LocalFunctionStatementSyntax)
            {
                continue;
            }

            foreach (var descendant in DescendantsWithinScope(child))
            {
                yield return descendant;
            }
        }
    }

    private static string GetNamespace(SyntaxNode node)
    {
        for (var current = node.Parent; current is not null; current = current.Parent)
        {
            if (current is BaseNamespaceDeclarationSyntax namespaceDeclaration)
            {
                return namespaceDeclaration.Name.ToString();
            }
        }

        return string.Empty;
    }

    private static string GetContainingTypeName(SyntaxNode node)
    {
        for (var current = node.Parent; current is not null; current = current.Parent)
        {
            if (current is TypeDeclarationSyntax typeDeclaration)
            {
                return typeDeclaration.Identifier.Text;
            }
        }

        return string.Empty;
    }
}
