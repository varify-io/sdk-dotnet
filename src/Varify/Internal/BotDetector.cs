using System.Text.RegularExpressions;

namespace Varify.Internal;

/// <summary>Bots get no id and see the original: no assignment for crawlers, and search engines see one stable page.</summary>
internal static class BotDetector
{
    // Same pattern as varify-sdk-js and varify-sdk-php.
    private static readonly Regex _bot = new(
        "bot|crawl|spider|slurp|facebookexternalhit|embedly|quora link preview|outbrain|pinterest|vkshare|"
        + "w3c_validator|whatsapp|lighthouse|headlesschrome|prerender|preview",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool IsBot(string? userAgent) => userAgent is not null && _bot.IsMatch(userAgent);
}
