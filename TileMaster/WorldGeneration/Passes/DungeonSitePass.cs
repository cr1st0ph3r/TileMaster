using System;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Chooses where the dungeons will be, in the rock over the underworld. Must run after the geodes, which need more room, and before
    /// the other caves, which keep out of them. <see cref="DungeonPass"/> builds them later.
    /// </summary>
    public class DungeonSitePass : IWorldGenPass
    {
        public string Name => "Marking out dungeons";

        /// <summary>There is one for every so many tiles of the map, and at least one if it fits.</summary>
        private const int TilesPerDungeon = 2000000;
        private const int Attempts = 3000;

        private const int MinRadiusX = 142, MaxRadiusX = 177;
        /// <summary>Height as a fraction of the width.</summary>
        private const float Flatness = 0.5f;
        /// <summary>How small they get, as a fraction of the size, when there is no room for the others.</summary>
        private const float LeastSize = 0.42f;
        /// <summary>The least size of one that keeps out of the dark forest. Rather than getting smaller, it goes into its narrow lower part.</summary>
        private const float LeastSizeOutside = 0.9f;

        /// <summary>Tiles kept between a dungeon and other biomes, the fungal chambers, the underworld and the edges of the map.</summary>
        private const int Margin = 14;

        public void Apply(WorldGenContext context, Random random)
        {
            int wanted = Math.Max(1, context.Width * context.Height / TilesPerDungeon);
            PlaceDungeons(context, random, wanted, LeastSizeOutside, false);
            PlaceDungeons(context, random, wanted, LeastSize, true);
        }

        private static void PlaceDungeons(WorldGenContext context, Random random, int wanted, float leastSize, bool inForest)
        {
            for (int i = 0; i < Attempts && context.Dungeons.Count < wanted; i++)
            {
                float size = 1 - (1 - leastSize) * i / Attempts;
                int radiusX = (int)(random.Next(MinRadiusX, MaxRadiusX + 1) * size), radiusY = (int)(radiusX * Flatness);
                int left = radiusX + Margin, right = context.Width - radiusX - Margin;
                int top = context.RockLevel + radiusY + Margin, bottom = context.Height - UnderworldPass.MaxReach - radiusY - Margin;
                if (left >= right || top >= bottom) continue;

                var dungeon = new Dungeon(random.Next(left, right), random.Next(top, bottom), radiusX, radiusY);
                if (IsSuitable(context, dungeon, inForest)) context.Dungeons.Add(dungeon);
            }
        }

        private static bool IsSuitable(WorldGenContext context, Dungeon dungeon, bool inForest)
        {
            foreach (var other in context.Enclaves)
            {
                if (dungeon.IsClose(other.X, other.Y, other.RadiusX, other.RadiusY, Enclave.Spacing)) return false;
            }
            if (context.FungalCaverns.Exists(chamber => dungeon.IsClose(chamber.X, chamber.Y, chamber.RadiusX, chamber.RadiusY, Margin))) return false;

            for (int x = dungeon.X - dungeon.RadiusX - Margin; x <= dungeon.X + dungeon.RadiusX + Margin; x += 4)
            {
                for (int y = dungeon.Y - dungeon.RadiusY - Margin; y <= dungeon.Y + dungeon.RadiusY + Margin; y += 4)
                {
                    if (!context.IsGround(x, y)) return false;
                    if ((TileType)context.Tiles[x, y] is TileType.Snow or TileType.Ice or TileType.Sand or TileType.Sandstone
                        or TileType.VoidDirt or TileType.VoidStone) return false;
                    if (context.DarkForest?.Contains(x, y) == true && !(inForest && context.DarkForest.IsNarrow(y))) return false;
                }
            }
            return true;
        }
    }
}
