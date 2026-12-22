using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using TileMaster.Entity.Tiles;

namespace TileMaster.Manager
{
    /// <summary>
    /// Moves the water of the loaded chunks. Water is not a block: every tile holds an amount
    /// (<see cref="CollisionTile.Water"/>), so it can share a tile with slopes, plants or placed items.
    /// </summary>
    /// <remarks>
    /// Each step a tile first gives what it can to the tile below, then evens out with the ones at its sides.
    /// Only tiles that are awake are looked at. Water falls asleep when it has nowhere to go, and
    /// <see cref="Wake"/> is called for the tiles around anything that changes, so lakes at rest cost nothing.
    /// There is no pressure: water never rises, not even at the other end of a U-shaped tunnel.
    /// </remarks>
    public class WaterManager
    {
        /// <summary>The amount in a full tile. Much finer than a pixel, so still water looks level even in wide lakes.</summary>
        public const ushort Full = 4096;

        /// <summary>One pixel. Less than this dries up once it stops, instead of leaving a film everywhere.</summary>
        public const ushort MinDepth = 256;

        private const float StepSeconds = 1f / 30f;
        /// <summary>After a slow frame, water falls behind instead of making the next frame slow as well.</summary>
        private const int MaxStepsPerUpdate = 3;

        private readonly Map.Map map;
        private float pendingTime;
        private bool leftFirst;

        // Global ids. Tiles woken during a step wait for the next one.
        private HashSet<int> awake = new HashSet<int>();
        private readonly List<int> current = new List<int>();

        public WaterManager(Map.Map map)
        {
            this.map = map;
        }

        /// <summary>Number of tiles that will be looked at in the next step; 0 when all water is at rest.</summary>
        public int AwakeCount => awake.Count;

        public void Update(GameTime gameTime)
        {
            pendingTime = Math.Min(pendingTime + (float)gameTime.ElapsedGameTime.TotalSeconds, StepSeconds * MaxStepsPerUpdate);
            while (pendingTime >= StepSeconds)
            {
                pendingTime -= StepSeconds;
                Step();
            }
        }

        /// <summary>Moves all awake water once.</summary>
        public void Step()
        {
            if (awake.Count == 0) return;

            current.Clear();
            current.AddRange(awake);
            awake.Clear();

            // From the bottom up, so a falling column moves as one. The horizontal direction alternates to not favor a side.
            leftFirst = !leftFirst;
            int width = Global.MapWidth;
            bool ascending = leftFirst;
            current.Sort((a, b) =>
            {
                int rows = (b / width).CompareTo(a / width);
                return rows != 0 ? rows : ascending ? a.CompareTo(b) : b.CompareTo(a);
            });

            foreach (int id in current) Flow(map.GetTileByGlobalId(id));
        }

        private void Flow(CollisionTile tile)
        {
            if (tile == null || tile.Water == 0) return;

            bool moved = false;
            var below = map.GetTileAt(tile.X, tile.Y + 1);
            if (AreConnected(tile, below, Side.Bottom))
            {
                int amount = Math.Min(tile.Water, Full - below.Water);
                if (amount > 0)
                {
                    Move(tile, below, amount);
                    moved = true;
                }
            }

            moved |= LevelWith(tile, leftFirst ? Side.Left : Side.Right);
            moved |= LevelWith(tile, leftFirst ? Side.Right : Side.Left);

            if (!moved && tile.Water < MinDepth && tile.Water > 0) SetWater(tile, 0);
        }

        /// <summary>Gives half of the difference to the tile at one side, if that one has less.</summary>
        private bool LevelWith(CollisionTile tile, Side side)
        {
            var other = map.GetTileAt(tile.X + (side == Side.Left ? -1 : 1), tile.Y);
            if (!AreConnected(tile, other, side)) return false;

            int amount = (tile.Water - other.Water) / 2;
            if (amount <= 0) return false;

            // Don't spread over dry ground thinner than what dries up
            if (other.Water == 0 && amount < MinDepth && !(map.GetTileAt(other.X, other.Y + 1)?.Water > 0)) return false;

            Move(tile, other, amount);
            return true;
        }

        private void Move(CollisionTile from, CollisionTile to, int amount)
        {
            SetWater(from, from.Water - amount);
            SetWater(to, to.Water + amount);
        }

        /// <summary>Changes the amount of water in a tile and wakes the water around it.</summary>
        public void SetWater(CollisionTile tile, int amount)
        {
            ushort water = CanHoldWater(tile) ? (ushort)Math.Clamp(amount, 0, Full) : (ushort)0;
            if (water == tile.Water) return;

            tile.Water = water;
            var chunk = map.GetChunk(tile.ChunkId);
            if (chunk != null)
            {
                chunk.HasBeenModified = true;
                if (water > 0) chunk.HasWater = true;
            }
            Wake(tile.X, tile.Y);
        }

        /// <summary>Must be called when the block of a tile changes: it may push its water away or open a way for the one around it.</summary>
        public void OnTileChanged(CollisionTile tile)
        {
            if (!CanHoldWater(tile)) SetWater(tile, 0);
            Wake(tile.X, tile.Y);
        }

        /// <summary>Makes the water in a tile and at its four sides look for a way to flow again.</summary>
        public void Wake(int x, int y)
        {
            WakeTile(x, y);
            WakeTile(x, y - 1);
            WakeTile(x, y + 1);
            WakeTile(x - 1, y);
            WakeTile(x + 1, y);
        }

        /// <summary>
        /// Wakes the water of a chunk that was just loaded and the one next to it, which could not flow into it until now.
        /// </summary>
        /// <param name="chunkIndex">0-based chunk index</param>
        public void WakeChunk(int chunkIndex)
        {
            int size = Global.ChunkSize;
            int left = chunkIndex % map.ChunksPerRow * size;
            int top = chunkIndex / map.ChunksPerRow * size;
            for (int y = top - 1; y <= top + size; y++)
            {
                for (int x = left - 1; x <= left + size; x++) WakeTile(x, y);
            }
        }

        /// <summary>Forgets which tiles are awake, for maps whose water is known to be at rest.</summary>
        public void Sleep() => awake.Clear();

        private void WakeTile(int x, int y)
        {
            if (map.GetTileAt(x, y)?.Water > 0) awake.Add(y * Global.MapWidth + x);
        }

        #region Shape of the tiles
        private enum Side { Top, Right, Bottom, Left }

        public static bool CanHoldWater(Tile tile) => !tile.IsSolid || tile.IsSlope;

        /// <summary>Whether water can go from a tile to the one at the given side. Tiles that aren't loaded hold it back.</summary>
        private static bool AreConnected(CollisionTile tile, CollisionTile other, Side side) =>
            other != null && IsOpen(tile, side) && IsOpen(other, (Side)(((int)side + 2) % 4));

        /// <summary>Slopes are closed on the two sides they fill: right and bottom at first (/), and turning clockwise from there.</summary>
        private static bool IsOpen(Tile tile, Side side)
        {
            if (!tile.IsSolid) return true;
            if (!tile.IsSlope) return false;
            return side != (Side)(((int)Side.Right + tile.SlopeRotation) % 4) && side != (Side)(((int)Side.Bottom + tile.SlopeRotation) % 4);
        }
        #endregion
    }
}
