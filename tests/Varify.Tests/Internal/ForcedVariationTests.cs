using Varify.Internal;

namespace Varify.Tests.Internal;

public sealed class ForcedVariationTests
{
    [Fact]
    public void Parse_ReadsExperimentAndVariation()
    {
        var force = ForcedVariation.Parse("48812-48838");

        Assert.Equal(48812, force.ExperimentId);
        Assert.Equal(48838, force.VariationId);
        Assert.False(force.ForcesOriginal);
    }

    [Fact]
    public void Parse_VariationZeroForcesTheOriginal()
    {
        var force = ForcedVariation.Parse("48812-0");

        Assert.True(force.ForcesOriginal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("48812")]
    [InlineData("abc-def")]
    [InlineData("48812-48838,269-311")]
    public void Parse_ForcesNothingForAnythingElse(string? value)
    {
        var force = ForcedVariation.Parse(value);

        Assert.Equal(0, force.ExperimentId);
    }
}
