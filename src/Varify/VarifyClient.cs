using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Varify.Internal;

namespace Varify;

/// <summary>
/// Loads a team's experiments and assigns visitors. Create one per application and share it: it is thread-safe and
/// keeps the config in memory, refreshing it in the background.
/// </summary>
public sealed class VarifyClient : IDisposable
{
    private readonly ConfigSource _configSource;
    private readonly HttpClient? _ownedHttpClient;
    private readonly Func<string> _newVisitorId;

    /// <param name="options">The team and how to load its config.</param>
    /// <param name="httpClient">Loads the config; a client of its own when omitted.</param>
    /// <param name="logger">Receives failed config loads, which never throw.</param>
    /// <exception cref="ArgumentException">Neither <see cref="VarifyOptions.TeamId"/> nor <see cref="VarifyOptions.ConfigUrl"/> is set.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A timeout or interval is not positive.</exception>
    public VarifyClient(VarifyOptions options, HttpClient? httpClient = null, ILogger<VarifyClient>? logger = null)
        : this(options, httpClient, logger, TimeProvider.System, NewVisitorId)
    {
    }

    internal VarifyClient(
        VarifyOptions options,
        HttpClient? httpClient,
        ILogger? logger,
        TimeProvider timeProvider,
        Func<string> newVisitorId)
    {
        Argument.NotNull(options, nameof(options));
        if (options.ConfigUrl is null && string.IsNullOrWhiteSpace(options.TeamId))
        {
            throw new ArgumentException("Set VarifyOptions.TeamId, or VarifyOptions.ConfigUrl for a mirror.", nameof(options));
        }

        if (options.Timeout <= TimeSpan.Zero || options.RefreshInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "VarifyOptions.Timeout and RefreshInterval must be positive.");
        }

        // The longest delay a timer accepts on .NET Framework.
        if (options.Timeout > TimeSpan.FromMilliseconds(int.MaxValue))
        {
            throw new ArgumentOutOfRangeException(nameof(options), "VarifyOptions.Timeout must be at most 24 days.");
        }

        if (httpClient is null)
        {
            _ownedHttpClient = CreateHttpClient();
            httpClient = _ownedHttpClient;
        }

        var url = options.ConfigUrl ?? new Uri("https://delivery.varify.io/ss/" + Uri.EscapeDataString(options.TeamId) + ".json");
        _configSource = new ConfigSource(
            httpClient,
            url,
            options.Timeout,
            options.RefreshInterval,
            logger ?? NullLogger.Instance,
            timeProvider);
        _newVisitorId = newVisitorId;
    }

    /// <summary>
    /// Evaluates every experiment for the visitor making this request. Call it once per request, before rendering.
    /// Never throws: without a config every experiment shows the original and nothing is tracked, while the stored
    /// assignments are kept. Bots get no id and see the original.
    /// </summary>
    public async ValueTask<VarifyVisitor> GetVisitorAsync(VarifyRequest request)
    {
        Argument.NotNull(request, nameof(request));
        if (BotDetector.IsBot(request.UserAgent))
        {
            return VarifyVisitor.Untracked();
        }

        var config = await _configSource.GetAsync().ConfigureAwait(false);
        var evaluation = Evaluator.Evaluate(
            config,
            CookieCodec.Decode(request.CookieValue),
            ForcedVariation.Parse(request.ForceParameter),
            _newVisitorId);

        return new VarifyVisitor(evaluation);
    }

    /// <summary>Disposes the HTTP client the client created itself; one passed in stays open.</summary>
    public void Dispose() => _ownedHttpClient?.Dispose();

    // Guid.NewGuid() is a random UUIDv4, formatted lowercase.
    private static string NewVisitorId() => Guid.NewGuid().ToString("D");

    private static HttpClient CreateHttpClient()
    {
#if NET
        // A long-lived client has to re-resolve DNS now and then.
        return new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) });
#else
        return new HttpClient();
#endif
    }
}
