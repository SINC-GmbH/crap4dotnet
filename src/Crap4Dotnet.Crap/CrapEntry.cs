namespace Crap4Dotnet.Crap;

public sealed record CrapEntry(
    string Name,
    string Namespace,
    string TypeName,
    int Complexity,
    int CognitiveComplexity,
    double? Coverage,
    double? Score,
    string FilePath,
    int Line);
