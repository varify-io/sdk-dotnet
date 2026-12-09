using Varify.Internal;

namespace Varify;

/// <summary>
/// One request's visitor and their assignments. Not thread-safe: use it within the request it was created for.
/// </summary>
public sealed class VarifyVisitor
{
    private readonly Evaluation? _evaluation;
    private readonly HashSet<long> _read = [];
    private readonly List<Tracking> _exposures = [];

    internal VarifyVisitor(Evaluation? evaluation)
    {
        _evaluation = evaluation;
    }

    /// <summary>
    /// A visitor without an id who sees the original of every experiment and tracks nothing, for a request the SDK
    /// didn't evaluate. Create one per request, like any visitor.
    /// </summary>
    public static VarifyVisitor Untracked() => new(null);

    /// <summary>
    /// The id Varify buckets this visitor by, e.g. to store next to your own user id. <see langword="null"/> for bots
    /// and <see cref="Untracked"/> visitors.
    /// </summary>
    public string? Id => _evaluation?.State.VisitorId;

    /// <summary>
    /// Whether the assignments changed and <see cref="CookieValue"/> has to be written as the cookie. A response that
    /// writes the cookie must not be stored by a shared cache.
    /// </summary>
    public bool NeedsCookieWrite => _evaluation?.Changed ?? false;

    /// <summary>
    /// Whether <see cref="GetAssignment"/> was called. A response rendered after that depends on the visitor's
    /// assignments and must not be stored by a shared cache.
    /// </summary>
    public bool HasReadAssignments => _read.Count > 0;

    /// <summary>The value for the <c>varify</c> cookie; empty for bots and <see cref="Untracked"/> visitors.</summary>
    public string CookieValue => _evaluation is null ? "" : CookieCodec.Encode(_evaluation.State);

    /// <summary>
    /// The visitor's assignment for an experiment, recorded as an exposure for <see cref="RenderTrackingSnippet"/>.
    /// An unknown experiment returns the original, untracked.
    /// </summary>
    public Assignment GetAssignment(long experimentId)
    {
        var assignment = _evaluation?.GetAssignment(experimentId) ?? Assignment.Fallback(experimentId);
        if (_read.Add(experimentId) && assignment.Tracking is { } tracking)
        {
            _exposures.Add(tracking);
        }

        return assignment;
    }

    /// <summary>
    /// A <c>&lt;script&gt;</c> reporting every experiment read through <see cref="GetAssignment"/> to varify.js, once
    /// each, the first variation read winning. Render it after the experiments, e.g. before <c>&lt;/body&gt;</c>.
    /// Empty when there is nothing to track.
    /// </summary>
    /// <param name="nonce">The Content-Security-Policy nonce for the script element, if the page uses one.</param>
    public string RenderTrackingSnippet(string? nonce = null) => TrackingSnippet.Render(_exposures, nonce);
}
