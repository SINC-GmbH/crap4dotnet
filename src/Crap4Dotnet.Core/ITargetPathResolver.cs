namespace Crap4Dotnet.Core;

public interface ITargetPathResolver
{
    /// <returns>Null when it cannot be determined.</returns>
    string? Resolve(string projectPath);
}
