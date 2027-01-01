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
    /// Fungal grass and the grass of the dark forest follow the same rules, on mud instead of dirt, but they also grow on the bottom of
    /// blocks, so ceilings get them too. Bare mud gets the one that is next to it.
    /// Void grass follows those of the common grass, on void dirt, and ash grass on ash, but lava does nothing to them: they even grow below it.
    /// None of them turns into another.
    /// </remarks>
    public class GrassManager
    {
        private readonly Map.Map map;
        private readonly Random random;

        private static readonly (int X, int Y)[] Sides = { (0, -1), (-1, 0), (1, 0), (0, 1) };

        /// <summary>Chance per tick that eligible dirt next to grass turns to grass.</summary>
        public double SpreadChance { get; set; } = 0.02;

        /// <summary>Chance per tick that tall grass grows on uncovered grass.</summary>
        public double TallGrassChance { get; set; } = 0.05;

        /// <summary>How far lava kills grass and tall grass, in tiles, diagonals included.</summary>
        public const int LavaRange = 2;

        /// <summary>Whether some kind of grass grows on a block. Two do on mud, so the soil doesn't tell which, see <see cref="GetSoilOf"/>.</summary>
        public static bool IsSoil(int tileId) => (TileType)tileId is TileType.Dirt or TileType.Mud or TileType.VoidDirt or TileType.Ash;

        /// <summary>The block under a kind of grass, or null if the tile is not grass.</summary>
        public static TileType? GetSoilOf(int grassId) => (TileType)grassId switch
        {
            TileType.DirtWithGrass => TileType.Dirt,
            TileType.FungalGrass or TileType.DarkForestGrass => TileType.Mud,
            TileType.VoidGrass => TileType.VoidDirt,
            TileType.AshGrass => TileType.Ash,
            _ => null
        };

        /// <summary>Whether a tile is mud or one of the kinds of grass on it, which also grow on the bottom of blocks.</summary>
        public static bool CoversBottom(int tileId) => (TileType)tileId is TileType.Mud or TileType.FungalGrass or TileType.DarkForestGrass;

        /// <summary>Whether a tile is the soil or one of the plants of the void or the underworld, which lava does not harm.</summary>
        internal static bool IsLavaProof(int tileId) =>
            (TileType)tileId is TileType.VoidDirt or TileType.VoidGrass or TileType.TallVoidGrass or TileType.Ash or TileType.AshGrass or TileType.TallAshGrass;

        public static bool IsGrass(int tileId) => GetSoilOf(tileId) != null;

        /// <summary>Whether a tile is one of the plants that grow over grass, which don't get in the way of anything.</summary>
        public static bool IsTallGrass(int tileId) => (TileType)tileId is TileType.TallGrass or TileType.TallFungalGrass or TileType.TallDarkForestGrass or TileType.TallVoidGrass or TileType.TallAshGrass;

        private static TileType GetTallGrassOf(int grassId) => (TileType)grassId switch
        {
            TileType.FungalGrass => TileType.TallFungalGrass,
            TileType.DarkForestGrass => TileType.TallDarkForestGrass,
            TileType.VoidGrass => TileType.TallVoidGrass,
            TileType.AshGrass => TileType.TallAshGrass,
            _ => TileType.TallGrass
        };

        public GrassManager(Map.Map map, Random random = null)
        {
            this.map = map;
            this.random = random ?? new Random();
        }

        /// <summary>
        /// Runs one grass tick on a chunk: spread, die back, grow and clean up tall grass.
        /// </summary>
        /// <param name="chunkId">1-based chunk ID</param>
        /// <param name="ticks">How many ticks this one counts as. The chances are those of all of them, but grass still moves one tile.</param>
        /// <returns>True if any tile changed.</returns>
        public bool GrowGrass(int chunkId, double ticks = 1)
        {
            var chunk = map.GetChunk(chunkId);
            if (chunk == null || chunk.Tiles == null) return false;

            double spreadChance = GrowthManager.GetChance(SpreadChance, ticks);

            // Decide everything from the state at the start of the tick, so grass moves at most one tile per tick.
            var toGrass = new List<(Tile Tile, TileType Grass)>();
            var toDirt = new List<Tile>();
            foreach (var tile in chunk.Tiles)
            {
                if (tile == null) continue;

                if (IsGrass(tile.TileId))
                {
                    if (IsExposed(tile) == false || IsKilledByLava(tile)) toDirt.Add(tile);
                }
                else if (IsSoil(tile.TileId) &&
                         IsExposed(tile) == true &&
                         FindGrassAround(tile) is TileType grass &&
                         !IsKilledByLava(tile) &&
                         random.NextDouble() < spreadChance)
                {
                    toGrass.Add((tile, grass));
                }
            }

            foreach (var (tile, grass) in toGrass) SetGrass(tile, grass);
            foreach (var tile in toDirt) RemoveGrass(tile);

            bool changed = toGrass.Count > 0 || toDirt.Count > 0;
            changed |= GrowTallGrass(chunk, GrowthManager.GetChance(TallGrassChance, ticks));
            changed |= CleanupTallGrass(chunk);
            return changed;
        }

        /// <summary>Whether grass can be sown on a block: it is the bare soil of that grass, and the grass would live there.</summary>
        public bool CanSow(Tile tile, TileType grass) =>
            GetSoilOf((int)grass) == (TileType)tile.TileId && IsExposed(tile) == true && !IsKilledByLava(tile);

        /// <summary>
        /// Whether the tile touches air (any non-solid tile that isn't under water) on its top, left or right,
        /// or on its bottom if it is one of those that get grass there, see <see cref="CoversBottom"/>. For the grass that lava does not harm, it is as good as air.
        /// Null when it is covered on every side that is known but a side is in a chunk that is not loaded.
        /// </summary>
        private bool? IsExposed(Tile tile)
        {
            bool unknown = false;
            foreach (var (dx, dy) in Sides)
            {
                if (dy > 0 && !CoversBottom(tile.TileId)) continue;
                int x = tile.X + dx, y = tile.Y + dy;
                if (y < 0) return true;                                        // above the map is sky
                if (x < 0 || x >= map.TilesWide || y >= map.TilesHigh) continue; // the other borders of the map count as covered
                var neighbor = map.GetTileAt(x, y);
                if (neighbor == null) { unknown = true; continue; }            // chunk not loaded
                if (!neighbor.IsSolid && (!neighbor.IsSubmerged || (neighbor.IsLava && IsLavaProof(tile.TileId)))) return true;
            }
            return unknown ? null : false;
        }

        /// <summary>The kind of grass that reaches a block of soil from the 8 tiles around it, or null if none of those that grow on it does.</summary>
        private TileType? FindGrassAround(Tile soil)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var neighbor = map.GetTileAt(soil.X + dx, soil.Y + dy);
                    if (neighbor != null && GetSoilOf(neighbor.TileId) == (TileType)soil.TileId) return (TileType)neighbor.TileId;
                }
            }
            return null;
        }

        /// <summary>Whether lava is so close to a kind of grass, or the soil for it, that it can't live there.</summary>
        private bool IsKilledByLava(Tile tile) => !IsLavaProof(tile.TileId) && IsNearLava(tile);

        /// <summary>Whether there is lava in the tile or up to <see cref="LavaRange"/> tiles away. Blocks in between don't matter.</summary>
        internal bool IsNearLava(Tile tile)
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

        /// <summary>Covers a block of soil with a grass that grows on it, keeping its slope.</summary>
        internal void SetGrass(Tile tile, TileType grass) => map.SetTileKeepingSlope(tile, (int)grass);

        /// <summary>Turns grass back into the block under it, keeping its slope.</summary>
        internal void RemoveGrass(Tile tile) => map.SetTileKeepingSlope(tile, (int)GetSoilOf(tile.TileId).Value);

        /// <summary>
        /// Grows tall grass on grass tiles with air above.
        /// </summary>
        private bool GrowTallGrass(Map.Chunk chunk, double chance)
        {
            bool changed = false;
            foreach (var tile in chunk.Tiles)
            {
                if (tile == null || !IsGrass(tile.TileId) || tile.IsSlope) continue;

                var tileAbove = map.GetTileAt(tile.X, tile.Y - 1);
                if (tileAbove != null && tileAbove.TileId == (int)TileType.Air && tileAbove.PlacedItem == null &&
                    tileAbove.MultiTileOffset == Microsoft.Xna.Framework.Point.Zero && tileAbove.Water == 0 &&
                    random.NextDouble() < chance && (IsLavaProof(tile.TileId) || !IsNearLava(tileAbove)))
                {
                    map.SetTile(tileAbove.ChunkId, tileAbove.GlobalId, (int)GetTallGrassOf(tile.TileId));
                    changed = true;
                }
            }
            return changed;
        }

        /// <summary>
        /// Removes tall grass that is near lava or does not have a full grass block of its kind underneath. Over a slope it would float.
        /// </summary>
        private bool CleanupTallGrass(Map.Chunk chunk)
        {
            bool changed = false;
            foreach (var tile in chunk.Tiles)
            {
                if (tile == null || !IsTallGrass(tile.TileId)) continue;

                var tileBelow = map.GetTileAt(tile.X, tile.Y + 1);
                if ((tileBelow != null && (tileBelow.IsSlope || !IsGrass(tileBelow.TileId) || (int)GetTallGrassOf(tileBelow.TileId) != tile.TileId)) || IsKilledByLava(tile))
                {
                    map.SetTileAsAir(tile);
                    changed = true;
                }
            }
            return changed;
        }
    }
}
