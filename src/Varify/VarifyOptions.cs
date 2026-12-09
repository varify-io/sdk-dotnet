namespace Varify;

/// <summary>Settings for a <see cref="VarifyClient"/>.</summary>
public sealed class VarifyOptions
{
    /// <summary>
    /// The team's public id (letters and digits), not the numeric <c>iid</c> from the varify.js snippet. Only used to
    /// build the default <see cref="ConfigUrl"/>.
    /// </summary>
    public string TeamId { get; set; } = "";

    /// <summary>
    /// Where the config is loaded from; defaults to <c>https://delivery.varify.io/ss/{TeamId}.json</c>. Point it at your
    /// own mirror of the file: serve it unchanged and keep it fresh.
    /// </summary>
    public Uri? ConfigUrl { get; set; }

    /// <summary>
    /// How long a request waits for the config while none has loaded yet, usually only right after startup. Later
    /// refreshes run in the background and never hold up a request. Positive and at most 24 days.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMilliseconds(300);

    /// <summary>
    /// How old the config may get before the next request triggers a background refresh. Positive;
    /// <see cref="TimeSpan.MaxValue"/> never refreshes.
    /// </summary>
    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromSeconds(60);
}
