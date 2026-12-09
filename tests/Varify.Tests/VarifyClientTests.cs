using Microsoft.Extensions.Time.Testing;
using Varify.Internal;
using Varify.Tests.Support;

namespace Varify.Tests;

public sealed class VarifyClientTests
{
    [Fact]
    public async Task GetVisitorAsync_AssignsANewVisitorAndAsksForTheCookie()
    {
        using var client = Client(FakeHandler.Responding(Fixtures.ConfigJson));

        var visitor = await client.GetVisitorAsync(new VarifyRequest(null, null, Fixtures.Browser));

        Assert.True(visitor.NeedsCookieWrite);
        Assert.Equal(Fixtures.VisitorId + ".269-311_48812-48839", visitor.CookieValue);
        Assert.Equal(Fixtures.VisitorId, visitor.Id);
    }

    [Fact]
    public async Task GetVisitorAsync_KeepsAReturningVisitorWithoutRewritingTheCookie()
    {
        using var client = Client(FakeHandler.Responding(Fixtures.ConfigJson));
        var request = new VarifyRequest(Fixtures.VisitorId + ".269-311_48812-48838", null, Fixtures.Browser);

        var visitor = await client.GetVisitorAsync(request);

        Assert.False(visitor.NeedsCookieWrite);
        Assert.True(visitor.GetAssignment(48812).Is(48838));
    }

    [Fact]
    public async Task GetVisitorAsync_AppliesTheForceParameter()
    {
        using var client = Client(FakeHandler.Responding(Fixtures.ConfigJson));
        var request = new VarifyRequest(Fixtures.VisitorId + ".269-311_48812-48838", "48812-0", Fixtures.Browser);

        var visitor = await client.GetVisitorAsync(request);

        Assert.True(visitor.GetAssignment(48812).IsOriginal);
        Assert.Equal(AssignmentSource.Forced, visitor.GetAssignment(48812).Source);
        Assert.True(visitor.NeedsCookieWrite);
    }

    [Fact]
    public async Task GetVisitorAsync_ShowsBotsTheOriginalWithoutAnIdOrLoadingTheConfig()
    {
        var handler = FakeHandler.Responding(Fixtures.ConfigJson);
        using var client = Client(handler);

        var visitor = await client.GetVisitorAsync(new VarifyRequest(null, null, "Mozilla/5.0 (compatible; Googlebot/2.1)"));

        Assert.True(visitor.GetAssignment(48812).IsOriginal);
        Assert.False(visitor.NeedsCookieWrite);
        Assert.Null(visitor.Id);
        Assert.Equal("", visitor.CookieValue);
        Assert.Equal(0, handler.Requests);
    }

    [Fact]
    public async Task GetVisitorAsync_ShowsTheOriginalAndKeepsTheCookieWhenTheConfigFailsToLoad()
    {
        using var client = Client(FakeHandler.Failing());
        var request = new VarifyRequest(Fixtures.VisitorId + ".48812-48838", null, Fixtures.Browser);

        var visitor = await client.GetVisitorAsync(request);

        Assert.True(visitor.GetAssignment(48812).IsOriginal);
        Assert.False(visitor.NeedsCookieWrite);
        Assert.Equal("", visitor.RenderTrackingSnippet());
    }

    [Fact]
    public async Task GetVisitorAsync_LoadsTheTeamsDeliveryFileByDefault()
    {
        Uri? requested = null;
        var handler = new FakeHandler(_ => Task.FromResult(FakeHandler.Response(Fixtures.ConfigJson)));
        using var client = new VarifyClient(
            new VarifyOptions { TeamId = "aB3" },
            new HttpClient(new RecordingHandler(handler, uri => requested = uri)),
            null,
            new FakeTimeProvider(),
            () => Fixtures.VisitorId);

        await client.GetVisitorAsync(new VarifyRequest(null, null, Fixtures.Browser));

        Assert.Equal(new Uri("https://delivery.varify.io/ss/aB3.json"), requested);
    }

    [Fact]
    public void Constructor_RequiresATeamOrAConfigUrl()
    {
        var options = new VarifyOptions();

        Assert.Throws<ArgumentException>(() => new VarifyClient(options));
    }

    [Fact]
    public void Constructor_RequiresAPositiveTimeout()
    {
        var options = new VarifyOptions { TeamId = "team", Timeout = TimeSpan.Zero };

        Assert.Throws<ArgumentOutOfRangeException>(() => new VarifyClient(options));
    }

    [Fact]
    public void Constructor_RejectsATimeoutLongerThanATimerAccepts()
    {
        var options = new VarifyOptions { TeamId = "team", Timeout = TimeSpan.FromDays(25) };

        Assert.Throws<ArgumentOutOfRangeException>(() => new VarifyClient(options));
    }

    [Fact]
    public async Task NewVisitorIds_AreUuidV4()
    {
        using var client = new VarifyClient(new VarifyOptions { TeamId = "team" }, new HttpClient(FakeHandler.Failing()));
        var request = new VarifyRequest(null, null, Fixtures.Browser);

        var visitor = await client.GetVisitorAsync(request);

        Assert.True(CookieCodec.IsVisitorId(visitor.Id!));
    }

    private static VarifyClient Client(FakeHandler handler) => new(
        new VarifyOptions { TeamId = "team" },
        new HttpClient(handler),
        null,
        new FakeTimeProvider(),
        () => Fixtures.VisitorId);

    private sealed class RecordingHandler(HttpMessageHandler inner, Action<Uri?> record) : DelegatingHandler(inner)
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            record(request.RequestUri);
            return base.SendAsync(request, cancellationToken);
        }
    }
}
