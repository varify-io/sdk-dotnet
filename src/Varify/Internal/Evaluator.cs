namespace Varify.Internal;

internal static class Evaluator
{
    /// <summary>
    /// Assigns every experiment in the config: forced, then stored, then bucketed. Without a config the stored
    /// assignments are kept untouched, so a transient error never loses stickiness.
    /// </summary>
    public static Evaluation Evaluate(Config config, State stored, ForcedVariation force, Func<string> newVisitorId)
    {
        var isNew = stored.VisitorId is null;
        var visitorId = stored.VisitorId ?? newVisitorId();

        if (!config.IsAvailable)
        {
            return new Evaluation(new State(visitorId, stored.Assignments), isNew, []);
        }

        var assignments = new Dictionary<long, Assignment>();
        var stateAssignments = new SortedDictionary<long, long>();
        foreach (var experiment in config.Experiments)
        {
            var assignment = Resolve(experiment, visitorId, stored, force);
            assignments[experiment.Id] = assignment;
            stateAssignments[experiment.Id] = assignment.VariationId;
        }

        var next = new State(visitorId, stateAssignments);
        return new Evaluation(next, !stored.SameAs(next), assignments);
    }

    private static Assignment Resolve(Experiment experiment, string visitorId, State stored, ForcedVariation force)
    {
        if (force.ExperimentId == experiment.Id)
        {
            if (force.ForcesOriginal)
            {
                return Assignment.ForOriginal(experiment, AssignmentSource.Forced);
            }

            if (experiment.FindVariation(force.VariationId) is { } forced)
            {
                return Assignment.ForVariation(experiment, forced, AssignmentSource.Forced);
            }
        }

        if (stored.Assignments.TryGetValue(experiment.Id, out var storedId))
        {
            if (storedId == 0)
            {
                return Assignment.ForOriginal(experiment, AssignmentSource.Stored);
            }

            if (experiment.FindVariation(storedId) is { } kept)
            {
                return Assignment.ForVariation(experiment, kept, AssignmentSource.Stored);
            }
        }

        var remaining = Bucket.Of(experiment.Id, visitorId);
        foreach (var variation in experiment.Variations)
        {
            if (remaining < variation.TrafficAllocation)
            {
                return Assignment.ForVariation(experiment, variation, AssignmentSource.Hash);
            }

            remaining -= variation.TrafficAllocation;
        }

        return Assignment.ForOriginal(experiment, AssignmentSource.Hash);
    }
}
