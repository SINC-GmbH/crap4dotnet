namespace Crap4Dotnet.Complexity;

public sealed record ScoreableMember(
    string Name,
    string Namespace,
    string TypeName,
    int StartLine,
    int EndLine,
    int ComplexityScore,
    int CognitiveComplexityScore);
