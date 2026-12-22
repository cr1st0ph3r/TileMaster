using System;
using TileMaster.Entity.Enums;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>Turns the deep dirt into stone, along an uneven line where both reach into each other.</summary>
    public class RockLayerPass : IWorldGenPass
    {
        public string Name => "Generating rock layer";

        /// <summary>How far the line strays from the rock level.</summary>
        private const float LineAmplitude = 50;
        /// <summary>How far tongues of one material reach into the other.</summary>
        private const float BlendAmplitude = 16;

        public void Apply(WorldGenContext context, Random random)
        {
            int lineSeed = random.Next(), blendSeed = random.Next();
            for (int x = 0; x < context.Width; x++)
            {
                int line = context.RockLevel + (int)(Noise.PerlinNoise2D(x * 0.012f, 0.5f, lineSeed, 3) * LineAmplitude);
                context.RockLine[x] = line;

                for (int y = context.Surface[x]; y < context.Height; y++)
                {
                    float blend = Noise.PerlinNoise2D(x * 0.05f, y * 0.09f, blendSeed, 3) * BlendAmplitude;
                    if (y + blend >= line) context.Tiles[x, y] = (int)TileType.Stone;
                }
            }
        }
    }
}
