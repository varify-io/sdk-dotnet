using Microsoft.AspNetCore.Razor.TagHelpers;
using Varify.AspNetCore.TagHelpers;
using Varify.AspNetCore.Tests.Support;

namespace Varify.AspNetCore.Tests.TagHelpers;

public sealed class VarifyExperimentTagHelperTests
{
    private static readonly TagHelperAttribute _id = new("id", 48812L);
    private static readonly TagHelperAttribute _original = new("original");

    [Fact]
    public async Task Process_RendersTheContentOfTheVisitorsVariation()
    {
        var view = await TagHelperView.ForReturningVisitor();

        var html = view.Render(Variation(48839), "green", _id, VariationAttribute(48839));

        Assert.Equal("green", html);
    }

    [Fact]
    public async Task Process_RendersNothingForAnotherVariation()
    {
        var view = await TagHelperView.ForReturningVisitor();

        var html = view.Render(Variation(48838), "blue", _id, VariationAttribute(48838));

        Assert.Equal("", html);
    }

    [Fact]
    public void Process_RendersNothingForAVariationThatIsNullAtRuntime()
    {
        var view = TagHelperView.WithoutMiddleware();

        var html = view.Render(Variation(null), "content", _id, VariationAttribute(null));

        Assert.Equal("", html);
    }

    [Fact]
    public async Task Process_RendersTheOriginalOnlyForVisitorsWhoSeeIt()
    {
        var assigned = await TagHelperView.ForReturningVisitor();
        var untracked = TagHelperView.WithoutMiddleware();

        var assignedHtml = assigned.Render(Variation(null), "original", _id, _original);
        var untrackedHtml = untracked.Render(Variation(null), "original", _id, _original);

        Assert.Equal("", assignedHtml);
        Assert.Equal("original", untrackedHtml);
    }

    [Fact]
    public async Task Process_CountsAnExposureAlsoWhenItRendersNothing()
    {
        var view = await TagHelperView.ForReturningVisitor();
        view.Render(Variation(48838), "blue", _id, VariationAttribute(48838));

        var snippet = view.Render(new VarifyTrackingTagHelper(), "");

        Assert.Contains("\"id\":48812", snippet, StringComparison.Ordinal);
    }

    // `original`: null leaves it out, "" writes it without a value.
    [Theory]
    [InlineData(true, false, null)]
    [InlineData(true, true, "")]
    [InlineData(true, false, "false")]
    [InlineData(false, true, null)]
    public void Process_ThrowsForAMarkupMistake(bool withId, bool withVariation, string? original)
    {
        var view = TagHelperView.WithoutMiddleware();
        var attributes = new List<TagHelperAttribute>();
        if (withId)
        {
            attributes.Add(_id);
        }

        if (withVariation)
        {
            attributes.Add(VariationAttribute(48839));
        }

        if (original is not null)
        {
            attributes.Add(original == "" ? _original : new TagHelperAttribute("original", original));
        }

        Assert.Throws<InvalidOperationException>(() => view.Render(Variation(48839), "content", [.. attributes]));
    }

    private static VarifyExperimentTagHelper Variation(long? variationId) =>
        new() { ExperimentId = 48812, VariationId = variationId };

    private static TagHelperAttribute VariationAttribute(long? variationId) => new("variation", variationId);
}
