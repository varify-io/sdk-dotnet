using Varify.Internal;

namespace Varify.Tests.Internal;

public sealed class TrackingSnippetTests
{
    [Fact]
    public void Render_RendersNothingWithoutExposures()
    {
        Tracking[] exposures = [];

        var snippet = TrackingSnippet.Render(exposures, null);

        Assert.Equal("", snippet);
    }

    [Fact]
    public void Render_RendersThePayloadsVarifyJsExpects()
    {
        Tracking[] exposures = [new(269, "checkout", 311, "new"), new(269, "hero", 0, null)];

        var snippet = TrackingSnippet.Render(exposures, null);

        Assert.Contains(
            """[{"experiment":{"id":269,"name":"checkout"},"variation":{"id":311,"name":"new"}},"""
            + """{"experiment":{"id":269,"name":"hero"},"variation":{"id":null,"name":null}}]""",
            snippet,
            StringComparison.Ordinal);
        Assert.StartsWith("<script>", snippet, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_CannotBeBrokenOutOfBySlugs()
    {
        Tracking[] exposures = [new(269, "</script><script>alert(1)</script>", 0, null)];

        var snippet = TrackingSnippet.Render(exposures, null);

        Assert.Equal(2, snippet.Split(["</script>"], StringSplitOptions.None).Length);
    }

    [Fact]
    public void Render_CarriesTheCspNonce()
    {
        Tracking[] exposures = [new(269, "checkout", 0, null)];

        var snippet = TrackingSnippet.Render(exposures, "r4nd\"om");

        Assert.StartsWith("<script nonce=\"r4nd&quot;om\">", snippet, StringComparison.Ordinal);
    }
}
