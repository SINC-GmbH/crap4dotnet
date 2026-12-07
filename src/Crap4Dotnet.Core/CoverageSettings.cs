using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Crap4Dotnet.Core;

/// <summary>
/// Only the <c>ModulePaths</c> of a Microsoft.CodeCoverage settings file; the engine applies the rest (ADR-0020).
/// </summary>
public sealed class CoverageSettings
{
    private readonly IReadOnlyList<Regex> _include;
    private readonly IReadOnlyList<Regex> _exclude;

    private CoverageSettings(XElement codeCoverage)
    {
        var modulePaths = codeCoverage.Element("ModulePaths");
        _include = Patterns(modulePaths?.Element("Include"));
        _exclude = Patterns(modulePaths?.Element("Exclude"));
    }

    /// <summary>A standalone settings file or a .runsettings file.</summary>
    public static CoverageSettings Load(string path)
    {
        try
        {
            var codeCoverage = XDocument.Load(path).Descendants("CodeCoverage").FirstOrDefault()
                ?? throw new InvalidOperationException($"no <CodeCoverage> element in coverage settings {path}");
            return new CoverageSettings(codeCoverage);
        }
        catch (Exception ex) when (ex is System.Xml.XmlException or RegexParseException)
        {
            throw new InvalidOperationException($"invalid coverage settings {path}: {ex.Message}", ex);
        }
    }

    public bool IncludesModule(string modulePath) =>
        (_include.Count == 0 || _include.Any(pattern => pattern.IsMatch(modulePath))) &&
        !_exclude.Any(pattern => pattern.IsMatch(modulePath));

    private static List<Regex> Patterns(XElement? section) =>
        section?.Elements("ModulePath")
            .Select(element => element.Value.Trim())
            .Where(pattern => pattern.Length > 0)
            .Select(pattern => new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            .ToList() ?? [];
}
