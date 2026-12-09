using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Varify.AspNetCore.TagHelpers;

namespace Varify.AspNetCore.Tests.Support;

/// <summary>Renders tag helpers the way a Razor view does, within one request.</summary>
internal sealed class TagHelperView
{
    private readonly ViewContext _viewContext;

    private TagHelperView(HttpContext httpContext)
    {
        _viewContext = new ViewContext { HttpContext = httpContext };
    }

    public VarifyVisitor Visitor => _viewContext.HttpContext.GetVarifyVisitor();

    /// <summary>A request <c>UseVarify()</c> evaluated for <see cref="Fixtures.ReturningCookie"/>.</summary>
    public static async Task<TagHelperView> ForReturningVisitor()
    {
        using var client = Fixtures.Client();
        var visitor = await client.GetVisitorAsync(new VarifyRequest(Fixtures.ReturningCookie, null, Fixtures.Browser));
        var httpContext = new DefaultHttpContext();
        httpContext.Features.Set(new VarifyFeature(visitor, evaluated: true));
        return new TagHelperView(httpContext);
    }

    public static TagHelperView WithoutMiddleware() => new(new DefaultHttpContext());

    /// <param name="helper">The tag helper, with its bound properties set as Razor would set them.</param>
    /// <param name="childContent">The element's content.</param>
    /// <param name="attributes">Every attribute in the markup, bound or not, as Razor lists them.</param>
    public string Render(TagHelper helper, string childContent, params TagHelperAttribute[] attributes)
    {
        switch (helper)
        {
            case VarifyExperimentTagHelper experiment:
                experiment.ViewContext = _viewContext;
                break;
            case VarifyTrackingTagHelper tracking:
                tracking.ViewContext = _viewContext;
                break;
        }

        var context = new TagHelperContext([.. attributes], new Dictionary<object, object>(), "test");
        var output = new TagHelperOutput(
            "varify",
            [.. attributes],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        output.Content.SetContent(childContent);

        helper.Process(context, output);

        using var writer = new StringWriter();
        output.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }
}
