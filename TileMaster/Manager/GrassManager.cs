using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Manager
{
    /// <summary>
    /// Grows and kills grass. Which texture a grass tile shows is decided by <see cref="Map.GrassAutotile"/>.
    /// </summary>
    /// <remarks>
    /// Rules, checked once per tick for every tile of a chunk:
    /// <list type="bullet">
    /// <item>Dirt that touches air on its top or a side, and has grass among its 8 neighbours, turns to grass
    /// with <see cref="SpreadChance"/>. Walls get grass too; ceilings (air only below) stay dirt.</item>
    /// <item>Grass covered on its top and both sides, by blocks or by water, turns back to dirt.</item>
    /// <item>Lava kills grass and tall grass up to <see cref="LavaRange"/> tiles away, and nothing grows back there while it stays.</item>
    /// </list>
    /// </remarks>
    public class GrassManager
    {
        private readonly Map.Map map;
        private readonly Random random;

        /// <summary>Chance per tick that eligible dirt next to grass turns to grass.</summary>
        public double SpreadChance { get; set; } = 0.2;

        /// <summary>Chance per tick that tall grass grows on uncovered grass.</summary>
        public double TallGrassChance { get; set; } = 0.05;

        /// <summary>How far lava kills grass and tall grass, in tiles, diagonals included.</summary>
        public const int LavaRange = 2;

        public GrassManager(Map.Map map, Random random = null)
        {
            this.map = map;
            this.random = random ?? new Random();
        }

        /// <summary>
        /// Runs one grass tick on a chunk: spread, die back, grow and clean up tall grass.
        /// </summary>
        /// <param name="chunkId">1-based chunk ID</param>
        /// <returns>True if any tile changed.</returns>
        public bool GrowGrass(int chunkId)
        {
            var chunk = map.GetChunk(chunkId);
            if (chunk == null || chunk.Tiles == null) return false;

            // Decide everything from the state at the start of the tick, so grass moves at most one tile per tick.
            var toGrass = new List<Tile>();
            var toDirt = new List<Tile>();
            foreach (var tile in chunk.Tiles)
            {
                if (tile == null) continue;

                if (tile.TileId == (int)TileType.DirtWithGrass)
                {
                    if (IsExposed(tile) == false || IsNearLava(tile)) toDirt.Add(tile);
                }
                else if (tile.TileId == (int)TileType.Dirt &&
                         IsExposed(tile) == true &&
                         TouchesGrass(tile) &&
                         !IsNearLava(tile) &&
                         random.NextDouble() < SpreadChance)
                {
                    toGrass.Add(tile);
                }
            }

            foreach (var tile in toGrass) SetGrass(tile, true);
            foreach (var tile in toDirt) SetGrass(tile, false);

            bool changed = toGrass.Count > 0 || toDirt.Count > 0;
            changed |= GrowTallGrass(chunk);
            changed |= CleanupTallGrass(chunk);
            return changed;
        }

        /// <summary>
        /// Whether the tile touches air (any non-solid tile that isn't under water) on its top, left or right.
        /// Null when it is covered on every side that is known but a side is in a chunk that is not loaded.
        /// </summary>
        private bool? IsExposed(Tile tile)
        {
            bool unknown = false;
            foreach (var (dx, dy) in new[] { (0, -1), (-1, 0), (1, 0) })
            {
                int x = tile.X + dx, y = tile.Y + dy;
                if (y < 0) return true;                                        // above the map is sky
                if (x < 0 || x >= Global.MapWidth) continue;                   // map side borders count as covered
                var neighbor = map.GetTileAt(x, y);
                if (neighbor == null) { unknown = true; continue; }            // chunk not loaded
                if (!neighbor.IsSolid && !neighbor.IsSubmerged) return true;
            }
            return unknown ? null : false;
        }

        private bool TouchesGrass(Tile tile)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var neighbor = map.GetTileAt(tile.X + dx, tile.Y + dy);
                    if (neighbor != null && neighbor.TileId == (int)TileType.DirtWithGrass) return true;
                }
            }
            return false;
        }

        /// <summary>Whether there is lava in the tile or up to <see cref="LavaRange"/> tiles away. Blocks in between don't matter.</summary>
        private bool IsNearLava(Tile tile)
        {
            for (int dy = -LavaRange; dy <= LavaRange; dy++)
            {
                for (int dx = -LavaRange; dx <= LavaRange; dx++)
                {
                    if (map.GetTileAt(tile.X + dx, tile.Y + dy)?.IsLava == true) return true;
                }
            }
            return false;
        }

        /// <summary>Turns a dirt block into grass or back, keeping its slope.</summary>
        internal void SetGrass(Tile tile, bool grass)
        {
            bool isSlope = tile.IsSlope;
            int slopeRotation = tile.SlopeRotation;
            int water = ((CollisionTile)tile).Water;
            bool lava = ((CollisionTile)tile).IsLava;

            map.SetTile(tile, grass ? (int)TileType.DirtWithGrass : (int)TileType.Dirt);

            if (isSlope)
            {
                // SetTile turns it into a full block; put the slope back.
                Map.Map.SetSlope(tile, slopeRotation);
                map.water.SetWater((CollisionTile)tile, water, lava);
            }
        }

        /// <summary>
        /// Grows tall grass on grass tiles with air above.
        /// </summary>
        private bool GrowTallGrass(Map.Chunk chunk)
        {
            bool changed = false;
            foreach (var tile in chunk.Tiles)
            {
                if (tile == null || tile.TileId != (int)TileType.DirtWithGrass || tile.IsSlope) continue;

                var tileAbove = map.GetTileAt(tile.X, tile.Y - 1);
                if (tileAbove != null && tileAbove.TileId == (int)TileType.Air && tileAbove.PlacedItem == null &&
                    tileAbove.MultiTileOffset == Microsoft.Xna.Framework.Point.Zero && tileAbove.Water == 0 &&
                    random.NextDouble() < TallGrassChance && !IsNearLava(tileAbove))
                {
                    map.SetTile(tileAbove.ChunkId, tileAbove.GlobalId, (int)TileType.TallGrass);
                    changed = true;
                }
            }
            return changed;
        }

        /// <summary>
        /// Removes tall grass that is near lava or does not have a supporting grass block underneath.
        /// </summary>
        private bool CleanupTallGrass(Map.Chunk chunk)
        {
            bool changed = false;
            foreach (var tile in chunk.Tiles)
            {
                if (tile == null || tile.TileId != (int)TileType.TallGrass) continue;

                var tileBelow = map.GetTileAt(tile.X, tile.Y + 1);
                if ((tileBelow != null && tileBelow.TileId != (int)TileType.DirtWithGrass) || IsNearLava(tile))
                {
                    map.SetTileAsAir(tile);
                    changed = true;
                }
            }
            return changed;
        }
    }
}
