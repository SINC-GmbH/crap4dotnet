using Crap4Dotnet.Coverage;

namespace Crap4Dotnet.Coverage.Tests;

public class CoberturaParserTests
{
    private const string Xml = """
        <?xml version="1.0" encoding="UTF-8"?>
        <coverage line-rate="0.5">
          <packages>
            <package name="Sample">
              <classes>
                <class name="Sample.Widget" filename="Widget.cs">
                  <lines>
                    <line number="5" hits="3" branch="false" />
                    <line number="6" hits="3" branch="false" />
                    <line number="10" hits="0" branch="false" />
                  </lines>
                </class>
              </classes>
            </package>
          </packages>
        </coverage>
        """;

    [Fact]
    public void FullyCoveredRange_ReturnsOneHundredPercent()
    {
        var data = CoberturaParser.Parse(Xml);

        var coverage = data.GetRangeCoverage("Widget.cs", startLine: 5, endLine: 6);

        Assert.Equal(1.0, coverage);
    }

    [Fact]
    public void UncoveredRange_ReturnsZeroPercent()
    {
        var data = CoberturaParser.Parse(Xml);

        var coverage = data.GetRangeCoverage("Widget.cs", startLine: 10, endLine: 10);

        Assert.Equal(0.0, coverage);
    }

    [Fact]
    public void RangeWithNoCoverageData_IsUnresolvable()
    {
        var data = CoberturaParser.Parse(Xml);

        var coverage = data.GetRangeCoverage("Widget.cs", startLine: 20, endLine: 25);

        Assert.Null(coverage);
    }

    [Fact]
    public void UnknownFile_IsUnresolvable()
    {
        var data = CoberturaParser.Parse(Xml);

        var coverage = data.GetRangeCoverage("Other.cs", startLine: 5, endLine: 6);

        Assert.Null(coverage);
    }

    [Fact]
    public void AbsoluteRecordedPath_MatchesSolutionRelativeQuery()
    {
        const string xmlWithAbsolutePath = """
            <?xml version="1.0" encoding="UTF-8"?>
            <coverage line-rate="0.5">
              <packages>
                <package name="Sample">
                  <classes>
                    <class name="Sample.Widget" filename="home/user/repo/Sample/Widget.cs">
                      <lines>
                        <line number="5" hits="3" branch="false" />
                      </lines>
                    </class>
                  </classes>
                </package>
              </packages>
            </coverage>
            """;

        var data = CoberturaParser.Parse(xmlWithAbsolutePath);

        var coverage = data.GetRangeCoverage("Sample/Widget.cs", startLine: 5, endLine: 5);

        Assert.Equal(1.0, coverage);
    }

    [Fact]
    public void RecordedPathShorterThanQuery_StillMatchesBySuffix()
    {
        // Coverlet has been observed recording a path relative to a
        // project's parent directory (e.g. "Sample/Widget.cs"), dropping an
        // intermediate folder (e.g. "src/") that the solution-relative
        // query includes.
        const string xmlWithShortPath = """
            <?xml version="1.0" encoding="UTF-8"?>
            <coverage line-rate="0.5">
              <packages>
                <package name="Sample">
                  <classes>
                    <class name="Sample.Widget" filename="Sample/Widget.cs">
                      <lines>
                        <line number="5" hits="3" branch="false" />
                      </lines>
                    </class>
                  </classes>
                </package>
              </packages>
            </coverage>
            """;

        var data = CoberturaParser.Parse(xmlWithShortPath);

        var coverage = data.GetRangeCoverage("src/Sample/Widget.cs", startLine: 5, endLine: 5);

        Assert.Equal(1.0, coverage);
    }

    [Fact]
    public void MultipleReports_MergeByTakingMaxHitsPerLine()
    {
        // Reproduces a real solution with multiple test projects: one
        // report recorded a line as never hit (e.g. a test project that
        // drives the code under test out-of-process, so Coverlet's
        // in-process instrumentation sees nothing), another recorded the
        // same line as genuinely covered by its own in-process tests.
        const string reportWithZeroHits = """
            <?xml version="1.0" encoding="UTF-8"?>
            <coverage line-rate="0">
              <packages>
                <package name="Sample">
                  <classes>
                    <class name="Sample.Widget" filename="Sample/Widget.cs">
                      <lines>
                        <line number="5" hits="0" branch="false" />
                      </lines>
                    </class>
                  </classes>
                </package>
              </packages>
            </coverage>
            """;
        const string reportWithRealHits = """
            <?xml version="1.0" encoding="UTF-8"?>
            <coverage line-rate="1">
              <packages>
                <package name="Sample">
                  <classes>
                    <class name="Sample.Widget" filename="Sample/Widget.cs">
                      <lines>
                        <line number="5" hits="12" branch="false" />
                      </lines>
                    </class>
                  </classes>
                </package>
              </packages>
            </coverage>
            """;

        var data = CoberturaParser.Parse([reportWithZeroHits, reportWithRealHits]);

        var coverage = data.GetRangeCoverage("Sample/Widget.cs", startLine: 5, endLine: 5);

        Assert.Equal(1.0, coverage);
    }
}
