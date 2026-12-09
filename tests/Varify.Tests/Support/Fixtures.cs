using System.Text;
using Varify.Internal;

namespace Varify.Tests.Support;

internal static class Fixtures
{
    public const string VisitorId = "3f2a9c1e-5b7d-4e8a-9c21-7d4e5f6a8b90";

    public const string Browser = "Mozilla/5.0 (Macintosh) AppleWebKit/537.36 Chrome/131.0.0.0 Safari/537.36";

    /// <summary>
    /// Experiment 48812 splits 50/50 between 48838 and 48839; <see cref="VisitorId"/> buckets at 56.007, so into 48839.
    /// Experiment 269 has tracking disabled and one variation at 100.
    /// </summary>
    public const string ConfigJson = /*lang=json*/ """
        {"experiments":[
          {"id":48812,"slug":"checkout-button","tracking_enabled":true,"variations":[
            {"id":48838,"slug":"blue","traffic_allocation":50},
            {"id":48839,"slug":"green","traffic_allocation":50}
          ]},
          {"id":269,"slug":"hero</script>","tracking_enabled":false,"variations":[
            {"id":311,"slug":"new-hero","traffic_allocation":100}
          ]}
        ]}
        """;

    public static Config Config() => ConfigParser.Parse(Encoding.UTF8.GetBytes(ConfigJson));

    public static State Stored(params (long ExperimentId, long VariationId)[] assignments)
    {
        var state = new SortedDictionary<long, long>();
        foreach (var (experimentId, variationId) in assignments)
        {
            state[experimentId] = variationId;
        }

        return new State(VisitorId, state);
    }
}
