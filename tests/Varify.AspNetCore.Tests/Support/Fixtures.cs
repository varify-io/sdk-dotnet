using System.Net;
using System.Text;

namespace Varify.AspNetCore.Tests.Support;

internal static class Fixtures
{
    public const string VisitorId = "3f2a9c1e-5b7d-4e8a-9c21-7d4e5f6a8b90";

    /// <summary>The cookie of <see cref="VisitorId"/> with the assignments <see cref="ConfigJson"/> gives them.</summary>
    public const string ReturningCookie = VisitorId + ".269-311_48812-48839";

    public const string Browser = "Mozilla/5.0 (Macintosh) AppleWebKit/537.36 Chrome/131.0.0.0 Safari/537.36";

    /// <summary>
    /// Experiment 48812 splits 50/50 between 48838 and 48839; <see cref="VisitorId"/> buckets into 48839.
    /// Experiment 269 has tracking disabled and one variation at 100.
    /// </summary>
    public const string ConfigJson = /*lang=json*/ """
        {"experiments":[
          {"id":48812,"slug":"checkout-button","tracking_enabled":true,"variations":[
            {"id":48838,"slug":"blue","traffic_allocation":50},
            {"id":48839,"slug":"green","traffic_allocation":50}
          ]},
          {"id":269,"slug":"hero","tracking_enabled":false,"variations":[
            {"id":311,"slug":"new-hero","traffic_allocation":100}
          ]}
        ]}
        """;

    public static VarifyClient Client() => new(
        new VarifyOptions { TeamId = "team" },
        new HttpClient(new ConfigHandler()));

    private sealed class ConfigHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(ConfigJson, Encoding.UTF8, "application/json"),
            });
    }
}
