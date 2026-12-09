using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Varify.Internal;

/// <summary>
/// <c>{uid}.{experimentId}-{variationId}_…</c>, variation <c>0</c> for the original. Byte-identical to varify-sdk-js and
/// varify-sdk-php, so one cookie serves every SDK on a shared domain.
/// </summary>
internal static class CookieCodec
{
    private const string UuidV4 = "[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}";

    private static readonly Regex _visitorId = new("^" + UuidV4 + "\\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex _cookie = new(
        "^(" + UuidV4 + ")\\.(.*)\\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex _entry = new("^([1-9][0-9]{0,17})-([0-9]{1,18})\\z", RegexOptions.CultureInvariant);

    public static string Encode(State state) => state.VisitorId + "." + EncodeAssignments(state);

    public static string EncodeAssignments(State state)
    {
        var builder = new StringBuilder();
        foreach (var entry in state.Assignments)
        {
            if (builder.Length > 0)
            {
                builder.Append('_');
            }

            builder.Append(entry.Key.ToString(CultureInfo.InvariantCulture))
                .Append('-')
                .Append(entry.Value.ToString(CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }

    /// <summary>The cookie is untrusted input: anything malformed is an anonymous state, so the visitor gets a new id.</summary>
    public static State Decode(string? value)
    {
        var cookie = _cookie.Match(value ?? "");
        if (!cookie.Success)
        {
            return State.Anonymous;
        }

        var entries = cookie.Groups[2].Value;
        var assignments = new SortedDictionary<long, long>();
        foreach (var entry in entries.Length == 0 ? [] : entries.Split('_'))
        {
            var match = _entry.Match(entry);
            if (!match.Success)
            {
                return State.Anonymous;
            }

            assignments[long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)] =
                long.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        }

        return new State(cookie.Groups[1].Value, assignments);
    }

    public static bool IsVisitorId(string value) => _visitorId.IsMatch(value);
}
