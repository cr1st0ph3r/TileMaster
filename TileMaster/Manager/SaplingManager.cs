using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;

namespace TileMaster.Manager
{
    /// <summary>
    /// Turns saplings into trees, sprouts into grown plants, and planted segments of cactus into whole ones, once enough time has passed. The time also
    /// passes for those in chunks that are
    /// not loaded; those grow as soon as the player comes back.
    /// </summary>
    public class SaplingManager
    {
        /// <summary>Seconds a sapling takes to grow. Each one takes a random time in between.</summary>
        public const double MinGrowTime = 300, MaxGrowTime = 600;

        /// <summary>Seconds until a sapling without enough room for a tree tries again.</summary>
        public const double RetryTime = 10;

        // More than any tree reaches from its foot, except for the height of the giant ones
        private const int TreeReach = 16;
        private const int TreeHeight = 30;

        private const double UpdateInterval = 1;

        private readonly Map.Map map;
        private readonly Random random;
        private double elapsed;

        /// <summary>Seconds left for each sapling, sprout or planted cactus, by the global id of its tile.</summary>
        public Dictionary<int, double> TimeLeft { get; set; } = new Dictionary<int, double>();

        public SaplingManager(Map.Map map, Random random = null)
        {
            this.map = map;
            this.random = random ?? new Random();
        }

        /// <summary>Starts or stops counting the time of a tile. Must be called for every tile that changes.</summary>
        public void OnTileChanged(Tile tile)
        {
            if (TreeSpecies.IsSapling(tile.TileId)) Plant(tile);
            else if (PlantSpecies.FromSprout(tile.TileId) is PlantSpecies plant) Plant(tile, plant.MinGrowTime, plant.MaxGrowTime);
            // Other cacti don't grow, so the planted ones are added with Plant
            else if (tile.TileId != (int)TileType.Cactus) TimeLeft.Remove(tile.GlobalId);
        }

        /// <summary>Starts counting the time of a sapling or a segment of cactus, unless it already is.</summary>
        public void Plant(Tile tile) => Plant(tile, MinGrowTime, MaxGrowTime);

        private void Plant(Tile tile, double minTime, double maxTime) =>
            TimeLeft.TryAdd(tile.GlobalId, minTime + random.NextDouble() * (maxTime - minTime));

        public void Update(double seconds)
        {
            elapsed += seconds;
            if (elapsed < UpdateInterval) return;

            foreach (int id in TimeLeft.Keys.ToList())
            {
                TimeLeft[id] -= elapsed;
                if (TimeLeft[id] > 0) continue;

                int x = id % map.TilesWide, y = id / map.TilesWide;
                if (map.GetTileAt(x, y) is Tile sprout && PlantSpecies.FromSprout(sprout.TileId) is PlantSpecies plant)
                {
                    // Like a sapling, the sprout is removed from the list when it is replaced
                    map.SetTile(sprout, (int)plant.Grown);
                    continue;
                }
                if (!IsAreaLoaded(x, y)) continue;

                // A planted tree replaces the sapling, which removes it from the list
                int tileId = map.GetTileAt(x, y).TileId;
                if (tileId == (int)TileType.Cactus)
                {
                    if (FeatureGenerator.PlantCactus(map, x, y, random)) TimeLeft.Remove(id);
                    else TimeLeft[id] = RetryTime;
                }
                else if (!TreeSpecies.IsSapling(tileId)) TimeLeft.Remove(id);
                else if (!FeatureGenerator.PlantTree(map, x, y, random, TreeSpecies.FromSapling(tileId))) TimeLeft[id] = RetryTime;
            }
            elapsed = 0;
        }

        /// <summary>Whether a whole tree fits in the loaded chunks; the rest of it would be cut off.</summary>
        private bool IsAreaLoaded(int x, int y)
        {
            int height = map.GetTileAt(x, y + 1)?.TileId == (int)TileType.DarkForestGrass ? TreeBlueprint.MaxGiantHeight : TreeHeight;
            foreach (int column in new[] { x - TreeReach, x, x + TreeReach })
            {
                foreach (int row in new[] { y - height, y - height / 2, y, y + 1 })
                {
                    int insideX = Math.Clamp(column, 0, map.TilesWide - 1), insideY = Math.Clamp(row, 0, map.TilesHigh - 1);
                    if (map.GetTileAt(insideX, insideY) == null) return false;
                }
            }
            return true;
        }
    }
}
