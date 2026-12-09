using Microsoft.Extensions.Time.Testing;
using Varify.Tests.Support;

namespace Varify.Tests;

public sealed class VarifyVisitorTests
{
    [Fact]
    public async Task RenderTrackingSnippet_TracksEachReadExperimentOnceWithTrackingEnabledOnly()
    {
        var visitor = await Visitor(Fixtures.VisitorId + ".269-311_48812-48838");
        visitor.GetAssignment(48812);
        visitor.GetAssignment(48812);
        visitor.GetAssignment(269);

        var snippet = visitor.RenderTrackingSnippet();

        Assert.Single(snippet.Split(["\"experiment\":{\"id\":48812"], StringSplitOptions.None).Skip(1));
        Assert.DoesNotContain("\"id\":269", snippet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HasReadAssignments_TurnsTrueWithTheFirstRead()
    {
        var visitor = await Visitor(Fixtures.VisitorId + ".269-311_48812-48838");
        var before = visitor.HasReadAssignments;

        visitor.GetAssignment(424242);

        Assert.False(before);
        Assert.True(visitor.HasReadAssignments);
    }

    [Fact]
    public void Untracked_SeesTheOriginalAndTracksNothing()
    {
        var visitor = VarifyVisitor.Untracked();

        var assignment = visitor.GetAssignment(48812);

        Assert.True(assignment.IsOriginal);
        Assert.Null(visitor.Id);
        Assert.False(visitor.NeedsCookieWrite);
        Assert.Equal("", visitor.RenderTrackingSnippet());
    }

    [Fact]
    public async Task RenderTrackingSnippet_RendersNothingBeforeAnExperimentIsRead()
    {
        var visitor = await Visitor(Fixtures.VisitorId + ".269-311_48812-48838");

        var snippet = visitor.RenderTrackingSnippet();

        Assert.Equal("", snippet);
    }

    [Fact]
    public async Task GetAssignment_ReturnsTheOriginalUntrackedForAnUnknownExperiment()
    {
        var visitor = await Visitor(Fixtures.VisitorId + ".269-311_48812-48838");

        var assignment = visitor.GetAssignment(424242);

        Assert.True(assignment.IsOriginal);
        Assert.Equal(AssignmentSource.Fallback, assignment.Source);
        Assert.Equal("", visitor.RenderTrackingSnippet());
    }

    private static async Task<VarifyVisitor> Visitor(string cookieValue)
    {
        using var client = new VarifyClient(
            new VarifyOptions { TeamId = "team" },
            new HttpClient(FakeHandler.Responding(Fixtures.ConfigJson)),
            null,
            new FakeTimeProvider(),
            () => Fixtures.VisitorId);

        return await client.GetVisitorAsync(new VarifyRequest(cookieValue, null, Fixtures.Browser));
    }
}
