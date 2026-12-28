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

        /// <summary>The least fungal grass around a place that makes it the fungal biome. Mud alone is found anywhere.</summary>
        public const int MinFungalGrass = 10;

        /// <summary>The same as <see cref="GetBiome"/>, but null in the caves, also in the fungal biome and the geodes.</summary>
        public static Biome? GetSurfaceBiome(Map map, int x, int y) => map.GetLayer(y) == Layer.Surface ? GetBiome(map, x, y) : null;

        /// <returns>The biome, or null in the sky or where another block is the most common. The fungal one and the geodes are only below the surface layer, the void anywhere under the sky, and the others only on the surface layer.</returns>
        public static Biome? GetBiome(Map map, int x, int y)
        {
            var layer = map.GetLayer(y);
            if (layer == Layer.Sky) return null;
            bool isCave = layer != Layer.Surface;

            var counts = new Dictionary<TileType, int>();
            var mostCommon = TileType.Air;
            int most = 0, fungalGrass = 0;
            for (int tileY = y - Above; tileY <= y + Below; tileY++)
            {
                for (int tileX = x - HalfWidth; tileX <= x + HalfWidth; tileX++)
                {
                    // Null outside the world and while the chunk is not loaded
                    var tile = map.GetTileAt(tileX, tileY);
                    if (tile == null || !tile.IsOccupied) continue;

                    if (tile.TileId == (int)TileType.FungalGrass) fungalGrass++;

                    // Found in every biome of the surface, mostly under lakes, so they say nothing about this one
                    if (!isCave && (TileType)tile.TileId is (TileType.Clay or TileType.Mud)) continue;

                    var ground = GetGround((TileType)tile.TileId);
                    int count = counts[ground] = counts.GetValueOrDefault(ground) + 1;
                    if (count <= most) continue;
                    most = count;
                    mostCommon = ground;
                }
            }

            if (mostCommon == TileType.VoidDirt) return Biome.Void;
            if (isCave && mostCommon == TileType.Quartz) return Biome.Geode;
            if (isCave) return mostCommon == TileType.Mud && fungalGrass >= MinFungalGrass ? Biome.Fungal : null;
            return mostCommon switch
            {
                TileType.Dirt => Biome.Forest,
                TileType.Sand => Biome.Desert,
                TileType.Snow => Biome.TundraForest,
                _ => null
            };
        }

        /// <summary>Counts grass as the dirt or mud it grows on, sandstone and ice as the sand and snow they are found in, and all the blocks of the void and the colors of quartz as one.</summary>
        private static TileType GetGround(TileType tile) => tile switch
        {
            TileType.DirtWithGrass => TileType.Dirt,
            TileType.FungalGrass => TileType.Mud,
            TileType.Sandstone => TileType.Sand,
            TileType.Ice => TileType.Snow,
            TileType.VoidGrass or TileType.VoidStone or TileType.VoidGranite or TileType.VoidOre => TileType.VoidDirt,
            TileType.Amethyst or TileType.Citrine => TileType.Quartz,
            _ => tile
        };
    }
}
