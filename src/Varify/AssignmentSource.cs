namespace Varify;

/// <summary>How a visitor's variation was chosen, for debugging.</summary>
public enum AssignmentSource
{
    /// <summary>Forced with the <c>varify-force</c> query parameter.</summary>
    Forced,

    /// <summary>Kept from the visitor's cookie.</summary>
    Stored,

    /// <summary>Bucketed by the visitor's id.</summary>
    Hash,

    /// <summary>The untracked original: an unknown experiment, a failed config load, or a visitor without an id.</summary>
    Fallback,
}
