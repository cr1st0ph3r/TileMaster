using System;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Map
{
    public static class FeatureGenerator
    {
        /// <summary>How far to the right of the given tile a tree is planted, so it does not grow on the player.</summary>
        private const int PlantingOffset = 3;

        /// <summary>How far up and down to look for the ground.</summary>
        private const int GroundSearchRange = 12;

        /// <summary>How many tiles a trunk can extend down to reach uneven ground.</summary>
        private const int MaxFoundationDepth = 4;

        /// <summary>Random shapes tried before giving up on a spot with little headroom.</summary>
        private const int MaxAttempts = 12;

        /// <summary>
        /// Grows a random tree near a tile, on the closest dirt or grass surface (see <see cref="TreeBlueprint"/>).
        /// Only air, tall grass and saplings are replaced, and only in chunks that are loaded.
        /// </summary>
        /// <param name="chunkId">1-based chunk ID</param>
        /// <param name="globalId">Global tile ID</param>
        /// <returns>True if a tree was planted; false if there is no soil or not enough room.</returns>
        public static bool GrowTree(Map map, int chunkId, int globalId, Random random = null)
        {
            if (map.GetChunk(chunkId) == null) return false;

            int x = globalId % Global.MapWidth + PlantingOffset;
            int y = globalId / Global.MapWidth;
            return FindGround(map, x, ref y) && PlantTree(map, x, y, random ?? Game.rnd);
        }

        /// <summary>
        /// Plants a random tree whose trunk starts at (<paramref name="x"/>, <paramref name="y"/>), the free tile above the soil.
        /// </summary>
        public static bool PlantTree(Map map, int x, int y, Random random)
        {
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                if (TryPlant(map, x, y, TreeBlueprint.Create(random))) return true;
            }
            return false;
        }

        /// <summary>
        /// Plants a given tree if its trunk stands on soil, away from other trunks and with enough headroom.
        /// </summary>
        public static bool TryPlant(Map map, int x, int y, TreeBlueprint tree)
        {
            for (int column = 0; column < tree.TrunkWidth; column++)
            {
                if (!HasGroundBelow(map, x + column, y)) return false;
                for (int row = 0; row < tree.Height; row++)
                {
                    var tile = map.GetTileAt(x + column, y - row);
                    // the crowns of neighbouring trees may overlap
                    if (!IsFree(tile) && tile?.TileId != (int)TileType.TreeLeaf) return false;
                }
            }
            if (map.GetTileAt(x - 1, y)?.TileId == (int)TileType.TreeTrunk ||
                map.GetTileAt(x + tree.TrunkWidth, y)?.TileId == (int)TileType.TreeTrunk)
            {
                return false;
            }

            foreach (var p in tree.Wood) Place(map, x + p.X, y + p.Y, TileType.TreeTrunk);
            for (int column = 0; column < tree.TrunkWidth; column++)
            {
                for (int below = y + 1; IsFree(map.GetTileAt(x + column, below)); below++)
                    Place(map, x + column, below, TileType.TreeTrunk);
            }
            foreach (var p in tree.Leaves) Place(map, x + p.X, y + p.Y, TileType.TreeLeaf);
            return true;
        }

        /// <summary>Moves <paramref name="y"/> to the free tile right above the closest soil in the column.</summary>
        private static bool FindGround(Map map, int x, ref int y)
        {
            for (int distance = 0; distance <= GroundSearchRange; distance++)
            {
                foreach (int candidate in new[] { y + distance, y - distance })
                {
                    if (IsFree(map.GetTileAt(x, candidate)) && IsSoil(map.GetTileAt(x, candidate + 1)))
                    {
                        y = candidate;
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool HasGroundBelow(Map map, int x, int y)
        {
            for (int depth = 1; depth <= MaxFoundationDepth; depth++)
            {
                var tile = map.GetTileAt(x, y + depth);
                if (IsSoil(tile)) return true;
                if (!IsFree(tile)) return false;
            }
            return false;
        }

        private static void Place(Map map, int x, int y, TileType type)
        {
            var tile = map.GetTileAt(x, y);
            bool trunkThroughLeaves = type == TileType.TreeTrunk && tile?.TileId == (int)TileType.TreeLeaf;
            if (IsFree(tile) || trunkThroughLeaves) map.SetTile(tile.ChunkId, tile.GlobalId, (int)type);
        }

        private static bool IsFree(Tile tile) =>
            tile != null && tile.PlacedItem == null && tile.MultiTileOffset == Point.Zero &&
            (tile.TileId == (int)TileType.Air || tile.TileId == (int)TileType.TallGrass || tile.TileId == (int)TileType.Sapling);

        private static bool IsSoil(Tile tile) =>
            tile != null && (tile.TileId == (int)TileType.Dirt || tile.TileId == (int)TileType.DirtWithGrass);
    }
}
