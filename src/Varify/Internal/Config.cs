namespace Varify.Internal;

internal sealed class Config
{
    private Config(IReadOnlyList<Experiment> experiments, bool isAvailable)
    {
        Experiments = experiments;
        IsAvailable = isAvailable;
    }

    /// <summary>Loading failed: stored assignments are kept untouched and every experiment shows the original, untracked.</summary>
    public static Config Unavailable { get; } = new([], false);

    public IReadOnlyList<Experiment> Experiments { get; }

    public bool IsAvailable { get; }

    public static Config Of(IReadOnlyList<Experiment> experiments) => new(experiments, true);
}

internal sealed class Experiment(long id, string slug, bool trackingEnabled, IReadOnlyList<Variation> variations)
{
    public long Id { get; } = id;

    public string Slug { get; } = slug;

    public bool TrackingEnabled { get; } = trackingEnabled;

    public IReadOnlyList<Variation> Variations { get; } = variations;

    public Variation? FindVariation(long variationId) => Variations.FirstOrDefault(variation => variation.Id == variationId);
}

internal sealed class Variation(long id, string slug, double trafficAllocation)
{
    public long Id { get; } = id;

    public string Slug { get; } = slug;

    public double TrafficAllocation { get; } = trafficAllocation;
}
