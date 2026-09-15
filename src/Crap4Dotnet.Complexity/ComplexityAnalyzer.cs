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
            if (methodNode.Body is null && methodNode.ExpressionBody is null)
            {
                continue;
            }

            var lineSpan = methodNode.GetLocation().GetLineSpan();
            members.Add(new ScoreableMember(
                Name: methodNode.Identifier.Text,
                Namespace: GetNamespace(methodNode),
                TypeName: GetContainingTypeName(methodNode),
                StartLine: lineSpan.StartLinePosition.Line + 1,
                EndLine: lineSpan.EndLinePosition.Line + 1,
                ComplexityScore: ComputeComplexity(methodNode)));
        }

        return members;
    }

    private static int ComputeComplexity(SyntaxNode methodNode)
    {
        var complexity = 1;
        complexity += methodNode.DescendantNodes().OfType<IfStatementSyntax>().Count();
        return complexity;
    }

    private static string GetNamespace(SyntaxNode node)
    {
        for (var current = node.Parent; current is not null; current = current.Parent)
        {
            switch (current)
            {
                case BaseNamespaceDeclarationSyntax namespaceDeclaration:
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
