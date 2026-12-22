using System;
using TileMaster.Entity.Enums;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>Gives the surface its hills, mountains and valleys, and fills everything below with dirt.</summary>
    public class TerrainPass : IWorldGenPass
    {
        public string Name => "Generating surface topology";

        /// <summary>Tiles on each side of the middle of the map without mountains or valleys.</summary>
        private const int SpawnFlatRadius = 40;
        /// <summary>Tiles after that over which they grow to their full size.</summary>
        private const int SpawnFadeDistance = 80;

        public void Apply(WorldGenContext context, Random random)
        {
            context.Surface = CreateSurface(context.Seed, context.Width, context.Height, context.GroundLevel);
            for (int x = 0; x < context.Width; x++)
            {
                for (int y = context.Surface[x]; y < context.Height; y++)
                {
                    context.Tiles[x, y] = (int)TileType.Dirt;
                    context.Walls[x, y] = (int)TileType.Dirt;
                }
            }
        }

        /// <returns>The row of the first block of each column.</returns>
        public static int[] CreateSurface(int seed, int width, int height, int groundLevel)
        {
            const float BaseFrequency = 0.02f;
            const float BaseAmplitude = 10.0f;

            // Mountains and valleys start where their noise rises above the threshold and reach full
            // height (or depth) at FeaturePeak, which the noise only gets to now and then.
            const float MountainFrequency = 0.0075f;
            const float MountainAmplitude = 75.0f;
            const float MountainThreshold = 0.0f;

            const float ValleyFrequency = 0.008f;
            const float ValleyAmplitude = 40.0f;
            const float ValleyThreshold = 0.1f;

            const float FeaturePeak = 0.6f; // the noise goes from -1 to 1, but rarely passes +-0.6

            var surface = new int[width];
            for (int x = 0; x < width; x++)
            {
                // 1. Base rolling hills
                float elevation = (Noise.PerlinNoise1D(x * BaseFrequency, seed, 4) - 0.5f) * BaseAmplitude;

                // players appear in the middle of the map, so mountains and valleys fade out towards it
                float awayFromSpawn = SmoothStep((Math.Abs(x - width / 2) - SpawnFlatRadius) / (float)SpawnFadeDistance);

                // 2. Mountains (row 0 is the top, so subtracting raises the terrain)
                float mountain = Noise.PerlinNoise1D(x * MountainFrequency + 100, seed, 4);
                elevation -= Math.Max(0, (mountain - MountainThreshold) / (FeaturePeak - MountainThreshold)) * MountainAmplitude * awayFromSpawn;

                // 3. Valleys
                float valley = Noise.PerlinNoise1D(x * ValleyFrequency + 200, seed, 4);
                elevation += Math.Max(0, (valley - ValleyThreshold) / (FeaturePeak - ValleyThreshold)) * ValleyAmplitude * awayFromSpawn;

                // 4. Local roughness
                elevation += (Noise.PerlinNoise1D(x * 0.1f, seed, 2) - 0.5f) * 3;

                surface[x] = Math.Clamp(groundLevel + (int)elevation, 10, height - 10);
            }
            return surface;
        }

        private static float SmoothStep(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3 - 2 * t);
        }
    }
}
