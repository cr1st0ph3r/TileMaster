using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Turns the rock around the chambers of <see cref="FungalChamberPass"/> into mud covered with fungal grass. It follows the
    /// tunnels around each one for a while, and the mud gets thinner towards their ends.
    /// Must run after the water and the lava, where the grass does not grow, and before the ores, which are only in stone.
    /// </summary>
    public class FungalPass : IWorldGenPass
    {
        public string Name => "Spreading fungi";

        /// <summary>How far it follows the caves from the sides of the chamber, in steps.</summary>
        private const int MinReach = 50;
        private const int MaxReach = 80;

        /// <summary>Thickness of the mud around the caves.</summary>
        private const float MinThickness = 4;
        private const float MaxThickness = 12;

        /// <summary>Rows below the ground level, where the layer of the caverns starts with some room to spare.</summary>
        internal const int MinDepth = 55;

        private static readonly (int X, int Y)[] Sides = { (0, -1), (1, 0), (0, 1), (-1, 0) };

        /// <summary>Open tiles left around the ledges, so the player fits everywhere.</summary>
        private const int LedgeGap = 5;
        private const int LedgeAttempts = 60;

        public void Apply(WorldGenContext context, Random random)
        {
            foreach (var chamber in context.FungalCaverns)
            {
                PlaceLedges(context, chamber, random);
                Spread(context, chamber, chamber.RadiusX + random.Next(MinReach, MaxReach + 1), random.Next());
            }
        }

        /// <summary>Leaves a few pieces of ground in mid-air, which bring grass and light to the upper half of the chamber.</summary>
        private static void PlaceLedges(WorldGenContext context, Cavern chamber, Random random)
        {
            int wanted = chamber.RadiusX / 13;
            for (int i = 0; i < LedgeAttempts && wanted > 0; i++)
            {
                int x = chamber.X + random.Next(-chamber.RadiusX * 4 / 5, chamber.RadiusX * 4 / 5 + 1);
                int y = chamber.Y + random.Next(-chamber.RadiusY * 3 / 5, chamber.RadiusY / 5 + 1);
                var ledge = new HashSet<(int X, int Y)>();
                Brush.Blob(x, y, random.Next(5, 11), random.Next(2, 4), 0.35f, random.Next(), (tileX, tileY) => ledge.Add((tileX, tileY)));
                if (!ledge.All(tile => IsClear(context, chamber, tile.X, tile.Y))) continue;

                foreach (var (tileX, tileY) in ledge) context.Tiles[tileX, tileY] = (int)TileType.Mud;
                wanted--;
            }
        }

        /// <summary>Whether there is only air around a tile, and it is not the middle of the chamber, where the rest starts.</summary>
        private static bool IsClear(WorldGenContext context, Cavern chamber, int x, int y)
        {
            if (Math.Abs(x - chamber.X) <= 1 && Math.Abs(y - chamber.Y) <= 1) return false;
            for (int nearX = x - LedgeGap; nearX <= x + LedgeGap; nearX++)
            {
                for (int nearY = y - LedgeGap; nearY <= y + LedgeGap; nearY++)
                {
                    if (!context.Contains(nearX, nearY) || context.Tiles[nearX, nearY] != (int)TileType.Air || context.Water[nearX, nearY] > 0) return false;
                }
            }
            return true;
        }

        private static void Spread(WorldGenContext context, Cavern cavern, int reach, int seed)
        {
            int top = context.GroundLevel + MinDepth;
            var cave = new Dictionary<(int X, int Y), int>();
            var queue = new Queue<(int X, int Y)>();
            cave.Add((cavern.X, cavern.Y), 0);
            queue.Enqueue((cavern.X, cavern.Y));
            while (queue.TryDequeue(out var tile))
            {
                int steps = cave[tile];
                if (steps == reach) continue;
                foreach (var (dx, dy) in Sides)
                {
                    var next = (X: tile.X + dx, Y: tile.Y + dy);
                    if (next.Y < top || !context.Contains(next.X, next.Y) || context.DarkForest?.Contains(next.X, next.Y) == true || context.Tiles[next.X, next.Y] != (int)TileType.Air) continue;
                    if (cave.TryAdd(next, steps + 1)) queue.Enqueue(next);
                }
            }

            // From the whole cave at once into the ground around it
            var ground = new Dictionary<(int X, int Y), (float Distance, int Steps)>();
            var edge = new PriorityQueue<(int X, int Y), float>();
            foreach (var (tile, steps) in cave) Reach(tile, 0, steps);
            while (edge.TryDequeue(out var tile, out float distance))
            {
                var known = ground[tile];
                if (known.Distance == distance) Reach(tile, distance, known.Steps); // else a shorter way was found meanwhile
            }

            void Reach((int X, int Y) tile, float distance, int steps)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        var next = (X: tile.X + dx, Y: tile.Y + dy);
                        if ((dx == 0 && dy == 0) || next.Y < top || !context.Contains(next.X, next.Y)) continue;
                        if (context.Tiles[next.X, next.Y] == (int)TileType.Air) continue;
                        if (context.DarkForest?.Contains(next.X, next.Y) == true) continue; // its mud has another grass

                        float nextDistance = distance + (dx != 0 && dy != 0 ? 1.41f : 1f);
                        if (nextDistance > GetThickness(next.X, next.Y, steps, reach, seed)) continue;
                        if (ground.TryGetValue(next, out var known) && known.Distance <= nextDistance) continue;
                        ground[next] = (nextDistance, steps);
                        edge.Enqueue(next, nextDistance);
                    }
                }
            }

            foreach (var (x, y) in ground.Keys)
            {
                if ((TileType)context.Tiles[x, y] is TileType.Stone or TileType.Dirt or TileType.Clay) context.Tiles[x, y] = (int)TileType.Mud;
            }
            foreach (var (x, y) in ground.Keys.Concat(cave.Keys))
            {
                if (context.Walls[x, y] is (int)TileType.Dirt or (int)TileType.Stone) context.Walls[x, y] = (int)TileType.Mud;
            }
            foreach (var (x, y) in ground.Keys)
            {
                if (context.Tiles[x, y] == (int)TileType.Mud && CanGrowGrass(context, x, y)) context.Tiles[x, y] = (int)TileType.FungalGrass;
            }
        }

        private static float GetThickness(int x, int y, int steps, int reach, int seed)
        {
            float noise = Math.Clamp(Noise.PerlinNoise2D(x * 0.06f, y * 0.06f, seed, 3) + 0.5f, 0f, 1f);
            float fromStart = steps / (float)reach;
            return (MinThickness + (MaxThickness - MinThickness) * noise) * (1 - MathF.Pow(fromStart, 4));
        }

        /// <summary>The same places where <see cref="GrassManager"/> would keep it: with air at any side, and away from lava.</summary>
        internal static bool CanGrowGrass(WorldGenContext context, int x, int y)
        {
            bool IsOpen(int openX, int openY) => context.Contains(openX, openY) &&
                context.Tiles[openX, openY] == (int)TileType.Air && context.Water[openX, openY] == 0;
            if (!IsOpen(x, y - 1) && !IsOpen(x - 1, y) && !IsOpen(x + 1, y) && !IsOpen(x, y + 1)) return false;

            for (int nearX = x - GrassManager.LavaRange; nearX <= x + GrassManager.LavaRange; nearX++)
            {
                for (int nearY = y - GrassManager.LavaRange; nearY <= y + GrassManager.LavaRange; nearY++)
                {
                    if (context.Contains(nearX, nearY) && context.Lava[nearX, nearY]) return false;
                }
            }
            return true;
        }
    }
}
