using System;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Opens narrow, branching cracks in some regions of the rock and leaves others solid.
    /// They give the tunnels side passages and dead ends to explore.
    /// </summary>
    public class FissurePass : IWorldGenPass
    {
        public string Name => "Cracking the rock";

        /// <summary>Higher values leave more of the rock without fissures.</summary>
        private const float RegionThreshold = 0.08f;
        private const float Width = 0.055f;

        public void Apply(WorldGenContext context, Random random)
        {
            int crackSeed = random.Next(), regionSeed = random.Next();
            for (int x = 0; x < context.Width; x++)
            {
                for (int y = context.GetLayerRange(WorldLayer.Rock, x).Top; y < context.Height; y++)
                {
                    float region = Noise.PerlinNoise2D(x * 0.011f, y * 0.016f, regionSeed, 2) - RegionThreshold;
                    if (region <= 0) continue;

                    // the noise crosses zero along winding lines; they get thinner towards the edge of the region
                    float crack = Math.Abs(Noise.PerlinNoise2D(x * 0.022f, y * 0.04f, crackSeed, 3));
                    if (crack < Width * Math.Min(1, region * 8)) context.Carve(x, y);
                }
            }
        }
    }
}
