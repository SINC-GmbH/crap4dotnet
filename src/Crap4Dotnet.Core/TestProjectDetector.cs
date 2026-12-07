using System.Xml.Linq;

namespace Crap4Dotnet.Core;

public static class TestProjectDetector
{
    private static readonly string[] TestSdkPackageIds =
    [
        "Microsoft.NET.Test.Sdk",
        "xunit",
        "xunit.v3",
        "NUnit",
        "MSTest.TestFramework",
        "TUnit",
        "TUnit.Core",
        "TUnit.Engine",
    ];

    public static bool IsTestProject(string csprojPath)
    {
        var document = XDocument.Load(csprojPath);

        return ReferencesTestSdkPackage(document) || DeclaresIsTestProject(document);
    }

    private static bool ReferencesTestSdkPackage(XDocument document) =>
        document
            .Descendants("PackageReference")
            .Select(element => element.Attribute("Include")?.Value)
            .Any(include => include is not null && TestSdkPackageIds.Contains(include, StringComparer.OrdinalIgnoreCase));

    private static bool DeclaresIsTestProject(XDocument document) =>
        document
            .Descendants("IsTestProject")
            .Any(element => string.Equals(element.Value.Trim(), "true", StringComparison.OrdinalIgnoreCase));
}
