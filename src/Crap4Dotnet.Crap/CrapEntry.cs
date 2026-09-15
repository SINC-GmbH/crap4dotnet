namespace Crap4Dotnet.Crap;

public sealed record CrapEntry(
    string Name,
    string Namespace,
    string TypeName,
    int Complexity,
    double? Coverage,
    double? Score);
