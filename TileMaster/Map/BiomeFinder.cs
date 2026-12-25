using System.Collections.Generic;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Map
{
    /// <summary>
    /// Tells the biome of a place from the most common block around it. Nothing is saved: a place changes biome
    /// when enough of its blocks are replaced.
    /// </summary>
    public static class BiomeFinder
    {
        /// <summary>Tiles counted to each side of the place.</summary>
        public const int HalfWidth = 20;

        /// <summary>Tiles counted above the place and below it. More below, where the ground is.</summary>
        public const int Above = 10;
        public const int Below = 15;

        /// <returns>The biome, or null below or above the surface layer, or where another block is the most common.</returns>
        public static Biome? GetBiome(Map map, int x, int y)
        {
            if (Player.GetLayer(y) != Layer.Surface) return null;

            var counts = new Dictionary<TileType, int>();
            var mostCommon = TileType.Air;
            int most = 0;
            for (int tileY = y - Above; tileY <= y + Below; tileY++)
            {
                for (int tileX = x - HalfWidth; tileX <= x + HalfWidth; tileX++)
                {
                    // Null outside the world and while the chunk is not loaded
                    var tile = map.GetTileAt(tileX, tileY);
                    if (tile == null || !tile.IsOccupied) continue;

                    // Found in every biome, mostly under lakes, so they say nothing about this one
                    if ((TileType)tile.TileId is TileType.Clay or TileType.Mud) continue;

                    var ground = GetGround((TileType)tile.TileId);
                    int count = counts[ground] = counts.GetValueOrDefault(ground) + 1;
                    if (count <= most) continue;
                    most = count;
                    mostCommon = ground;
                }
            }

            return mostCommon switch
            {
                TileType.Dirt => Biome.Forest,
                TileType.Sand => Biome.Desert,
                TileType.Snow => Biome.TundraForest,
                _ => null
            };
        }

        /// <summary>Counts grass as the dirt it grows on, and sandstone and ice as the sand and snow they are found in.</summary>
        private static TileType GetGround(TileType tile) => tile switch
        {
            TileType.DirtWithGrass => TileType.Dirt,
            TileType.Sandstone => TileType.Sand,
            TileType.Ice => TileType.Snow,
            _ => tile
        };
    }
}
