using Varify.Internal;
using Varify.Tests.Support;

namespace Varify.Tests.Internal;

public sealed class EvaluatorTests
{
    [Fact]
    public void Evaluate_BucketsANewVisitorAndAsksToPersist()
    {
        var stored = State.Anonymous;

        var evaluation = Evaluate(Fixtures.Config(), stored, ForcedVariation.None);

        Assert.True(evaluation.Changed);
        Assert.Equal(Fixtures.VisitorId, evaluation.State.VisitorId);
        Assert.Equal([new(269, 311), new(48812, 48839)], evaluation.State.Assignments);
        Assert.Equal(AssignmentSource.Hash, evaluation.GetAssignment(48812).Source);
    }

    [Fact]
    public void Evaluate_KeepsStoredAssignmentsWithoutAskingToPersist()
    {
        var stored = Fixtures.Stored((48812, 48838), (269, 311));

        var evaluation = Evaluate(Fixtures.Config(), stored, ForcedVariation.None);

        Assert.False(evaluation.Changed);
        Assert.True(evaluation.GetAssignment(48812).Is(48838));
        Assert.Equal(AssignmentSource.Stored, evaluation.GetAssignment(48812).Source);
    }

    [Fact]
    public void Evaluate_KeepsAStoredOriginal()
    {
        var stored = Fixtures.Stored((48812, 0), (269, 311));

        var evaluation = Evaluate(Fixtures.Config(), stored, ForcedVariation.None);

        Assert.True(evaluation.GetAssignment(48812).IsOriginal);
        Assert.Equal(AssignmentSource.Stored, evaluation.GetAssignment(48812).Source);
    }

    [Fact]
    public void Evaluate_RebucketsWhenTheStoredVariationNoLongerExists()
    {
        var stored = Fixtures.Stored((48812, 99999), (269, 311));

        var evaluation = Evaluate(Fixtures.Config(), stored, ForcedVariation.None);

        Assert.True(evaluation.Changed);
        Assert.True(evaluation.GetAssignment(48812).Is(48839));
        Assert.Equal(AssignmentSource.Hash, evaluation.GetAssignment(48812).Source);
    }

    [Fact]
    public void Evaluate_AForcedVariationWinsOverTheStoredOne()
    {
        var stored = Fixtures.Stored((48812, 48839), (269, 311));

        var evaluation = Evaluate(Fixtures.Config(), stored, ForcedVariation.Parse("48812-48838"));

        Assert.True(evaluation.GetAssignment(48812).Is(48838));
        Assert.Equal(AssignmentSource.Forced, evaluation.GetAssignment(48812).Source);
        Assert.True(evaluation.Changed);
    }

    [Fact]
    public void Evaluate_ForcingVariationZeroShowsTheOriginal()
    {
        var stored = Fixtures.Stored((48812, 48839), (269, 311));

        var evaluation = Evaluate(Fixtures.Config(), stored, ForcedVariation.Parse("48812-0"));

        Assert.True(evaluation.GetAssignment(48812).IsOriginal);
        Assert.Equal(AssignmentSource.Forced, evaluation.GetAssignment(48812).Source);
    }

    [Fact]
    public void Evaluate_IgnoresAForcedVariationTheExperimentDoesNotHave()
    {
        var stored = Fixtures.Stored((48812, 48839), (269, 311));

        var evaluation = Evaluate(Fixtures.Config(), stored, ForcedVariation.Parse("48812-12345"));

        Assert.True(evaluation.GetAssignment(48812).Is(48839));
        Assert.Equal(AssignmentSource.Stored, evaluation.GetAssignment(48812).Source);
    }

    [Fact]
    public void Evaluate_DropsEndedExperimentsFromTheState()
    {
        var stored = Fixtures.Stored((48812, 48838), (269, 311), (777, 1));

        var evaluation = Evaluate(Fixtures.Config(), stored, ForcedVariation.None);

        Assert.True(evaluation.Changed);
        Assert.Equal([new(269, 311), new(48812, 48838)], evaluation.State.Assignments);
    }

    [Fact]
    public void Evaluate_KeepsStoredAssignmentsUntouchedWhenTheConfigIsUnavailable()
    {
        var stored = Fixtures.Stored((48812, 48838), (777, 1));

        var evaluation = Evaluate(Config.Unavailable, stored, ForcedVariation.None);

        Assert.False(evaluation.Changed);
        Assert.Equal([new(777, 1), new(48812, 48838)], evaluation.State.Assignments);
        Assert.Equal(AssignmentSource.Fallback, evaluation.GetAssignment(48812).Source);
    }

    [Fact]
    public void Evaluate_GivesANewVisitorAnIdEvenWhenTheConfigIsUnavailable()
    {
        var stored = State.Anonymous;

        var evaluation = Evaluate(Config.Unavailable, stored, ForcedVariation.None);

        Assert.True(evaluation.Changed);
        Assert.Equal(Fixtures.VisitorId, evaluation.State.VisitorId);
        Assert.Empty(evaluation.State.Assignments);
    }

    private static Evaluation Evaluate(Config config, State stored, ForcedVariation force) =>
        Evaluator.Evaluate(config, stored, force, () => Fixtures.VisitorId);
}
