namespace Varify;

/// <summary>What the SDK needs from the incoming request. Every value may be missing.</summary>
/// <param name="cookieValue">The value of the <c>varify</c> cookie.</param>
/// <param name="forceParameter">The value of the <c>varify-force</c> query parameter.</param>
/// <param name="userAgent">The <c>User-Agent</c> header.</param>
public sealed class VarifyRequest(string? cookieValue, string? forceParameter, string? userAgent)
{
    /// <summary>The query parameter that forces a variation: <c>?varify-force={experimentId}-{variationId}</c>.</summary>
    public const string ForceParameterName = "varify-force";

    /// <summary>The value of the <c>varify</c> cookie.</summary>
    public string? CookieValue { get; } = cookieValue;

    /// <summary>The value of the <c>varify-force</c> query parameter.</summary>
    public string? ForceParameter { get; } = forceParameter;

    /// <summary>The <c>User-Agent</c> header.</summary>
    public string? UserAgent { get; } = userAgent;
}
