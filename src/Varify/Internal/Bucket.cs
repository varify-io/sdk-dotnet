using System.Globalization;
using System.Text;

namespace Varify.Internal;

/// <summary>
/// <c>murmur3("{experimentId}:{visitorId}", seed 1) / 2³² × 100</c>, exactly as varify-sdk-js computes it. Any change
/// moves visitors between variations of running experiments.
/// </summary>
internal static class Bucket
{
    public static double Of(long experimentId, string visitorId)
    {
        var key = experimentId.ToString(CultureInfo.InvariantCulture) + ":" + visitorId;
        return Murmur3(key, 1) / 4294967296d * 100;
    }

    /// <summary>MurmurHash3, x86 32-bit variant, over the UTF-8 bytes of <paramref name="key"/>.</summary>
    public static uint Murmur3(string key, uint seed)
    {
        const uint C1 = 0xcc9e2d51;
        const uint C2 = 0x1b873593;

        var data = Encoding.UTF8.GetBytes(key);
        var blockEnd = data.Length & ~3;
        var h = seed;

        for (var i = 0; i < blockEnd; i += 4)
        {
            var k = (uint)(data[i] | (data[i + 1] << 8) | (data[i + 2] << 16) | (data[i + 3] << 24));
            h ^= RotateLeft(k * C1, 15) * C2;
            h = (RotateLeft(h, 13) * 5) + 0xe6546b64;
        }

        var tail = data.Length & 3;
        if (tail > 0)
        {
            uint k = data[blockEnd];
            if (tail >= 2)
            {
                k ^= (uint)data[blockEnd + 1] << 8;
            }

            if (tail == 3)
            {
                k ^= (uint)data[blockEnd + 2] << 16;
            }

            h ^= RotateLeft(k * C1, 15) * C2;
        }

        h ^= (uint)data.Length;
        h ^= h >> 16;
        h *= 0x85ebca6b;
        h ^= h >> 13;
        h *= 0xc2b2ae35;
        h ^= h >> 16;

        return h;
    }

    private static uint RotateLeft(uint value, int bits) => (value << bits) | (value >> (32 - bits));
}
