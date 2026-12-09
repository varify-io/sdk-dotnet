using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Varify.AspNetCore.TagHelpers;

/// <summary>
/// Renders the script that reports the page's exposures to varify.js. Put it last in the layout's
/// <c>&lt;body&gt;</c>, after <c>RenderBody()</c> and every <c>RenderSection()</c>: an experiment rendered after it
/// isn't tracked.
/// </summary>
/// <example><c>&lt;varify-tracking nonce="@cspNonce" /&gt;</c></example>
[HtmlTargetElement("varify-tracking")]
public sealed class VarifyTrackingTagHelper : TagHelper
{
    /// <summary>The Content-Security-Policy nonce for the script element, if the page uses one.</summary>
    [HtmlAttributeName("nonce")]
    public string? Nonce { get; set; }

    /// <summary>The current view, set by Razor.</summary>
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        output.TagName = null;
        output.Content.SetHtmlContent(ViewContext.HttpContext.GetVarifyVisitor().RenderTrackingSnippet(Nonce));
    }
}
