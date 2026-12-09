using Microsoft.Extensions.Logging;

namespace Varify.Internal;

internal static partial class Log
{
    [LoggerMessage(1, LogLevel.Warning, "Loading the Varify config from {Url} took longer than {TimeoutMs} ms")]
    public static partial void Timeout(ILogger logger, Uri url, long timeoutMs);

    [LoggerMessage(2, LogLevel.Warning, "Loading the Varify config from {Url} failed")]
    public static partial void Network(ILogger logger, Uri url, Exception exception);

    [LoggerMessage(3, LogLevel.Warning, "Loading the Varify config from {Url} failed with HTTP {StatusCode}")]
    public static partial void Http(ILogger logger, Uri url, int statusCode);

    [LoggerMessage(4, LogLevel.Warning, "The Varify config from {Url} is invalid")]
    public static partial void InvalidConfig(ILogger logger, Uri url, Exception exception);
}
