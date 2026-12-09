namespace Varify.Internal;

/// <summary>An exposure as <c>window.varify.trackServerSide</c> expects it; the original has no variation name.</summary>
internal sealed class Tracking(long experimentId, string experimentName, long variationId, string? variationName)
{
    public long ExperimentId { get; } = experimentId;

    public string ExperimentName { get; } = experimentName;

    /// <summary><c>0</c> for the original.</summary>
    public long VariationId { get; } = variationId;

    public string? VariationName { get; } = variationName;
}
