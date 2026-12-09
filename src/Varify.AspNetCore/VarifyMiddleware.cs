using Microsoft.AspNetCore.Http;

namespace Varify.AspNetCore;

internal sealed class VarifyMiddleware(RequestDelegate next, VarifyClient client, VarifyCookieOptions cookie)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // An exception handler or status code page runs the pipeline again: keep the visitor whose
        // assignments the first pass may already have read.
        if (context.Features.Get<VarifyFeature>() is not { Evaluated: true })
        {
            var visitor = await Evaluate(context.Request).ConfigureAwait(false);
            context.Features.Set(new VarifyFeature(visitor, evaluated: true));
            // As the response starts rather than now: an exception handler clears the headers before it renders
            // its page, but the callback survives, and only by then is it known whether the page read assignments.
            context.Response.OnStarting(() =>
            {
                WriteHeaders(context, visitor);
                return Task.CompletedTask;
            });
        }

        await next(context).ConfigureAwait(false);
    }

    private ValueTask<VarifyVisitor> Evaluate(HttpRequest request)
    {
        var forceParameter = request.Query.TryGetValue(VarifyRequest.ForceParameterName, out var force) ? force[0] : null;
        return client.GetVisitorAsync(new VarifyRequest(
            request.Cookies[cookie.Name],
            forceParameter,
            request.Headers.UserAgent.ToString()));
    }

    private void WriteHeaders(HttpContext context, VarifyVisitor visitor)
    {
        if (visitor.NeedsCookieWrite)
        {
            context.Response.Cookies.Append(cookie.Name, visitor.CookieValue, new CookieOptions
            {
                Domain = cookie.Domain,
                Path = "/",
                MaxAge = cookie.MaxAge,
                SameSite = cookie.SameSite,
                Secure = context.Request.IsHttps,
                HttpOnly = true,
                IsEssential = cookie.IsEssential,
            });
        }

        // A shared cache would hand this visitor's variations to everyone else, and drops the Set-Cookie that
        // assigns a new visitor.
        if (visitor.NeedsCookieWrite || visitor.HasReadAssignments)
        {
            context.Response.Headers.CacheControl = "private, no-store, max-age=0";
        }
    }
}
