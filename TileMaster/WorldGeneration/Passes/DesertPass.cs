using System;
using TileMaster.Entity.Enums;
using TileMaster.Map;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Fills a half ellipse in the ground with sand and piles dunes on top of it. The place is the most even of a few
    /// chosen at random, away from the spawn; hills that are left there are cut and valleys filled.
    /// </summary>
    public class DesertPass : IWorldGenPass
    {
        public string Name => "Spreading the desert";

        /// <summary>In a small world. It grows with the width of the world.</summary>
        private const int MinHalfWidth = 110;
        private const int MaxHalfWidth = 160;
        private const int SpawnDistance = 150;
        private const int EdgeDistance = 40;
        private const int Attempts = 16;
        /// <summary>Depth of the sand in the middle, as a fraction of half the width.</summary>
        private const float Depth = 0.4f;

        private const double OasisChance = 0.6;

        private const int MinDuneWidth = 35;
        private const int MaxDuneWidth = 70;
        private const float MaxDuneHeight = 14;

        public void Apply(WorldGenContext context, Random random)
        {
            int halfWidth = (int)(random.Next(MinHalfWidth, MaxHalfWidth + 1) * context.GetWidthScale(WorldSize.Small));
            bool hasOasis = random.NextDouble() < OasisChance;

            // centers are this far from the spawn
            int closest = SpawnDistance + halfWidth, furthest = context.Width / 2 - EdgeDistance - halfWidth;
            if (furthest < closest) return; // no room

            Desert desert = null;
            float leastUneven = float.MaxValue;
            for (int i = 0; i < Attempts; i++)
            {
                int center = context.SpawnX + random.Next(closest, furthest + 1) * (random.Next(2) == 0 ? 1 : -1);
                var candidate = new Desert(center - halfWidth, center + halfWidth, hasOasis);
                float uneven = GetUnevenness(context, candidate);
                if (uneven >= leastUneven) continue;
                leastUneven = uneven;
                desert = candidate;
            }

            context.Desert = desert;
            Fill(context, desert, CreateDunes(desert, random), random.Next());
        }

        /// <summary>How far, on average, the ground is from the line the desert would level it to.</summary>
        private static float GetUnevenness(WorldGenContext context, Desert desert)
        {
            float sum = 0;
            for (int x = desert.Left; x <= desert.Right; x++) sum += Math.Abs(context.Surface[x] - GetLevel(context.Surface, desert, x));
            return sum / (desert.Right - desert.Left + 1);
        }

        /// <summary>Row of the ground without dunes: from one edge of the desert to the other, and flat in the middle for the oasis.</summary>
        private static float GetLevel(int[] surface, Desert desert, int x)
        {
            float slope = desert.Center - desert.Left - Desert.OasisRadius;
            float side = Math.Clamp((x - desert.Center) / (slope + Desert.OasisRadius), -1, 1);
            if (desert.HasOasis) side = Math.Sign(side) * Math.Max(0, Math.Abs(x - desert.Center) - Desert.OasisRadius) / slope;
            return surface[desert.Left] + (surface[desert.Right] - surface[desert.Left]) * (Math.Clamp(side, -1, 1) + 1) / 2;
        }

        /// <returns>Height of the dunes in each column, from the left edge of the desert.</returns>
        private static float[] CreateDunes(Desert desert, Random random)
        {
            var heights = new float[desert.Right - desert.Left + 1];
            void AddRow(int start, int end)
            {
                while (start < end)
                {
                    int width = random.Next(MinDuneWidth, MaxDuneWidth);
                    if (end - start - width < MinDuneWidth) width = end - start;
                    float height = Math.Min(MaxDuneHeight, width * (0.14f + 0.08f * random.NextSingle()));
                    float peak = width * (0.35f + 0.3f * random.NextSingle()); // the wind makes one side steeper
                    for (int i = 0; i < width; i++)
                    {
                        float t = i < peak ? i / peak : (width - i) / (width - peak);
                        heights[start + i] = height * t * t * (3 - 2 * t);
                    }
                    start += width;
                }
            }

            int middle = desert.Center - desert.Left;
            if (desert.HasOasis)
            {
                AddRow(0, middle - Desert.OasisRadius);
                AddRow(middle + Desert.OasisRadius, heights.Length);
            }
            else
            {
                AddRow(0, heights.Length);
            }
            return heights;
        }

        private static void Fill(WorldGenContext context, Desert desert, float[] dunes, int edgeSeed)
        {
            var before = (int[])context.Surface.Clone();
            float halfWidth = (desert.Right - desert.Left) / 2f;
            for (int x = desert.Left; x <= desert.Right; x++)
            {
                float level = GetLevel(before, desert, x);
                int top = Math.Clamp((int)MathF.Round(level - dunes[x - desert.Left]), 10, context.Height - 10);

                float side = (x - desert.Left) / halfWidth - 1;
                float depth = halfWidth * Depth * MathF.Sqrt(Math.Max(0, 1 - side * side));
                float edge = Noise.PerlinNoise1D(x * 0.08f, edgeSeed, 2) * 3;
                // the sand reaches down to the old ground where that is lower
                int bottom = Math.Clamp(Math.Max((int)(level + depth + edge), before[x]), top + 1, context.Height);

                for (int y = Math.Min(top, before[x]); y < bottom; y++)
                {
                    int tile = (int)(y < top ? TileType.Air : TileType.Sand);
                    context.Tiles[x, y] = tile;
                    context.Walls[x, y] = tile;
                }
                context.Surface[x] = top;
            }
        }
    }
}
