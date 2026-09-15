using System.Xml.Linq;

namespace Crap4Dotnet.Core;

public static class TestProjectDetector
{
    private static readonly string[] TestSdkPackageIds =
    [
        "Microsoft.NET.Test.Sdk",
        "xunit",
        "NUnit",
        "MSTest.TestFramework",
    ];

    public static bool IsTestProject(string csprojPath)
    {
        var document = XDocument.Load(csprojPath);

        return document
            .Descendants("PackageReference")
            .Select(element => element.Attribute("Include")?.Value)
            .Any(include => include is not null && TestSdkPackageIds.Contains(include, StringComparer.OrdinalIgnoreCase));
    }
}
