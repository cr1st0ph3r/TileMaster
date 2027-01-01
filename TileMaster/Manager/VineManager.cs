using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;

namespace TileMaster.Manager
{
    /// <summary>
    /// Grows the vines that hang from the trees of the dark forest. They sprout under the leaves of the trees that stand over its ground,
    /// in some of the columns, and get longer over time. They are only for show: nothing collides with them, and they give nothing.
    /// </summary>
    public class VineManager
    {
        /// <summary>Chance per tick that a vine sprouts under each leaf that can hold one.</summary>
        public double SproutChance { get; set; } = 0.01;

        /// <summary>Chance per tick that a vine gets a tile longer.</summary>
        public double GrowChance { get; set; } = 0.06;

        /// <summary>How many of the leaves that can hold one already have a vine in a new world, from 0 to 1.</summary>
        private const double WorldChance = 0.9;

        /// <summary>Length of a grown vine, in tiles.</summary>
        private const int MinLength = 6, MaxLength = 26;

        /// <summary>One in so many columns never has vines, always the same ones, so that the trees never turn into a curtain.</summary>
        private const int ColumnsPerGap = 4;

        /// <summary>Tiles left open between a vine and the ground, so that whoever walks there can be seen.</summary>
        public const int Clearance = 3;

        /// <summary>How far below a leaf the ground is looked for. More than the height of any tree.</summary>
        private const int MaxHeight = TreeBlueprint.MaxGiantHeight + 10;

        private readonly Map.Map map;
        private readonly Random random;

        public VineManager(Map.Map map, Random random = null)
        {
            this.map = map;
            this.random = random ?? new Random();
        }

        public static bool IsVine(Tile tile) => tile?.TileId == (int)TileType.Vine;

        /// <summary>Runs one tick on a chunk. Each vine gets at most one tile longer, also into the chunk below.</summary>
        /// <param name="chunkId">1-based chunk ID</param>
        /// <param name="ticks">How many ticks this one counts as. The chances are those of all of them.</param>
        /// <returns>True if any tile changed.</returns>
        public bool GrowVines(int chunkId, double ticks = 1)
        {
            var chunk = map.GetChunk(chunkId);
            if (chunk?.Tiles == null) return false;

            double sproutChance = GrowthManager.GetChance(SproutChance, ticks), growChance = GrowthManager.GetChance(GrowChance, ticks);
            var grown = new List<Tile>();
            var loose = new List<Tile>();
            foreach (var tile in chunk.Tiles)
            {
                if (tile == null) continue;
                bool isVine = IsVine(tile);
                // What held it went away while its chunk was not loaded
                if (isVine && map.GetTileAt(tile.X, tile.Y - 1) is Tile holder && !CanHold(holder))
                {
                    loose.Add(tile);
                    continue;
                }
                if (!isVine && !CanSprout(tile)) continue;
                if (random.NextDouble() >= (isVine ? growChance : sproutChance)) continue;
                if (isVine ? CanGrow(tile) : IsOverDarkForest(tile) && IsOpen(tile.X, tile.Y + 1)) grown.Add(map.GetTileAt(tile.X, tile.Y + 1));
            }
            foreach (var tile in grown) map.SetTile(tile, (int)TileType.Vine);
            foreach (var tile in loose) map.SetTileAsAir(tile);
            return grown.Count > 0 || loose.Count > 0;
        }

        /// <summary>
        /// Hangs the first vines, of any length, in a new world. Must be called when the trees are planted, and before it is saved.
        /// </summary>
        /// <param name="random">Decides where, so that a seed always gives the same world.</param>
        /// <returns>The number of vines.</returns>
        public int HangInWorld(Random random)
        {
            int hung = 0;
            for (int y = 0; y < map.TilesHigh - 1; y++)
            {
                for (int x = 0; x < map.TilesWide; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (!CanSprout(tile) || random.NextDouble() >= WorldChance || !IsOverDarkForest(tile) || !IsOpen(x, y + 1)) continue;

                    int length = random.Next(MinLength / 2, MaxLength + 1);
                    tile = map.GetTileAt(x, y + 1);
                    map.SetTile(tile, (int)TileType.Vine);
                    for (int i = 1; i < length && CanGrow(tile); i++)
                    {
                        tile = map.GetTileAt(x, tile.Y + 1);
                        map.SetTile(tile, (int)TileType.Vine);
                    }
                    hung++;
                }
            }
            return hung;
        }

        /// <summary>Removes the vine under a tile that no longer holds it. Must be called for every tile that changes.</summary>
        public void OnTileChanged(Tile tile)
        {
            if (CanHold(tile)) return;
            // Each piece that goes away brings down the next one
            if (map.GetTileAt(tile.X, tile.Y + 1) is Tile below && IsVine(below)) map.SetTileAsAir(below);
        }

        private static bool CanHold(Tile tile) => IsVine(tile) || tile.TileId == (int)TileType.TreeLeaf;

        /// <summary>Gives a piece of vine its texture: the last one ends in a tip.</summary>
        public static void ApplyTexture(Map.Map map, Tile tile)
        {
            if (!IsVine(tile)) return;
            tile.TextureName = IsVine(map.GetTileAt(tile.X, tile.Y + 1)) ? "Vine1" : "VineEnd1";
            tile.SourceRectangle = Global.AtlasMap[tile.TextureName].GetVariant(tile.X, tile.Y);
        }

        /// <summary>Whether a tile is a leaf in a column of vines, with nothing below it.</summary>
        private bool CanSprout(Tile tile) =>
            tile?.TileId == (int)TileType.TreeLeaf && Hash(tile.X, 0) % ColumnsPerGap != 0 && map.GetTileAt(tile.X, tile.Y + 1)?.TileId == (int)TileType.Air;

        /// <summary>Whether the first block under a tile is the ground of the dark forest. All of it has to be loaded.</summary>
        private bool IsOverDarkForest(Tile tile)
        {
            for (int y = tile.Y + 1; y <= tile.Y + MaxHeight; y++)
            {
                var below = map.GetTileAt(tile.X, y);
                if (below == null) return false;
                if (below.IsSolid) return below.TileId == (int)TileType.DarkForestGrass;
            }
            return false;
        }

        /// <summary>Whether a piece of vine is the last one, with room below, and the vine has not reached its full length.</summary>
        private bool CanGrow(Tile tile)
        {
            if (!IsOpen(tile.X, tile.Y + 1)) return false;

            int top = tile.Y;
            while (IsVine(map.GetTileAt(tile.X, top - 1))) top--;
            return tile.Y - top + 1 < MinLength + Hash(tile.X, top) % (MaxLength - MinLength + 1);
        }

        /// <summary>Whether a vine can go on into a tile: it is empty, and far enough from the ground.</summary>
        private bool IsOpen(int x, int y)
        {
            if (map.GetTileAt(x, y) is not CollisionTile tile || tile.TileId != (int)TileType.Air || tile.Water > 0) return false;
            if (tile.PlacedItem != null || tile.MultiTileOffset != Point.Zero) return false;
            for (int below = y + 1; below <= y + Clearance; below++)
            {
                if (map.GetTileAt(x, below)?.IsSolid != false) return false;
            }
            return true;
        }

        /// <summary>A number that only depends on the position, for what has to stay the same between ticks.</summary>
        private static int Hash(int x, int y)
        {
            uint hash = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663));
            hash = unchecked((hash ^ (hash >> 16)) * 0x85ebca6b);
            return (int)((hash ^ (hash >> 13)) & 0x7fffffff);
        }
    }
}
