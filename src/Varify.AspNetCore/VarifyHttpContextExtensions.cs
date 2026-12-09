using Microsoft.AspNetCore.Http;

namespace Varify.AspNetCore;

/// <summary>Access to the request's visitor.</summary>
public static class VarifyHttpContextExtensions
{
    /// <summary>
    /// The visitor <c>UseVarify()</c> evaluated for this request. Without it, e.g. for a path outside the middleware,
    /// an untracked visitor who sees the original. Every call within a request returns the same visitor.
    /// </summary>
    public static VarifyVisitor GetVarifyVisitor(this HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Features.Get<VarifyFeature>() is { } feature)
        {
            return feature.Visitor;
        }

        var untracked = new VarifyFeature(VarifyVisitor.Untracked(), evaluated: false);
        context.Features.Set(untracked);
        return untracked.Visitor;
    }
}
