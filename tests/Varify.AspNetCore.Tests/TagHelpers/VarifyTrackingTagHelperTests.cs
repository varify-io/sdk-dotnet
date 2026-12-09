using Varify.AspNetCore.TagHelpers;
using Varify.AspNetCore.Tests.Support;

namespace Varify.AspNetCore.Tests.TagHelpers;

public sealed class VarifyTrackingTagHelperTests
{
    [Fact]
    public async Task Process_RendersTheExposuresWithTheNonce()
    {
        var view = await TagHelperView.ForReturningVisitor();
        view.Visitor.GetAssignment(48812);

        var html = view.Render(new VarifyTrackingTagHelper { Nonce = "r4nd0m" }, "");

        Assert.StartsWith("<script nonce=\"r4nd0m\">", html, StringComparison.Ordinal);
        Assert.Contains("\"id\":48839", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Process_RendersNothingWithoutExposures()
    {
        var view = await TagHelperView.ForReturningVisitor();

        var html = view.Render(new VarifyTrackingTagHelper(), "");

        Assert.Equal("", html);
    }
}
