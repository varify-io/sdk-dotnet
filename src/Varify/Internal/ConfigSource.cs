using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;

namespace Varify.Internal;

/// <summary>
/// Keeps the last good config in memory. A request waits only while no config has loaded yet; once one has, a stale
/// config is served immediately while a single background load replaces it.
/// </summary>
internal sealed class ConfigSource(
    HttpClient httpClient,
    Uri url,
    TimeSpan timeout,
    TimeSpan refreshInterval,
    ILogger logger,
    TimeProvider timeProvider)
{
    // Nobody waits for a background load, so it may take longer than a request would.
    private static readonly TimeSpan _backgroundTimeout = TimeSpan.FromSeconds(10);

    // Keeps an unreachable config URL from being requested by every page view.
    private static readonly TimeSpan _retryDelay = TimeSpan.FromSeconds(5);

#if NET
    private readonly Lock _lock = new();
#else
    private readonly object _lock = new();
#endif
    private Config _config = Config.Unavailable;
    private bool _hasLoaded;
    private DateTimeOffset _nextLoadAt = DateTimeOffset.MinValue;
    private Task? _loading;

    public ValueTask<Config> GetAsync()
    {
        Task loading;
        lock (_lock)
        {
            if (_loading is null && timeProvider.GetUtcNow() >= _nextLoadAt)
            {
                var loadTimeout = _hasLoaded ? _backgroundTimeout : timeout;
                // Started here, not inside the load: under thread-pool starvation Task.Run can begin late.
#if NET
                var cancellation = new CancellationTokenSource(loadTimeout, timeProvider);
#else
                var cancellation = timeProvider.CreateCancellationTokenSource(loadTimeout);
#endif
                // Task.Run: the load must neither finish inside this lock nor capture the caller's synchronization context.
                _loading = Task.Run(() => LoadAsync(loadTimeout, cancellation));
            }

            if (_hasLoaded || _loading is null)
            {
                return new ValueTask<Config>(_config);
            }

            loading = _loading;
        }

        return WaitAsync(loading);
    }

    private async ValueTask<Config> WaitAsync(Task loading)
    {
        try
        {
            // The load's own cancellation only bounds the wait if the HTTP handler honours it.
            await loading.WaitAsync(timeout, timeProvider).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
        }

        lock (_lock)
        {
            return _config;
        }
    }

    private async Task LoadAsync(TimeSpan loadTimeout, CancellationTokenSource cancellation)
    {
        Config? config = null;
        try
        {
            config = await FetchAsync(loadTimeout, cancellation).ConfigureAwait(false);
        }
        // Only a throwing logger gets here. A load must always finish, or no later request would start one.
        catch (Exception)
        {
        }
        finally
        {
            cancellation.Dispose();
        }

        lock (_lock)
        {
            var now = timeProvider.GetUtcNow();
            if (config is null)
            {
                _nextLoadAt = Later(now, _retryDelay < refreshInterval ? _retryDelay : refreshInterval);
            }
            else
            {
                _config = config;
                _hasLoaded = true;
                _nextLoadAt = Later(now, refreshInterval);
            }

            _loading = null;
        }
    }

    // TimeSpan.MaxValue is how an app says "never refresh"; plain addition would overflow.
    private static DateTimeOffset Later(DateTimeOffset now, TimeSpan delay) =>
        delay < DateTimeOffset.MaxValue - now ? now + delay : DateTimeOffset.MaxValue;

    private async Task<Config?> FetchAsync(TimeSpan loadTimeout, CancellationTokenSource cancellation)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            using var response = await httpClient
                .SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellation.Token)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                Log.Http(logger, url, (int)response.StatusCode);
                return null;
            }

#if NET
            var body = await response.Content.ReadAsByteArrayAsync(cancellation.Token).ConfigureAwait(false);
#else
            var body = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
#endif
            return ConfigParser.Parse(body);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Log.Timeout(logger, url, (long)loadTimeout.TotalMilliseconds);
        }
        catch (InvalidConfigException exception)
        {
            Log.InvalidConfig(logger, url, exception);
        }
        // The SDK never breaks a page: whatever the HTTP stack throws ends in "no config".
        catch (Exception exception)
        {
            Log.Network(logger, url, exception);
        }

        return null;
    }
}
