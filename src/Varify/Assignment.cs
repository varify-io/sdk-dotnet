using Varify.Internal;

namespace Varify;

/// <summary>Which variation of an experiment a visitor sees.</summary>
public sealed class Assignment
{
    private Assignment(long experimentId, long variationId, Tracking? tracking, AssignmentSource source)
    {
        ExperimentId = experimentId;
        VariationId = variationId;
        Tracking = tracking;
        Source = source;
    }

    /// <summary>The experiment's id.</summary>
    public long ExperimentId { get; }

    /// <summary>The variation's id, or <c>0</c> for the original.</summary>
    public long VariationId { get; }

    /// <summary>How the variation was chosen.</summary>
    public AssignmentSource Source { get; }

    /// <summary>Whether the visitor sees the original.</summary>
    public bool IsOriginal => VariationId == 0;

    /// <summary><see langword="null"/> when the exposure is not tracked.</summary>
    internal Tracking? Tracking { get; }

    /// <summary>Whether the visitor sees the variation with this id.</summary>
    public bool Is(long variationId) => variationId != 0 && VariationId == variationId;

    internal static Assignment ForVariation(Experiment experiment, Variation variation, AssignmentSource source) => new(
        experiment.Id,
        variation.Id,
        experiment.TrackingEnabled ? new Tracking(experiment.Id, experiment.Slug, variation.Id, variation.Slug) : null,
        source);

    internal static Assignment ForOriginal(Experiment experiment, AssignmentSource source) => new(
        experiment.Id,
        0,
        experiment.TrackingEnabled ? new Tracking(experiment.Id, experiment.Slug, 0, null) : null,
        source);

    internal static Assignment Fallback(long experimentId) => new(experimentId, 0, null, AssignmentSource.Fallback);
}
