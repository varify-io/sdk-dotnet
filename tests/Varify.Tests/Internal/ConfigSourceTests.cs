using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Varify.Internal;
using Varify.Tests.Support;

namespace Varify.Tests.Internal;

public sealed class ConfigSourceTests
{
    private const string OtherConfigJson = /*lang=json*/ """{"experiments":[]}""";

    private static readonly Uri _url = new("https://delivery.varify.io/ss/team.json");

    private readonly FakeTimeProvider _time = new();
    private readonly CollectingLogger _logger = new();

    [Fact]
    public async Task GetAsync_ServesTheConfigFromMemoryWithinTheRefreshInterval()
    {
        var handler = FakeHandler.Responding(Fixtures.ConfigJson);
        var source = Source(handler);
        await source.GetAsync();
        _time.Advance(TimeSpan.FromSeconds(59));

        var config = await source.GetAsync();

        Assert.Equal(2, config.Experiments.Count);
        Assert.Equal(1, handler.Requests);
    }

    [Fact]
    public async Task GetAsync_LetsConcurrentFirstRequestsShareOneLoad()
    {
        var response = new TaskCompletionSource<HttpResponseMessage>();
        var handler = new FakeHandler(_ => response.Task);
        var source = Source(handler);

        var first = source.GetAsync().AsTask();
        var second = source.GetAsync().AsTask();
        response.SetResult(FakeHandler.Response(Fixtures.ConfigJson));
        var configs = await Task.WhenAll(first, second);

        Assert.All(configs, config => Assert.True(config.IsAvailable));
        Assert.Equal(1, handler.Requests);
    }

    [Fact]
    public async Task GetAsync_ServesAStaleConfigImmediatelyAndRefreshesInTheBackground()
    {
        var refreshed = new TaskCompletionSource<HttpResponseMessage>();
        var calls = 0;
        var handler = new FakeHandler(_ => Interlocked.Increment(ref calls) == 1
            ? Task.FromResult(FakeHandler.Response(Fixtures.ConfigJson))
            : refreshed.Task);
        var source = Source(handler);
        await source.GetAsync();
        _time.Advance(TimeSpan.FromSeconds(61));

        var stale = await source.GetAsync();
        refreshed.SetResult(FakeHandler.Response(OtherConfigJson));
        var fresh = await Eventually(source, config => config.Experiments.Count == 0);

        Assert.Equal(2, stale.Experiments.Count);
        Assert.Empty(fresh.Experiments);
        Assert.Equal(2, handler.Requests);
    }

    [Fact]
    public async Task GetAsync_KeepsTheLastGoodConfigWhenARefreshFails()
    {
        var calls = 0;
        var handler = new FakeHandler(_ => Interlocked.Increment(ref calls) == 1
            ? Task.FromResult(FakeHandler.Response(Fixtures.ConfigJson))
            : Task.FromResult(FakeHandler.Response("", HttpStatusCode.InternalServerError)));
        var source = Source(handler);
        await source.GetAsync();
        _time.Advance(TimeSpan.FromSeconds(61));
        await source.GetAsync();
        await EventuallyLogged("Http");

        var config = await source.GetAsync();

        Assert.Equal(2, config.Experiments.Count);
    }

    [Fact]
    public async Task GetAsync_IsUnavailableAndWaitsBeforeRetryingWhenTheFirstLoadFails()
    {
        var handler = FakeHandler.Failing();
        var source = Source(handler);

        var config = await source.GetAsync();
        _time.Advance(TimeSpan.FromSeconds(4));
        await source.GetAsync();
        var requestsWithinTheRetryDelay = handler.Requests;
        _time.Advance(TimeSpan.FromSeconds(1));
        await source.GetAsync();

        Assert.False(config.IsAvailable);
        Assert.Equal(1, requestsWithinTheRetryDelay);
        Assert.Equal(2, handler.Requests);
        Assert.Equal(["Network", "Network"], _logger.Events);
    }

    [Fact]
    public async Task GetAsync_GivesUpOnTheFirstLoadAfterTheTimeout()
    {
        var source = Source(FakeHandler.Hanging());

        var pending = source.GetAsync().AsTask();
        _time.Advance(TimeSpan.FromMilliseconds(300));
        var config = await pending;
        await EventuallyLogged("Timeout");

        Assert.False(config.IsAvailable);
        Assert.Equal(["Timeout"], _logger.Events);
    }

    [Fact(Timeout = 5000)]
    public async Task GetAsync_WaitsNoLongerThanTheTimeoutWhenTheHandlerIgnoresCancellation()
    {
        var source = Source(new FakeHandler(_ => new TaskCompletionSource<HttpResponseMessage>().Task));

        var pending = source.GetAsync().AsTask();
        _time.Advance(TimeSpan.FromMilliseconds(300));
        var config = await pending.WaitAsync(Timeout.InfiniteTimeSpan, TimeProvider.System, TestContext.Current.CancellationToken);

        Assert.False(config.IsAvailable);
    }

    [Fact]
    public async Task GetAsync_LoadsAgainAfterTheLoggerThrew()
    {
        var calls = 0;
        var handler = new FakeHandler(_ => Interlocked.Increment(ref calls) == 1
            ? throw new HttpRequestException("connection refused")
            : Task.FromResult(FakeHandler.Response(Fixtures.ConfigJson)));
        var source = Source(handler, logger: new ThrowingLogger());

        var first = await source.GetAsync();
        _time.Advance(TimeSpan.FromSeconds(5));
        var second = await source.GetAsync();

        Assert.False(first.IsAvailable);
        Assert.True(second.IsAvailable);
    }

    [Fact]
    public async Task GetAsync_NeverRefreshesWhenTheIntervalIsMaxValue()
    {
        var handler = FakeHandler.Responding(Fixtures.ConfigJson);
        var source = Source(handler, refreshInterval: TimeSpan.MaxValue);
        await source.GetAsync();
        _time.Advance(TimeSpan.FromDays(3650));

        var config = await source.GetAsync();

        Assert.True(config.IsAvailable);
        Assert.Equal(1, handler.Requests);
    }

    [Theory]
    [InlineData("<html>", HttpStatusCode.OK, "InvalidConfig")]
    [InlineData("", HttpStatusCode.NotFound, "Http")]
    public async Task GetAsync_ReportsWhyALoadFailed(string body, HttpStatusCode status, string expected)
    {
        var source = Source(FakeHandler.Responding(body, status));

        var config = await source.GetAsync();

        Assert.False(config.IsAvailable);
        Assert.Equal([expected], _logger.Events);
    }

    private ConfigSource Source(FakeHandler handler, TimeSpan? refreshInterval = null, ILogger? logger = null) => new(
        new HttpClient(handler),
        _url,
        TimeSpan.FromMilliseconds(300),
        refreshInterval ?? TimeSpan.FromSeconds(60),
        logger ?? _logger,
        _time);

    private static async Task<Config> Eventually(ConfigSource source, Func<Config, bool> condition)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var config = await source.GetAsync();
            if (condition(config))
            {
                return config;
            }

            await Task.Delay(20);
        }

        throw new TimeoutException("The config never met the condition.");
    }

    private async Task EventuallyLogged(string eventName)
    {
        for (var attempt = 0; attempt < 100 && !_logger.Events.Contains(eventName); attempt++)
        {
            await Task.Delay(20);
        }
    }
}
