using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Crap4Dotnet.Complexity;

public static class ComplexityAnalyzer
{
    public static IReadOnlyList<ScoreableMember> Analyze(string sourceText)
    {
        var tree = CSharpSyntaxTree.ParseText(sourceText);
        var root = tree.GetCompilationUnitRoot();

        var members = new List<ScoreableMember>();

        foreach (var methodNode in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            if (!HasBody(methodNode))
            {
                continue;
            }

            members.Add(CreateMember(methodNode, methodNode.Identifier.Text));
        }

        foreach (var constructorNode in root.DescendantNodes().OfType<ConstructorDeclarationSyntax>())
        {
            if (!HasBody(constructorNode))
            {
                continue;
            }

            members.Add(CreateMember(constructorNode, constructorNode.Identifier.Text));
        }

        foreach (var localFunctionNode in root.DescendantNodes().OfType<LocalFunctionStatementSyntax>())
        {
            if (!HasBody(localFunctionNode))
            {
                continue;
            }

            members.Add(CreateMember(localFunctionNode, localFunctionNode.Identifier.Text));
        }

        foreach (var propertyNode in root.DescendantNodes().OfType<PropertyDeclarationSyntax>())
        {
            members.AddRange(AnalyzeProperty(propertyNode));
        }

        return members;
    }

    private static IEnumerable<ScoreableMember> AnalyzeProperty(PropertyDeclarationSyntax propertyNode)
    {
        if (propertyNode.ExpressionBody is not null)
        {
            if (ComputeComplexity(propertyNode) > 1)
            {
                yield return CreateMember(propertyNode, propertyNode.Identifier.Text);
            }

            yield break;
        }

        if (propertyNode.AccessorList is null)
        {
            yield break;
        }

        foreach (var accessor in propertyNode.AccessorList.Accessors)
        {
            if (!HasBody(accessor))
            {
                continue;
            }

            if (ComputeComplexity(accessor) > 1)
            {
                yield return CreateMember(accessor, propertyNode.Identifier.Text);
            }
        }
    }

    private static bool HasBody(SyntaxNode node) => node switch
    {
        MethodDeclarationSyntax method => method.Body is not null || method.ExpressionBody is not null,
        ConstructorDeclarationSyntax constructor => constructor.Body is not null || constructor.ExpressionBody is not null,
        LocalFunctionStatementSyntax localFunction => localFunction.Body is not null || localFunction.ExpressionBody is not null,
        AccessorDeclarationSyntax accessor => accessor.Body is not null || accessor.ExpressionBody is not null,
        _ => false,
    };

    private static ScoreableMember CreateMember(SyntaxNode node, string name)
    {
        var lineSpan = node.GetLocation().GetLineSpan();
        return new ScoreableMember(
            Name: name,
            Namespace: GetNamespace(node),
            TypeName: GetContainingTypeName(node),
            StartLine: lineSpan.StartLinePosition.Line + 1,
            EndLine: lineSpan.EndLinePosition.Line + 1,
            ComplexityScore: ComputeComplexity(node));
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

    private static bool IsDecisionPoint(SyntaxNode node) => node switch
    {
        IfStatementSyntax => true,
        WhileStatementSyntax => true,
        DoStatementSyntax => true,
        ForStatementSyntax => true,
        ForEachStatementSyntax => true,
        ForEachVariableStatementSyntax => true,
        CaseSwitchLabelSyntax => true,
        CasePatternSwitchLabelSyntax => true,
        SwitchExpressionArmSyntax => true,
        WhenClauseSyntax => true,
        BinaryPatternSyntax => true,
        CatchClauseSyntax => true,
        ConditionalExpressionSyntax => true,
        BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.LogicalAndExpression) || binary.IsKind(SyntaxKind.LogicalOrExpression) => true,
        _ => false,
    };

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
