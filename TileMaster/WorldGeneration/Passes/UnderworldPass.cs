using System;
using TileMaster.Entity.Enums;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Opens the caverns of the underworld in a row along the bottom of the map, and turns the ground around them into basalt and ash.
    /// They are almost as wide as the map together, but always with rock between them. Must run after everything that mixes soils,
    /// and before the other caverns, which leave them room.
    /// </summary>
    public class UnderworldPass : IWorldGenPass
    {
        public string Name => "Lighting the underworld";

        /// <summary>Columns of the map for each cavern.</summary>
        private const int ColumnsPerCavern = 256;
        /// <summary>The narrowest one that is worth it. Smaller maps have none.</summary>
        private const int LeastWidth = 100;

        /// <summary>Tiles of rock between two of them, and between them and the sides of the map.</summary>
        private const int MinGap = 16, MaxGap = 40;
        private const int EdgeDistance = 12;

        /// <summary>Height in a small world. The bigger ones have taller caverns, up to <see cref="MaxGrowth"/> times as much.</summary>
        private const int MinHeight = 34, MaxHeight = 46;
        private const float MaxGrowth = 1.35f;
        private const int SmallHeight = 768;

        /// <summary>Rows of rock below them. They are not all at the same height.</summary>
        private const int MinBottomDistance = 8, MaxBottomDistance = 20;

        /// <summary>How far the basalt goes around them.</summary>
        private const int Rind = 13;

        /// <summary>The most rows from the bottom of the map that they take, with the ground around them. Nothing else should be down there.</summary>
        public const int MaxReach = MaxBottomDistance + (int)(MaxHeight * MaxGrowth) + Rind;

        /// <summary>Columns of floor for each hollow with lava.</summary>
        private const int ColumnsPerBasin = 75;

        public void Apply(WorldGenContext context, Random random)
        {
            int count = Math.Max(1, context.Width / ColumnsPerCavern);
            float slot = (context.Width - 2 * EdgeDistance) / (float)count;
            if (slot - MaxGap < LeastWidth || context.Height - MaxReach < context.RockLevel) return;

            float growth = Math.Clamp(context.Height / (float)SmallHeight, 1, MaxGrowth);
            for (int i = 0; i < count; i++)
            {
                int left = (int)(EdgeDistance + i * slot) + random.Next(MinGap, MaxGap + 1) / 2;
                int right = (int)(EdgeDistance + (i + 1) * slot) - random.Next(MinGap, MaxGap + 1) / 2;
                int bottom = context.Height - 1 - random.Next(MinBottomDistance, MaxBottomDistance + 1);
                int height = (int)(random.Next(MinHeight, MaxHeight + 1) * growth);
                var cavern = new UnderworldCavern(left, bottom - height + 1, right, bottom);

                AddBasins(cavern, random);
                context.UnderworldCaverns.Add(cavern);
                Open(context, cavern, random);
            }
        }

        private static void AddBasins(UnderworldCavern cavern, Random random)
        {
            int count = Math.Max(1, cavern.Width / ColumnsPerBasin);
            float slot = cavern.Width * 0.8f / count;
            for (int i = 0; i < count; i++)
            {
                float x = cavern.Left + cavern.Width * 0.1f + (i + 0.25f + 0.5f * random.NextSingle()) * slot;
                cavern.Basins.Add(((int)x, random.Next(4, 8)));
            }
        }

        private static void Open(WorldGenContext context, UnderworldCavern cavern, Random random)
        {
            int floorSeed = random.Next(), ceilingSeed = random.Next(), spikeSeed = random.Next(), ashSeed = random.Next(), rindSeed = random.Next();
            for (int x = cavern.Left - Rind; x <= cavern.Right + Rind; x++)
            {
                float halfHeight = cavern.GetHalfHeight(x);
                int ceiling = 0, floor = -1;
                if (halfHeight > 0)
                {
                    // Rolling hills below, with the hollows, and big spikes of rock above
                    float hills = Noise.PerlinNoise1D(x * 0.035f, floorSeed, 3) * 12;
                    float hollow = 0;
                    foreach (var (basinX, depth) in cavern.Basins)
                    {
                        float away = (x - basinX) / (depth * 3.2f);
                        hollow = Math.Max(hollow, depth * (1 - away * away));
                    }
                    float spikes = Math.Max(0, Noise.PerlinNoise1D(x * 0.13f, spikeSeed, 2) - 0.12f) * 34;
                    ceiling = (int)(cavern.CenterY - halfHeight + 3 + Noise.PerlinNoise1D(x * 0.05f, ceilingSeed, 3) * 8 + spikes);
                    // The hollows only go down to the bottom of the cavern, so the rest of the floor is higher
                    floor = (int)Math.Min(cavern.CenterY + halfHeight, cavern.CenterY + halfHeight - 7 + Math.Clamp(hills, -4, 3) + hollow);
                    for (int y = ceiling; y <= floor; y++) context.Carve(x, y);
                }

                int ashDepth = 3 + (int)((Noise.PerlinNoise1D(x * 0.08f, ashSeed, 2) + 0.5f) * 5);
                for (int y = cavern.Top - Rind; y < context.Height; y++)
                {
                    float edge = Rind - 4 + Noise.PerlinNoise2D(x * 0.1f, y * 0.1f, rindSeed, 2) * 8;
                    if (!context.Contains(x, y) || (y <= cavern.CenterY && !cavern.Contains(x, y, edge)) || cavern.GetHalfHeight(x, edge) < 0) continue;

                    bool isAsh = floor >= 0 && y > floor - 3 && y <= floor + ashDepth || Noise.PerlinNoise2D(x * 0.07f, y * 0.1f, ashSeed, 3) > 0.2f;
                    context.Tiles[x, y] = (int)(isAsh ? TileType.Ash : TileType.Basalt);
                    context.Walls[x, y] = (int)TileType.Ash;
                }
            }
        }
    }
}
