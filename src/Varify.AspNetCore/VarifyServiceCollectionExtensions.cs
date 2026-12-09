using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Varify.AspNetCore;

/// <summary>Registers Varify with dependency injection.</summary>
public static class VarifyServiceCollectionExtensions
{
    /// <summary>
    /// Registers the <see cref="VarifyClient"/> singleton and the request's <see cref="VarifyVisitor"/> as a scoped
    /// service. Configure <see cref="VarifyOptions"/> here or with <c>Configure&lt;VarifyOptions&gt;</c>, and the cookie
    /// with <c>Configure&lt;VarifyCookieOptions&gt;</c>.
    /// </summary>
    public static IServiceCollection AddVarify(this IServiceCollection services, Action<VarifyOptions>? configure = null)
    {
        var options = services.AddOptions<VarifyOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        services.AddOptions<VarifyCookieOptions>();
        services.AddHttpContextAccessor();
        services.TryAddSingleton(provider => new VarifyClient(
            provider.GetRequiredService<IOptions<VarifyOptions>>().Value,
            logger: provider.GetService<ILogger<VarifyClient>>()));
        services.TryAddScoped(provider =>
            provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.GetVarifyVisitor() ?? VarifyVisitor.Untracked());
        return services;
    }
}
