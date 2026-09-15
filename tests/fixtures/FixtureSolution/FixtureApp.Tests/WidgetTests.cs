using FixtureApp;

namespace FixtureApp.Tests;

public class WidgetTests
{
    [Fact]
    public void TrivialMethod_ReturnsOne()
    {
        Assert.Equal(1, new Widget().TrivialMethod());
    }
}
