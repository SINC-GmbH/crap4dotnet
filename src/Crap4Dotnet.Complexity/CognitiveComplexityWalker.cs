using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Crap4Dotnet.Complexity;

// Cognitive complexity (SonarSource S3776, following sonar-dotnet's C#
// implementation). Kept separate from the cyclomatic scoring in
// ComplexityAnalyzer because the rules differ.
internal sealed class CognitiveComplexityWalker : CSharpSyntaxWalker
{
    private int _nesting;
    private int _score;

    private CognitiveComplexityWalker(int startingNesting)
    {
        _nesting = startingNesting;
    }

    public static int Compute(SyntaxNode member, string name, int startingNesting)
    {
        var walker = new CognitiveComplexityWalker(startingNesting);

        // Visit the children, not the member itself, so a local function
        // being scored as its own row is not skipped by the scope boundary.
        foreach (var child in member.ChildNodes())
        {
            walker.Visit(child);
        }

        return walker._score;
    }

    // Structures that add 1 plus the current nesting level and raise the
    // nesting level for everything inside them (sonar-dotnet nests the whole
    // node, including the condition).
    private static readonly HashSet<Type> NestingStructureTypes =
    [
        typeof(IfStatementSyntax),
        typeof(WhileStatementSyntax),
        typeof(DoStatementSyntax),
        typeof(ForStatementSyntax),
        typeof(ForEachStatementSyntax),
        typeof(ForEachVariableStatementSyntax),
    ];

    public override void Visit(SyntaxNode? node)
    {
        // Same scope boundary as the cyclomatic walk (ADR-0004/0010): nested
        // local functions are their own report entry.
        if (node is null or LocalFunctionStatementSyntax)
        {
            return;
        }

        if (!IsNestingStructure(node))
        {
            base.Visit(node);
            return;
        }

        _score += 1 + _nesting;
        _nesting++;
        base.Visit(node);
        _nesting--;
    }

    private static bool IsNestingStructure(SyntaxNode node) =>
        NestingStructureTypes.Contains(node.GetType());
}
