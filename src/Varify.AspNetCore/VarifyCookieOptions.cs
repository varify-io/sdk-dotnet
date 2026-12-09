using Microsoft.AspNetCore.Http;

namespace Varify.AspNetCore;

/// <summary>
/// The visitor cookie. It is always <c>HttpOnly</c> with path <c>/</c>, and <c>Secure</c> on HTTPS requests: the
/// other Varify SDKs read the same cookie.
/// </summary>
public sealed class VarifyCookieOptions
{
    /// <summary>The cookie's name. Default <c>varify</c>.</summary>
    public string Name { get; set; } = "varify";

    /// <summary>
    /// <see langword="null"/> for the current host only; <c>.example.com</c> shares assignments across subdomains.
    /// </summary>
    public string? Domain { get; set; }

    /// <summary>How long the cookie lives. Default 400 days, the most browsers accept.</summary>
    public TimeSpan MaxAge { get; set; } = TimeSpan.FromDays(400);

    /// <summary>Default <see cref="SameSiteMode.Lax"/>.</summary>
    public SameSiteMode SameSite { get; set; } = SameSiteMode.Lax;

    /// <summary>
    /// Whether the cookie is written without the visitor's consent when the app's cookie policy asks for it
    /// (<c>CookiePolicyOptions.CheckConsentNeeded</c>). Default <see langword="false"/>: until the visitor consents, no
    /// cookie is written, so every request is a new visitor who may see a different variation.
    /// </summary>
    public bool IsEssential { get; set; }
}
