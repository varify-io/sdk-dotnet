namespace Varify.Internal;

internal sealed class Evaluation(State state, bool changed, Dictionary<long, Assignment> assignments)
{
    public State State { get; } = state;

    /// <summary>Whether <see cref="State"/> differs from the stored state and has to be persisted.</summary>
    public bool Changed { get; } = changed;

    public Assignment GetAssignment(long experimentId) =>
        assignments.TryGetValue(experimentId, out var assignment) ? assignment : Assignment.Fallback(experimentId);
}
