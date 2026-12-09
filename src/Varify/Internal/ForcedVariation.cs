using System.Globalization;
using System.Text.RegularExpressions;

namespace Varify.Internal;

/// <summary>The <c>varify-force</c> query parameter: <c>{experimentId}-{variationId}</c>, variation <c>0</c> for the original.</summary>
internal sealed class ForcedVariation(long experimentId, long variationId)
{
    private static readonly Regex _value = new("^([0-9]{1,18})-([0-9]{1,18})\\z", RegexOptions.CultureInvariant);

    public static ForcedVariation None { get; } = new(0, 0);

    public long ExperimentId { get; } = experimentId;

    public long VariationId { get; } = variationId;

    public bool ForcesOriginal => VariationId == 0;

    /// <summary>Parses the value as varify.js does; anything else forces nothing.</summary>
    public static ForcedVariation Parse(string? value)
    {
        var match = _value.Match(value ?? "");
        if (!match.Success)
        {
            return None;
        }

        return new ForcedVariation(
            long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
            long.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
    }
}
