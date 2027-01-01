using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;

namespace TileMaster.Map
{
    public static class FeatureGenerator
    {
        /// <summary>How far to the right of the given tile a tree is planted, so it does not grow on the player.</summary>
        private const int PlantingOffset = 3;

        /// <summary>How far up and down to look for the ground.</summary>
        private const int GroundSearchRange = 12;

        /// <summary>One in so many trees of the dark forest is no bigger than those elsewhere.</summary>
        private const int TreesPerSmallOne = 5;

        /// <summary>How many tiles a trunk can extend down to reach uneven ground.</summary>
        private const int MaxFoundationDepth = 4;

        /// <summary>Random shapes tried before giving up on a spot with little headroom.</summary>
        private const int MaxAttempts = 12;

        /// <summary>Shapes of a giant tree tried before settling for a smaller tree, where others stand close or the ceiling is low.</summary>
        private const int GiantAttempts = 24;

        /// <summary>
        /// Grows a random tree near a tile, on the closest dirt, grass, sand, snow, void, ash or dark forest surface (see <see cref="TreeBlueprint"/>).
        /// Only air, tall grass, vines and saplings are replaced, and only in chunks that are loaded.
        /// </summary>
        /// <param name="chunkId">1-based chunk ID</param>
        /// <param name="globalId">Global tile ID</param>
        /// <returns>True if a tree was planted; false if there is no soil or not enough room.</returns>
        public static bool GrowTree(Map map, int chunkId, int globalId, Random random = null)
        {
            if (map.GetChunk(chunkId) == null) return false;

            int x = globalId % map.TilesWide + PlantingOffset;
            int y = globalId / map.TilesWide;
            return FindGround(map, x, ref y) && PlantTree(map, x, y, random ?? Random.Shared);
        }

        /// <summary>
        /// Plants a random tree, a palm if it is on sand, a pine covered in snow if it is on snow, a dead tree if it is in the void a burning one if it is on ash and most likely a giant one if it is in the dark forest, whose trunk starts at (<paramref name="x"/>, <paramref name="y"/>), the free tile above the soil.
        /// </summary>
        /// <param name="species">One of the <see cref="TreeSpecies.Ipes"/>, <see cref="TreeSpecies.Fungal"/>, any of the <see cref="TreeSpecies.Crystals"/>, which take the color of the ground, or null for the common trees.</param>
        public static bool PlantTree(Map map, int x, int y, Random random, TreeSpecies species = null)
        {
            species ??= TreeSpecies.Common;
            int? soil = map.GetTileAt(x, y + 1)?.TileId;
            if (species == TreeSpecies.Common && soil == (int)TileType.Snow) species = TreeSpecies.SnowyPine;
            if (species == TreeSpecies.Common && soil == (int)TileType.Sand) species = TreeSpecies.Palm;
            if (species == TreeSpecies.Common && soil is (int)TileType.VoidGrass or (int)TileType.VoidDirt) species = TreeSpecies.Void;
            if (species == TreeSpecies.Common && soil is (int)TileType.AshGrass or (int)TileType.Ash) species = TreeSpecies.Ash;
            if (species == TreeSpecies.Common && soil == (int)TileType.DarkForestGrass) species = TreeSpecies.Giant;
            if (species.IsCrystal) species = TreeSpecies.FromQuartz(soil) ?? species;
            TreeShape? shape = species == TreeSpecies.SnowyPine ? TreeShape.Pine
                : species == TreeSpecies.Fungal ? TreeShape.Mushroom
                : species == TreeSpecies.Palm ? TreeShape.Palm
                : species == TreeSpecies.Void ? TreeShape.Dead
                : species == TreeSpecies.Ash ? TreeShape.Burning
                : species.IsCrystal ? TreeShape.Crystal
                : species == TreeSpecies.Giant ? (random.Next(TreesPerSmallOne) == 0 ? null : TreeShape.Giant)
                : species != TreeSpecies.Common ? TreeShape.Ipe : null;
            int giantAttempts = shape == TreeShape.Giant ? GiantAttempts : 0;
            for (int attempt = 0; attempt < giantAttempts + MaxAttempts; attempt++)
            {
                if (shape == TreeShape.Giant && attempt == giantAttempts) shape = null;
                var tree = shape.HasValue ? TreeBlueprint.Create(shape.Value, random) : TreeBlueprint.Create(random);
                // Their branches reach so far that those of two trees would grow into one lump of wood
                bool tangled = species == TreeSpecies.Giant && tree.Wood.Any(p => TouchesTrunk(map, x + p.X, y + p.Y));
                if (!tangled && TryPlant(map, x, y, tree, species)) return true;
            }
            return false;
        }

