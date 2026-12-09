using Varify.Internal;
using Varify.Tests.Support;

namespace Varify.Tests.Internal;

public sealed class BotDetectorTests
{
    [Theory]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)", true)]
    [InlineData("Mozilla/5.0 (Linux; Android 11) Chrome-Lighthouse", true)]
    [InlineData("Mozilla/5.0 HeadlessChrome/120.0.0.0", true)]
    [InlineData(Fixtures.Browser, false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsBot_RecognisesBots(string? userAgent, bool expected)
    {
        var isBot = BotDetector.IsBot(userAgent);

        Assert.Equal(expected, isBot);
    }
}
