using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Varify.AspNetCore.Tests.Support;

namespace Varify.AspNetCore.Tests;

public sealed class VarifyMiddlewareTests : IAsyncDisposable
{
    private WebApplication? _app;

    [Fact]
    public async Task UseVarify_WritesTheCookieForANewVisitor()
    {
        var client = await Start();

        var response = await client.SendAsync(Get("/"), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        var visitorId = body.Split('|')[0];
        Assert.StartsWith($"varify={visitorId}.269-311_48812-", cookie, StringComparison.Ordinal);
        Assert.Contains("max-age=34560000", cookie, StringComparison.Ordinal);
        Assert.Contains("path=/", cookie, StringComparison.Ordinal);
        Assert.Contains("samesite=lax", cookie, StringComparison.Ordinal);
        Assert.Contains("httponly", cookie, StringComparison.Ordinal);
        Assert.DoesNotContain("secure", cookie, StringComparison.Ordinal);
        Assert.DoesNotContain("domain", cookie, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UseVarify_KeepsAResponseThatWritesTheCookieOutOfSharedCaches()
    {
        var client = await Start();

        var response = await client.SendAsync(Get("/cacheable"), TestContext.Current.CancellationToken);

        var cacheControl = response.Headers.CacheControl!;
        Assert.True(cacheControl.Private);
        Assert.True(cacheControl.NoStore);
        Assert.False(cacheControl.Public);
        Assert.Equal(TimeSpan.Zero, cacheControl.MaxAge);
    }

    [Fact]
    public async Task UseVarify_WritesNothingForAReturningVisitorWhoseAssignmentsDidNotChange()
    {
        var client = await Start();

        var response = await client.SendAsync(Get("/", Fixtures.ReturningCookie), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal($"{Fixtures.VisitorId}|48839|True", body);
    }

    [Fact]
    public async Task UseVarify_KeepsAPageThatReadAnAssignmentOutOfSharedCaches()
    {
        var client = await Start();

        var response = await client.SendAsync(Get("/cacheable", Fixtures.ReturningCookie), TestContext.Current.CancellationToken);

        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.False(response.Headers.CacheControl.Public);
    }

    [Fact]
    public async Task UseVarify_LeavesTheCachingOfAPageWithoutExperimentsToTheApp()
    {
        var client = await Start();

        var response = await client.SendAsync(Get("/static", Fixtures.ReturningCookie), TestContext.Current.CancellationToken);

        Assert.Equal("public, max-age=60", response.Headers.CacheControl?.ToString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UseVarify_KeepsOneVisitorAndItsCookieThroughAnExceptionHandler(bool handlerFirst)
    {
        var client = await Start(pipeline: app =>
        {
            if (handlerFirst)
            {
                app.UseExceptionHandler("/");
                app.UseVarify();
            }
            else
            {
                app.UseVarify();
                app.UseExceptionHandler("/");
            }
        });

        var response = await client.SendAsync(Get("/throw"), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith($"varify={body.Split('|')[0]}.", cookie, StringComparison.Ordinal);
        Assert.EndsWith("|True", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UseVarify_WritesTheCookieOnceWhenAStatusCodePageRunsThePipelineAgain()
    {
        var client = await Start(pipeline: app =>
        {
            app.UseStatusCodePagesWithReExecute("/");
            app.UseVarify();
        });

        var response = await client.SendAsync(Get("/missing"), TestContext.Current.CancellationToken);

        Assert.Single(response.Headers.GetValues("Set-Cookie"));
    }

    [Fact]
    public async Task UseVarify_ForcesTheVariationFromTheQuery()
    {
        var client = await Start();

        var response = await client.SendAsync(
            Get("/?varify-force=48812-48838", Fixtures.ReturningCookie), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal($"{Fixtures.VisitorId}|48838|True", body);
    }

    [Fact]
    public async Task UseVarify_GivesBotsTheOriginalWithoutACookie()
    {
        var client = await Start();
        var request = Get("/");
        request.Headers.UserAgent.Clear();
        request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (compatible; Googlebot/2.1)");

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal("|0|True", body);
    }

    [Fact]
    public async Task UseVarify_MarksTheCookieSecureOnHttps()
    {
        var client = await Start(https: true);

        var response = await client.SendAsync(Get("/"), TestContext.Current.CancellationToken);

        Assert.Contains("secure", Assert.Single(response.Headers.GetValues("Set-Cookie")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UseVarify_UsesTheConfiguredCookieNameAndDomain()
    {
        var client = await Start(services: services => services.Configure<VarifyCookieOptions>(cookie =>
        {
            cookie.Name = "ab";
            cookie.Domain = ".example.com";
        }));

        var returning = await client.SendAsync(Get("/", Fixtures.ReturningCookie, "ab"), TestContext.Current.CancellationToken);
        var fresh = await client.SendAsync(Get("/"), TestContext.Current.CancellationToken);

        Assert.False(returning.Headers.Contains("Set-Cookie"));
        var cookie = Assert.Single(fresh.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("ab=", cookie, StringComparison.Ordinal);
        Assert.Contains("domain=.example.com", cookie, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    public async Task UseVarify_WritesTheCookieOnlyWithConsentUnlessItIsEssential(
        bool isEssential,
        bool consented,
        bool written)
    {
        var client = await Start(
            services: services =>
            {
                services.Configure<CookiePolicyOptions>(policy => policy.CheckConsentNeeded = _ => true);
                services.Configure<VarifyCookieOptions>(cookie => cookie.IsEssential = isEssential);
            },
            pipeline: app =>
            {
                app.UseCookiePolicy();
                app.UseVarify();
            });
        var request = Get("/");
        if (consented)
        {
            request.Headers.Add("Cookie", ".AspNet.Consent=yes");
        }

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        var cookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values : [];
        Assert.Equal(written, cookies.Any(cookie => cookie.StartsWith("varify=", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task GetVarifyVisitor_ReturnsAnUntrackedVisitorOutsideTheMiddleware()
    {
        var client = await Start(pipeline: app =>
            app.UseWhen(context => context.Request.Path.StartsWithSegments("/varify"), branch => branch.UseVarify()));

        var response = await client.SendAsync(Get("/", Fixtures.ReturningCookie), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal("|0|True", body);
    }

    [Fact]
    public async Task UseVarify_RequiresAddVarify()
    {
        await using var app = WebApplication.CreateSlimBuilder().Build();

        Assert.Throws<InvalidOperationException>(app.UseVarify);
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    // Each endpoint answers "{visitor id}|{variation of 48812}|{whether injection and HttpContext agree}".
    private async Task<HttpClient> Start(
        bool https = false,
        Action<IServiceCollection>? services = null,
        Action<WebApplication>? pipeline = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(Fixtures.Client());
        builder.Services.AddVarify();
        services?.Invoke(builder.Services);

        _app = builder.Build();
        if (pipeline is null)
        {
            _app.UseVarify();
        }
        else
        {
            pipeline(_app);
        }

        _app.MapGet("/", Describe);
        _app.MapGet("/cacheable", (HttpContext context, VarifyVisitor visitor) =>
        {
            context.Response.Headers.CacheControl = "public, max-age=60";
            return Describe(context, visitor);
        });
        _app.MapGet("/static", (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "public, max-age=60";
            return "static";
        });
        // Reads the injected visitor before throwing, so the error page must see the same one.
        _app.MapGet("/throw", string (VarifyVisitor visitor) =>
            throw new InvalidOperationException(visitor.GetAssignment(48812).ToString()));
        await _app.StartAsync(TestContext.Current.CancellationToken);

        var server = _app.GetTestServer();
        if (https)
        {
            server.BaseAddress = new Uri("https://localhost/");
        }

        return server.CreateClient();
    }

    private static string Describe(HttpContext context, VarifyVisitor visitor) =>
        $"{visitor.Id}|{visitor.GetAssignment(48812).VariationId}|{ReferenceEquals(visitor, context.GetVarifyVisitor())}";

    private static HttpRequestMessage Get(string path, string? cookie = null, string cookieName = "varify")
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation("User-Agent", Fixtures.Browser);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", $"{cookieName}={cookie}");
        }

        return request;
    }
}