        /// <summary>
        /// Plants a given tree if its trunk stands on soil, away from other trunks and with enough headroom.
        /// </summary>
        public static bool TryPlant(Map map, int x, int y, TreeBlueprint tree, TreeSpecies species = null)
        {
            species ??= TreeSpecies.Common;
            for (int column = 0; column < tree.TrunkWidth; column++)
            {
                if (!HasGroundBelow(map, x + column, y, species)) return false;
                for (int row = 0; row < tree.Height; row++)
                {
                    var tile = map.GetTileAt(x + column, y - row);
                    // the crowns of neighbouring trees may overlap
                    if (!IsFree(tile) && !TreeSpecies.IsLeaf(tile?.TileId)) return false;
                }
            }
            if (TreeSpecies.IsTrunk(map.GetTileAt(x - 1, y)?.TileId) ||
                TreeSpecies.IsTrunk(map.GetTileAt(x + tree.TrunkWidth, y)?.TileId))
            {
                return false;
            }

            // A ceiling may cut off some leaves, but half a cap or half a crystal looks broken
            if ((species == TreeSpecies.Fungal || species.IsCrystal) && !tree.Leaves.Concat(tree.Wood).All(p => IsFree(map.GetTileAt(x + p.X, y + p.Y)))) return false;

            foreach (var p in tree.Wood) Place(map, x + p.X, y + p.Y, species.Trunk);
            for (int column = 0; column < tree.TrunkWidth; column++)
            {
                for (int below = y + 1; IsFree(map.GetTileAt(x + column, below)); below++)
                    Place(map, x + column, below, species.Trunk);
            }
            foreach (var p in tree.Leaves) Place(map, x + p.X, y + p.Y, species.Leaf);
            return true;
        }

        /// <summary>
        /// Plants a cactus with up to two arms on sand. Its stem starts at (<paramref name="x"/>, <paramref name="y"/>),
        /// the tile above it, which must be free or a single segment of cactus.
        /// </summary>
        /// <returns>False, without changing anything, if there is no sand or not enough room.</returns>
        public static bool PlantCactus(Map map, int x, int y, Random random)
        {
            if (map.GetTileAt(x, y + 1)?.TileId != (int)TileType.Sand) return false;

            int height = random.Next(3, 8);
            var tiles = new List<Point>();
            for (int row = 0; row < height; row++) tiles.Add(new Point(x, y - row));
            foreach (int side in new[] { -1, 1 })
            {
                if (height < 4 || random.Next(3) == 0) continue;
                int arm = random.Next(2, height - 1), tip = random.Next(arm + 1, height + 1);
                tiles.Add(new Point(x + side, y - arm));
                for (int row = arm; row <= tip; row++) tiles.Add(new Point(x + side * 2, y - row));
            }

            bool IsOpen(Point p)
            {
                var tile = map.GetTileAt(p.X, p.Y);
                bool isSegment = p == tiles[0] && tile?.TileId == (int)TileType.Cactus;
                return isSegment || (IsFree(tile) && !TreeSpecies.IsSapling(tile.TileId));
            }
            if (!tiles.TrueForAll(IsOpen)) return false;
            foreach (var p in tiles) Place(map, p.X, p.Y, TileType.Cactus);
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

        /// <summary>Whether there is wood of a tree at a position or right next to it.</summary>
        private static bool TouchesTrunk(Map map, int x, int y)
        {
            for (int i = 0; i < 9; i++)
            {
                if (TreeSpecies.IsTrunk(map.GetTileAt(x + i % 3 - 1, y + i / 3 - 1)?.TileId)) return true;
            }
            return false;
        }

        private static bool HasGroundBelow(Map map, int x, int y, TreeSpecies species)
        {
            for (int depth = 1; depth <= MaxFoundationDepth; depth++)
            {
                var tile = map.GetTileAt(x, y + depth);
                if (tile != null && species.StandsOn(tile.TileId)) return true;
                if (!IsFree(tile)) return false;
            }
            return false;
        }

        private static void Place(Map map, int x, int y, TileType type)
        {
            var tile = map.GetTileAt(x, y);
            bool trunkThroughLeaves = TreeSpecies.IsTrunk((int)type) && TreeSpecies.IsLeaf(tile?.TileId);
            if (IsFree(tile) || trunkThroughLeaves) map.SetTile(tile.ChunkId, tile.GlobalId, (int)type);
        }

        private static bool IsFree(Tile tile) =>
            tile != null && tile.PlacedItem == null && (DecorationKind.IsDecoration(tile.TileId) || tile.MultiTileOffset == Point.Zero &&
            (tile.TileId == (int)TileType.Air || GrassManager.IsTallGrass(tile.TileId) || VineManager.IsVine(tile) || TreeSpecies.IsSapling(tile.TileId)));

        private static bool IsSoil(Tile tile) => tile != null && TreeSpecies.Common.StandsOn(tile.TileId);
    }
}
