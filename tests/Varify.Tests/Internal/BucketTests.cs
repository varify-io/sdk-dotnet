using Varify.Internal;
using Varify.Tests.Support;

namespace Varify.Tests.Internal;

public sealed class BucketTests
{
    // Reference values from varify-sdk-js packages/core/test/murmur3.test.ts, plus the UTF-8 key from varify-sdk-php.
    [Theory]
    [InlineData("", 0u, 0u)]
    [InlineData("", 1u, 0x514e28b7u)]
    [InlineData("hello", 0u, 0x248bfa47u)]
    [InlineData("The quick brown fox jumps over the lazy dog", 0u, 0x2e4ff723u)]
    [InlineData("a", 0x9747b28cu, 0x7fa09ea6u)]
    [InlineData("aa", 0x9747b28cu, 0x5d211726u)]
    [InlineData("aaa", 0x9747b28cu, 0x283e0130u)]
    [InlineData("aaaa", 0x9747b28cu, 0x5a97808au)]
    [InlineData("Hello, world!", 0x9747b28cu, 0x24884cbau)]
    [InlineData("269:ümlaut-ü", 1u, 0x02ab2c98u)]
    public void Murmur3_HashesLikeTheOtherSdks(string key, uint seed, uint expected)
    {
        var hash = Bucket.Murmur3(key, seed);

        Assert.Equal(expected, hash);
    }

    // Shared with varify-sdk-php's BucketTest, computed with varify-sdk-js bucket().
    [Theory]
    [InlineData(48812, 56.00723058450967)]
    [InlineData(269, 61.73467603512108)]
    public void Of_BucketsLikeTheOtherSdks(long experimentId, double expected)
    {
        var bucket = Bucket.Of(experimentId, Fixtures.VisitorId);

        Assert.Equal(expected, bucket);
    }
}
