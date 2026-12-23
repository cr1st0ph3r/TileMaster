using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Manager;

namespace TileMaster.WorldGeneration
{
    /// <summary>
    /// The tiles water would fill up to a certain row. It includes everything that is connected below that row,
    /// however winding, so a lake never starts to flow once the game runs.
    /// </summary>
    public sealed class Lake
    {
        /// <summary>The surface sits a bit lower than the ground around it.</summary>
        private const ushort SurfaceWater = WaterManager.Full * 3 / 4;

        /// <summary>Row of the surface.</summary>
        public int Waterline { get; }
        public IReadOnlyList<(int X, int Y)> Tiles { get; }

        private Lake(int waterline, List<(int X, int Y)> tiles)
        {
            Waterline = waterline;
            Tiles = tiles;
        }

        /// <summary>Finds the lake that would form around an open tile.</summary>
        /// <returns>Null if it would be larger than <paramref name="maxSize"/>, run into another lake or leave the map.</returns>
        public static Lake Find(WorldGenContext context, int x, int y, int waterline, int maxSize)
        {
            if (y < waterline || !IsOpen(context, x, y)) return null;

            var tiles = new List<(int X, int Y)> { (x, y) };
            var visited = new HashSet<(int X, int Y)> { (x, y) };
            for (int i = 0; i < tiles.Count; i++)
            {
                var (tileX, tileY) = tiles[i];
                if (tiles.Count > maxSize || context.Water[tileX, tileY] > 0) return null;
                if (tileX == 0 || tileX == context.Width - 1 || tileY == context.Height - 1) return null;

                foreach (var next in new[] { (X: tileX - 1, Y: tileY), (X: tileX + 1, Y: tileY), (X: tileX, Y: tileY + 1), (X: tileX, Y: tileY - 1) })
                {
                    if (next.Y >= waterline && IsOpen(context, next.X, next.Y) && visited.Add(next)) tiles.Add(next);
                }
            }
            return new Lake(waterline, tiles);
        }

        /// <summary>
        /// Lets water run from an open tile to the closest low point and raises it from there as far as the limits allow.
        /// </summary>
        /// <param name="top">The surface is never above this row.</param>
        /// <returns>Null if not even the bottom can be filled.</returns>
        public static Lake FindDeepest(WorldGenContext context, int x, int y, int maxDepth, int maxSize, int top = 1)
        {
            (x, y) = RunDownhill(context, x, y);
            Lake deepest = null;
            for (int waterline = y; waterline > y - maxDepth && waterline >= top; waterline--)
            {
                var lake = Find(context, x, y, waterline, maxSize);
                if (lake == null) break;
                deepest = lake;
            }
            return deepest;
        }

        public void Fill(WorldGenContext context, bool lava = false)
        {
            foreach (var (x, y) in Tiles)
            {
                context.Water[x, y] = y == Waterline ? SurfaceWater : WaterManager.Full;
                context.Lava[x, y] = lava;
            }
        }

        private static (int X, int Y) RunDownhill(WorldGenContext context, int x, int y)
        {
            const int Reach = 30; // how far along flat ground water looks for a way down
            while (true)
            {
                while (IsOpen(context, x, y + 1)) y++;

                int step = 0;
                for (int distance = 1, left = 1, right = 1; distance <= Reach && step == 0 && left + right > 0; distance++)
                {
                    if (left > 0 && !IsOpen(context, x - distance, y)) left = 0;
                    if (right > 0 && !IsOpen(context, x + distance, y)) right = 0;
                    if (left > 0 && IsOpen(context, x - distance, y + 1)) step = -distance;
                    else if (right > 0 && IsOpen(context, x + distance, y + 1)) step = distance;
                }
                if (step == 0) return (x, y);
                x += step;
            }
        }

        private static bool IsOpen(WorldGenContext context, int x, int y) =>
            context.Contains(x, y) && context.Tiles[x, y] == (int)TileType.Air;
    }
}
