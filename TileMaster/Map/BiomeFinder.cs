using System;
using System.Collections.Generic;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Map
{
    /// <summary>
    /// Tells the biome of a place. In the caves the background right behind it decides, as it reaches exactly as far as the biome,
    /// and then the most common block around it, which is all that counts on the surface. A biome comes before the plain caves.
    /// Nothing is saved: a place changes biome when enough of its blocks are replaced.
    /// </summary>
    public static class BiomeFinder
    {
        /// <summary>Tiles counted to each side of the place.</summary>
        public const int HalfWidth = 20;

        /// <summary>Tiles counted above the place and below it. More below, where the ground is.</summary>
        public const int Above = 10;
        public const int Below = 15;

        /// <summary>Tiles of the background counted to each side of the place, in the caves. Few, so that a biome ends where its background does.</summary>
        public const int WallReach = 2;

        /// <summary>The least grass of the fungal biome or of the dark forest around a place that makes it one of them. Mud alone is found anywhere.</summary>
        public const int MinMudGrass = 10;

        /// <summary>The same as <see cref="GetBiome"/>, but null in the caves, also in the fungal biome, the geodes, the underworld and the dungeon.</summary>
        public static Biome? GetSurfaceBiome(Map map, int x, int y) => map.GetLayer(y) == Layer.Surface ? GetBiome(map, x, y) : null;

        /// <returns>The biome, or null in the sky and where nothing tells of one. The fungal one, the geodes, the underworld and the dungeon, which only its background tells, are only below the surface layer, the void and the dark forest anywhere under the sky, and the others only on the surface layer.</returns>
        public static Biome? GetBiome(Map map, int x, int y)
        {
            var layer = map.GetLayer(y);
            if (layer == Layer.Sky) return null;
            bool isCave = layer != Layer.Surface;
            var wall = isCave ? GetMostWalls(map, x, y) : null;
            if (wall == TileType.Quartz) return Biome.Geode;
            if (wall == TileType.VoidDirt) return Biome.Void;
            if (wall == TileType.Ash) return Biome.Underworld;
            if (wall == TileType.DungeonBrick) return Biome.Dungeon;

            var counts = new Dictionary<TileType, int>();
            var mostCommon = TileType.Air;
            int most = 0, fungalGrass = 0, darkForestGrass = 0, mud = 0;
            for (int tileY = y - Above; tileY <= y + Below; tileY++)
            {
                for (int tileX = x - HalfWidth; tileX <= x + HalfWidth; tileX++)
                {
                    // Null outside the world and while the chunk is not loaded
                    var tile = map.GetTileAt(tileX, tileY);
                    if (tile == null || !tile.IsOccupied) continue;

                    if (tile.TileId == (int)TileType.FungalGrass) fungalGrass++;
                    if (tile.TileId == (int)TileType.DarkForestGrass) darkForestGrass++;
                    if ((TileType)tile.TileId is TileType.Mud or TileType.DarkForestGrass) mud++;

                    // Found in every biome of the surface, mostly under lakes, so they say nothing about this one. Mud only does with the grass of the dark forest
                    if (!isCave && (TileType)tile.TileId is (TileType.Clay or TileType.Mud or TileType.DarkForestGrass)) continue;

                    var ground = GetGround((TileType)tile.TileId);
                    int count = counts[ground] = counts.GetValueOrDefault(ground) + 1;
                    if (count <= most) continue;
                    most = count;
                    mostCommon = ground;
                }
            }

            if (!isCave && darkForestGrass >= MinMudGrass && mud >= most) return Biome.DarkForest;
            if (mostCommon == TileType.VoidDirt) return Biome.Void;
            // Its caverns are so tall that there may be nothing around: then the ground below tells
            if (isCave && (mostCommon == TileType.Air ? GetGroundBelow(map, x, y + Below) : mostCommon) == TileType.Ash) return Biome.Underworld;
            if (isCave && mostCommon == TileType.Quartz) return Biome.Geode;
            if (isCave)
            {
                if ((wall != TileType.Mud && mostCommon != TileType.Mud) || Math.Max(fungalGrass, darkForestGrass) < MinMudGrass) return null;
                return darkForestGrass > fungalGrass ? Biome.DarkForest : Biome.Fungal;
            }
            return mostCommon switch
            {
                TileType.Dirt => Biome.Forest,
                TileType.Sand => Biome.Desert,
                TileType.Snow => Biome.TundraForest,
                _ => null
            };
        }

        /// <summary>
        /// The biome whose critters and fish also live in another: the dark forest has none of its own yet, so those of the forest are
        /// on its surface, and those of the plain caves below. Any other biome is its own.
        /// </summary>
        public static Biome? GetSharedLife(Biome? biome, Layer layer) =>
            biome != Biome.DarkForest ? biome : layer <= Layer.Surface ? Biome.Forest : null;

        /// <summary>The kind of the first block below a place, or air if there is none before the chunks that are not loaded.</summary>
        private static TileType GetGroundBelow(Map map, int x, int y)
        {
            for (var tile = map.GetTileAt(x, y); tile != null; tile = map.GetTileAt(x, ++y))
            {
                if (tile.IsOccupied) return GetGround((TileType)tile.TileId);
            }
            return TileType.Air;
        }

        /// <summary>What more than half of the background right behind a place is made of, or null if nothing is.</summary>
        private static TileType? GetMostWalls(Map map, int x, int y)
        {
            const int Side = 2 * WallReach + 1;
            var counts = new Dictionary<TileType, int>();
            for (int tileY = y - WallReach; tileY <= y + WallReach; tileY++)
            {
                for (int tileX = x - WallReach; tileX <= x + WallReach; tileX++)
                {
                    // Null outside the world and while the chunk is not loaded
                    var wall = map.GetBackgroundTileAt(tileX, tileY);
                    if (wall == null || wall.TileId == (int)TileType.Air) continue;

                    var ground = GetGround((TileType)wall.TileId);
                    int count = counts[ground] = counts.GetValueOrDefault(ground) + 1;
                    if (count > Side * Side / 2) return ground;
                }
            }
            return null;
        }

        /// <summary>Counts grass as the dirt or mud it grows on, sandstone and ice as the sand and snow they are found in, and all the blocks of the void, those of the underworld and the colors of quartz as one.</summary>
        private static TileType GetGround(TileType tile) => tile switch
        {
            TileType.DirtWithGrass => TileType.Dirt,
            TileType.FungalGrass or TileType.DarkForestGrass => TileType.Mud,
            TileType.Sandstone => TileType.Sand,
            TileType.Ice => TileType.Snow,
            TileType.VoidGrass or TileType.VoidStone or TileType.VoidGranite or TileType.VoidOre => TileType.VoidDirt,
            TileType.AshGrass or TileType.Basalt or TileType.BasaltBrick => TileType.Ash,
            TileType.Amethyst or TileType.Citrine => TileType.Quartz,
            _ => tile
        };
    }
}
