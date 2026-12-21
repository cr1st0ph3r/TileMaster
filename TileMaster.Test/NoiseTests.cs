using TileMaster.Util.Noise;
using Xunit;

namespace TileMaster.Test
{
    public class NoiseTests
    {
        [Theory]
        [InlineData(5)]
        [InlineData(4321)]
        [InlineData(73210455)]
        [InlineData(99999999)]
        public void PerlinNoise1D_IsSmooth_ForAnySeed(int seed)
        {
            const float Step = 0.02f; // one tile of the rolling hills
            int changes = 0;
            float previous = Noise.PerlinNoise1D(0, seed, 4);
            for (int x = 1; x < 1500; x++)
            {
                float value = Noise.PerlinNoise1D(x * Step, seed, 4);
                Assert.True(Math.Abs(value - previous) < 0.2f, $"jump of {value - previous} at {x}");
                if (value != previous) changes++;
                previous = value;
            }
            Assert.True(changes > 1400, $"only {changes} of 1499 steps change the height");
        }
    }
}
