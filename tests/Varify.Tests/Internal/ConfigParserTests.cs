using System.Text;
using Varify.Internal;
using Varify.Tests.Support;

namespace Varify.Tests.Internal;

public sealed class ConfigParserTests
{
    [Fact]
    public void Parse_ReadsTheDeliveryFile()
    {
        var json = Encoding.UTF8.GetBytes(Fixtures.ConfigJson);

        var config = ConfigParser.Parse(json);

        Assert.True(config.IsAvailable);
        Assert.Equal(2, config.Experiments.Count);
        Assert.Equal(48812, config.Experiments[0].Id);
        Assert.True(config.Experiments[0].TrackingEnabled);
        Assert.Equal("green", config.Experiments[0].FindVariation(48839)?.Slug);
        Assert.Equal(50.0, config.Experiments[0].FindVariation(48839)?.TrafficAllocation);
    }

    [Theory]
    [InlineData("<html>")]
    [InlineData(/*lang=json*/ "[]")]
    [InlineData(/*lang=json*/ "{}")]
    [InlineData(/*lang=json*/ """{"experiments":{}}""")]
    [InlineData(/*lang=json*/ """{"experiments":[{"id":"1","slug":"a","tracking_enabled":true,"variations":[]}]}""")]
    [InlineData(/*lang=json*/ """{"experiments":[{"id":0,"slug":"a","tracking_enabled":true,"variations":[]}]}""")]
    [InlineData(/*lang=json*/ """{"experiments":[{"id":1.5,"slug":"a","tracking_enabled":true,"variations":[]}]}""")]
    [InlineData(/*lang=json*/ """{"experiments":[{"id":1,"slug":"\ud800","tracking_enabled":true,"variations":[]}]}""")]
    [InlineData(/*lang=json*/ """{"experiments":[{"id":1,"slug":"a","variations":[]}]}""")]
    [InlineData(/*lang=json*/ """{"experiments":[{"id":1,"slug":"a","tracking_enabled":1,"variations":[]}]}""")]
    [InlineData(/*lang=json*/ """{"experiments":[{"id":1,"slug":"a","tracking_enabled":true,"variations":[{"id":2,"slug":"b","traffic_allocation":"50"}]}]}""")]
    public void Parse_RejectsAnythingElse(string json)
    {
        var bytes = Encoding.UTF8.GetBytes(json);

        Assert.Throws<InvalidConfigException>(() => ConfigParser.Parse(bytes));
    }
}
