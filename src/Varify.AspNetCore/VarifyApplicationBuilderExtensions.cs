using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Varify.AspNetCore;

/// <summary>Adds Varify to the request pipeline.</summary>
public static class VarifyApplicationBuilderExtensions
{
    /// <summary>
    /// Evaluates the visitor of every request that reaches it and writes the <c>varify</c> cookie when their
    /// assignments changed. Add it after static files and before the endpoints that render experiments.
    /// </summary>
    /// <exception cref="InvalidOperationException"><c>AddVarify()</c> wasn't called.</exception>
    /// <exception cref="ArgumentException">The <see cref="VarifyOptions"/> are invalid.</exception>
    public static IApplicationBuilder UseVarify(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        // Resolved here so a misconfiguration stops the app at startup instead of failing every request.
        var client = app.ApplicationServices.GetService<VarifyClient>()
            ?? throw new InvalidOperationException("Call services.AddVarify() before app.UseVarify().");
        var cookie = app.ApplicationServices.GetRequiredService<IOptions<VarifyCookieOptions>>().Value;
        return app.Use(next => new VarifyMiddleware(next, client, cookie).InvokeAsync);
    }
}
