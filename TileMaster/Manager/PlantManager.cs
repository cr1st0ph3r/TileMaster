using System;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;

namespace TileMaster.Manager
{
    /// <summary>
    /// Makes wild plants (<see cref="PlantSpecies"/>) appear, so that those the player collects are replaced over time. They
    /// also grow in place of tall grass, which would soon leave them no room, but keep away from each other.
    /// </summary>
    public class PlantManager
    {
        /// <summary>No plant appears with another one this many tiles away or less, diagonals included. Planted ones count too.</summary>
        public const int Spacing = 12;

        private readonly Map.Map map;
        private readonly Random random;

        /// <summary>Multiplies the <see cref="PlantSpecies.SpawnChance"/> of every species.</summary>
        public double SpawnRate { get; set; } = 1;

        public PlantManager(Map.Map map, Random random = null)
        {
            this.map = map;
            this.random = random ?? new Random();
        }

        /// <summary>Runs one tick on a chunk: new plants appear, and those in lava burn.</summary>
        /// <param name="chunkId">1-based chunk ID</param>
        /// <param name="ticks">How many ticks this one counts as. The chances are those of all of them.</param>
        /// <returns>True if any tile changed.</returns>
        public bool GrowPlants(int chunkId, double ticks = 1)
        {
            var chunk = map.GetChunk(chunkId);
            if (chunk?.Tiles == null) return false;

            var chances = Array.ConvertAll(PlantSpecies.All, species => GrowthManager.GetChance(Math.Min(1, species.SpawnChance * SpawnRate), ticks));
            bool changed = false;
            foreach (var tile in chunk.Tiles)
            {
                if (tile == null) continue;
                if (tile.Water > 0 && tile.IsLava && PlantSpecies.IsPlant(tile.TileId))
                {
                    map.SetTileAsAir(tile);
                    changed = true;
                    continue;
                }
                if (!tile.IsSolid || map.GetTileAt(tile.X, tile.Y - 1)?.IsSolid != false) continue;

                for (int i = 0; i < chances.Length; i++)
                {
                    if (PlantSpecies.All[i].GrowsOn(tile.TileId) && random.NextDouble() < chances[i]) changed |= TrySpawn(tile, PlantSpecies.All[i]);
                }
            }
            return changed;
        }

        /// <summary>
        /// Puts the first wild plants in a new world. Must be called when the map has all its chunks and its slopes, and before it is saved.
        /// </summary>
        /// <param name="random">Decides where, so that a seed always gives the same world.</param>
        /// <param name="reserved">Columns where none appears on the surface, see <see cref="StructureGenerator.GetReservedColumns"/>.</param>
        /// <returns>The number of plants.</returns>
        public int PlantWorld(Random random, bool[] reserved = null)
        {
            int planted = 0;
            for (int y = 1; y < map.TilesHigh; y++)
            {
                for (int x = 0; x < map.TilesWide; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (tile == null || !tile.IsSolid) continue;
                    foreach (var species in PlantSpecies.All)
                    {
                        if (!species.GrowsOn(tile.TileId) || random.NextDouble() >= species.WorldChance) continue;
                        if (reserved?[x] == true && map.GetLayer(y) == Layer.Surface) continue;
                        if (TrySpawn(tile, species)) planted++;
                    }
                }
            }
            return planted;
        }

        /// <summary>Puts a grown plant over a block, if there is room for it and no other one near.</summary>
        private bool TrySpawn(CollisionTile ground, PlantSpecies species)
        {
            if (ground.IsSlope || !species.IsWildIn(map.GetLayer(ground.Y))) return false;

            var tile = map.GetTileAt(ground.X, ground.Y - 1);
            if (tile == null || (tile.TileId != (int)TileType.Air && !GrassManager.IsTallGrass(tile.TileId))) return false;
            if (tile.PlacedItem != null || tile.MultiTileOffset != Point.Zero || tile.Water > 0) return false;
            if (map.grass.IsNearLava(tile) || !IsAlone(tile)) return false;

            map.SetTile(tile, (int)species.Grown);
            return true;
        }

        /// <summary>False also if part of the area is not loaded, where there could be another plant.</summary>
        private bool IsAlone(Tile tile)
        {
            for (int y = Math.Max(0, tile.Y - Spacing); y <= Math.Min(map.TilesHigh - 1, tile.Y + Spacing); y++)
            {
                for (int x = Math.Max(0, tile.X - Spacing); x <= Math.Min(map.TilesWide - 1, tile.X + Spacing); x++)
                {
                    var other = map.GetTileAt(x, y);
                    if (other == null || PlantSpecies.IsPlant(other.TileId)) return false;
                }
            }
            return true;
        }
    }
}
