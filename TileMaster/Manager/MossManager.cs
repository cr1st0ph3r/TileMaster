using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Manager
{
    /// <summary>
    /// Spreads and kills cave moss. How it looks is decided by <see cref="Map.MossAutotile"/>.
    /// </summary>
    /// <remarks>
    /// Moss only grows on stone. Unlike grass, it covers floors, walls and ceilings, and neither light nor water matters.
    /// It creeps along the surface of a cave: it moves to one of the 8 blocks around it only if both touch the same open
    /// tile, so it never crosses a wall two or more blocks thick. Moss that no longer touches an open tile turns back to stone.
    /// </remarks>
    public class MossManager
    {
        /// <summary>Every kind of moss. World generation uses them all in equal amounts.</summary>
        public static readonly TileType[] Types =
        {
            TileType.RedMoss, TileType.GreenMoss, TileType.PurpleMoss, TileType.TealMoss, TileType.BlueMoss, TileType.LavaMoss
        };

        private readonly Map.Map map;
        private readonly Random random;

        /// <summary>Chance per tick that a moss block spreads to each stone block it can reach.</summary>
        public double SpreadChance { get; set; } = 0.1;

        public MossManager(Map.Map map, Random random = null)
        {
            this.map = map;
            this.random = random ?? new Random();
        }

        public static bool IsMoss(int tileId) => Array.IndexOf(Types, (TileType)tileId) >= 0;

        /// <summary>Runs one moss tick on a chunk. Moss at its border also spreads to the chunks around it.</summary>
        /// <param name="chunkId">1-based chunk ID</param>
        /// <param name="ticks">How many ticks this one counts as. The chances are those of all of them, but moss still moves one tile.</param>
        /// <returns>True if any tile changed.</returns>
        public bool GrowMoss(int chunkId, double ticks = 1)
        {
            var chunk = map.GetChunk(chunkId);
            if (chunk?.Tiles == null) return false;

            double spreadChance = GrowthManager.GetChance(SpreadChance, ticks);

            // Decide everything from the state at the start of the tick, so moss moves at most one tile per tick
            var changes = new Dictionary<Tile, int>();
            foreach (var tile in chunk.Tiles)
            {
                if (tile == null || !IsMoss(tile.TileId)) continue;

                bool exposed = false, unknown = false;
                var reachable = new HashSet<Tile>();
                foreach (var open in Around(tile.X, tile.Y))
                {
                    if (open == null) unknown = true; // chunk not loaded
                    if (open == null || open.IsSolid) continue;
                    exposed = true;
                    foreach (var stone in Around(open.X, open.Y))
                    {
                        if (stone?.TileId == (int)TileType.Stone &&
                            Math.Abs(stone.X - tile.X) <= 1 && Math.Abs(stone.Y - tile.Y) <= 1) reachable.Add(stone);
                    }
                }

                if (!exposed && !unknown) changes[tile] = (int)TileType.Stone;
                foreach (var stone in reachable)
                {
                    if (random.NextDouble() < spreadChance) changes[stone] = tile.TileId;
                }
            }

            foreach (var (tile, tileId) in changes) map.SetTileKeepingSlope(tile, tileId);
            return changes.Count > 0;
        }

        /// <summary>The 8 tiles around a position that are inside the map. Null for those in chunks that are not loaded.</summary>
        private IEnumerable<Tile> Around(int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if ((dx == 0 && dy == 0) || nx < 0 || ny < 0 || nx >= map.TilesWide || ny >= map.TilesHigh) continue;
                    yield return map.GetTileAt(nx, ny);
                }
            }
        }
    }
}
