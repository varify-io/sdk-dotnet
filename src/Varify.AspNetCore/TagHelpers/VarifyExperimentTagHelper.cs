using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Varify.AspNetCore.TagHelpers;

/// <summary>
/// Renders its content only when the visitor sees the given variation, or the original with <c>original</c>, without
/// a wrapping element. Rendering it counts as an exposure, whichever variation the visitor sees. A
/// <c>variation</c> that is <see langword="null"/> at runtime renders nothing.
/// </summary>
/// <example><c>&lt;varify-experiment id="269" variation="311"&gt;…&lt;/varify-experiment&gt;</c></example>
[HtmlTargetElement("varify-experiment")]
public sealed class VarifyExperimentTagHelper : TagHelper
{
    private const string IdAttribute = "id";
    private const string VariationAttribute = "variation";
    private const string OriginalAttribute = "original";

    /// <summary>The experiment's id.</summary>
    [HtmlAttributeName(IdAttribute)]
    public long ExperimentId { get; set; }

    /// <summary>The variation the content is for. Leave it out and set <c>original</c> for the original.</summary>
    [HtmlAttributeName(VariationAttribute)]
    public long? VariationId { get; set; }

    /// <summary>The current view, set by Razor.</summary>
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);
        // Mistakes in the markup throw, so they show on the first render instead of every variation showing at once.
        if (!context.AllAttributes.ContainsName(IdAttribute))
        {
            throw new InvalidOperationException("<varify-experiment> needs id=\"…\".");
        }

        // A bound bool attribute would need a value; `original` is a flag, so that `original="false"` can't mislead.
        var original = context.AllAttributes.TryGetAttribute(OriginalAttribute, out var originalAttribute);
        if (original && originalAttribute.ValueStyle != HtmlAttributeValueStyle.Minimized)
        {
            throw new InvalidOperationException($"<varify-experiment id=\"{ExperimentId}\"> takes original without a value.");
        }

        if (original == context.AllAttributes.ContainsName(VariationAttribute))
        {
            throw new InvalidOperationException(
                $"<varify-experiment id=\"{ExperimentId}\"> needs either variation=\"…\" or original, not both.");
        }

        output.TagName = null;
        var assignment = ViewContext.HttpContext.GetVarifyVisitor().GetAssignment(ExperimentId);
        var visible = original ? assignment.IsOriginal : VariationId is { } variationId && assignment.Is(variationId);
        if (!visible)
        {
            output.SuppressOutput();
        }
    }
}
