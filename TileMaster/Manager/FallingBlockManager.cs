using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.Map;

namespace TileMaster.Manager
{
    /// <summary>
    /// Drops the blocks that can't stay in mid-air, like sand (<see cref="ReferenceTile.Falls"/> in Tiles.json).
    /// </summary>
    /// <remarks>
    /// Like water, only blocks that are awake are looked at: the ones that changed, or that are above something that did.
    /// A column falls as one, a tile per step. Blocks over a chunk that isn't loaded wait for it.
    /// </remarks>
    public class FallingBlockManager
    {
        private const float StepSeconds = 1f / 20f;
        /// <summary>After a slow frame, blocks fall behind instead of making the next frame slow as well.</summary>
        private const int MaxStepsPerUpdate = 3;

        /// <summary>Whether something stands in an area (world pixels). Blocks wait above it instead of burying it, and can't be placed there.</summary>
        public Func<Rectangle, bool> IsAreaInUse { get; set; }

        private readonly Map.Map map;
        private float pendingTime;

        // Global ids. Blocks woken during a step wait for the next one.
        private readonly HashSet<int> awake = new HashSet<int>();
        private readonly HashSet<int> landed = new HashSet<int>();

        public FallingBlockManager(Map.Map map)
        {
            this.map = map;
        }

        /// <summary>Number of blocks that will be looked at in the next step; 0 when all are at rest.</summary>
        public int AwakeCount => awake.Count;

        public static bool Falls(int tileId) => Global.ReferenceTiles[tileId].Falls;

        public void Update(GameTime gameTime)
        {
            pendingTime = Math.Min(pendingTime + (float)gameTime.ElapsedGameTime.TotalSeconds, StepSeconds * MaxStepsPerUpdate);
            while (pendingTime >= StepSeconds)
            {
                pendingTime -= StepSeconds;
                Step();
            }
        }

        /// <summary>Moves every block without support down by one tile.</summary>
        public void Step()
        {
            if (awake.Count == 0) return;

            var current = new List<int>(awake);
            awake.Clear();
            landed.Clear();
            current.Sort((a, b) => b.CompareTo(a)); // from the bottom up

            foreach (int id in current)
            {
                // the whole column above moves along, except what already moved in this step
                for (int above = id; above >= 0 && !landed.Contains(above); above -= map.TilesWide)
                {
                    var tile = map.GetTileByGlobalId(above);
                    if (tile == null || !Falls(tile.TileId)) break;

                    var below = map.GetTileAt(tile.X, tile.Y + 1);
                    if (!CanFallInto(below)) break;
                    if (IsAreaInUse?.Invoke(below.Rectangle) == true)
                    {
                        awake.Add(above);
                        break;
                    }
                    map.DropBlock(tile, below);
                    landed.Add(below.GlobalId);
                }
            }
        }

        /// <summary>Must be called when a tile changes: it may be a block without support, or have been the support of one.</summary>
        public void OnTileChanged(Tile tile)
        {
            Wake(tile.X, tile.Y);
            Wake(tile.X, tile.Y - 1);
        }

        /// <summary>Wakes the blocks without support in a chunk that was just loaded, and the ones right above it.</summary>
        /// <param name="chunkIndex">0-based chunk index</param>
        public void WakeChunk(int chunkIndex)
        {
            int size = Global.ChunkSize;
            int left = chunkIndex % map.ChunksPerRow * size;
            int top = chunkIndex / map.ChunksPerRow * size;
            for (int y = top - 1; y < top + size; y++)
            {
                for (int x = left; x < left + size; x++)
                {
                    if (CanFallInto(map.GetTileAt(x, y + 1))) Wake(x, y);
                }
            }
        }

        /// <summary>Forgets which blocks are awake, for maps known to be at rest.</summary>
        public void Sleep() => awake.Clear();

        private void Wake(int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            if (tile != null && Falls(tile.TileId)) awake.Add(tile.GlobalId);
        }

        /// <summary>
        /// Whether a tile is too weak to hold a block. Trunks, cacti, platforms and furniture hold it; plants, leaves, decorations and
        /// torches don't, or a torch could hang from the same block it holds.
        /// </summary>
        private static bool CanFallInto(Tile tile)
        {
            if (DecorationKind.IsDecoration(tile?.TileId)) return true;
            if (tile == null || tile.IsSolid || PlatformHelper.IsPlatform(tile) || tile.MultiTileOffset != Point.Zero) return false;
            if (tile.PlacedItem != null && !tile.PlacedItem.AttachesToBlocks) return false;
            return !TreeSpecies.IsTrunk(tile.TileId) && tile.TileId != (int)TileType.Cactus;
        }
    }
}
