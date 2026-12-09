namespace Varify.Internal;

/// <summary>A visitor's id and their assignments: experiment id to variation id, <c>0</c> for the original.</summary>
internal sealed class State(string? visitorId, SortedDictionary<long, long> assignments)
{
    public static State Anonymous { get; } = new(null, []);

    /// <summary><see langword="null"/> for a new visitor, a bot or a malformed cookie.</summary>
    public string? VisitorId { get; } = visitorId;

    public SortedDictionary<long, long> Assignments { get; } = assignments;

    public bool SameAs(State other) =>
        VisitorId == other.VisitorId
        && Assignments.Count == other.Assignments.Count
        && Assignments.All(entry => other.Assignments.TryGetValue(entry.Key, out var variationId) && variationId == entry.Value);
}
