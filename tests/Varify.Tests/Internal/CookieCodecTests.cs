using Varify.Internal;
using Varify.Tests.Support;

namespace Varify.Tests.Internal;

public sealed class CookieCodecTests
{
    [Fact]
    public void Encode_SortsByExperimentWithZeroForTheOriginal()
    {
        var state = Fixtures.Stored((48812, 48839), (269, 0));

        var value = CookieCodec.Encode(state);

        Assert.Equal(Fixtures.VisitorId + ".269-0_48812-48839", value);
    }

    [Fact]
    public void Decode_ReadsWhatEncodeWrites()
    {
        var value = Fixtures.VisitorId + ".269-0_48812-48839";

        var state = CookieCodec.Decode(value);

        Assert.Equal(Fixtures.VisitorId, state.VisitorId);
        Assert.Equal([new(269, 0), new(48812, 48839)], state.Assignments);
    }

    [Fact]
    public void Decode_ReadsAVisitorWithoutAssignments()
    {
        var value = Fixtures.VisitorId + ".";

        var state = CookieCodec.Decode(value);

        Assert.Equal(Fixtures.VisitorId, state.VisitorId);
        Assert.Empty(state.Assignments);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(Fixtures.VisitorId)]
    [InlineData("3f2a9c1e-5b7d-1e8a-9c21-7d4e5f6a8b90.269-0")]
    [InlineData(Fixtures.VisitorId + ".0-1")]
    [InlineData(Fixtures.VisitorId + ".0269-1")]
    [InlineData(Fixtures.VisitorId + ".269-0_x")]
    [InlineData(Fixtures.VisitorId + ".1234567890123456789-1")]
    [InlineData(Fixtures.VisitorId + ".269-0\n")]
    [InlineData(Fixtures.VisitorId + ".269-٣")]
    public void Decode_TreatsMalformedValuesAsANewVisitor(string? value)
    {
        var state = CookieCodec.Decode(value);

        Assert.Null(state.VisitorId);
    }
}
