using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Builds the geodes in the places of <see cref="GeodeSitePass"/>: a thick shell with crystals that point inwards, a platform from side to side with a gap that
    /// leads down to a pool, and small islands in the air above. Must run after the caves are carved and before the other lakes,
    /// which leave alone the ones that are already there.
    /// </summary>
    public class GeodePass : IWorldGenPass
    {
        public string Name => "Growing geodes";

        /// <summary>Thickness of the shell. The crystals inside it make it uneven.</summary>
        private const float MinShell = 5, MaxShell = 9;

        /// <summary>Tiles along the shell from one crystal to the next.</summary>
        private const int MinCrystalSpacing = 4, MaxCrystalSpacing = 10;
        private const int MinCrystalLength = 3, MaxCrystalLength = 8;
        /// <summary>One in so many is much longer and thicker than the others.</summary>
        private const int BigCrystalRarity = 5;
        private const int MinBigCrystalLength = 10, MaxBigCrystalLength = 17;
        /// <summary>How far a crystal leans to a side, in radians.</summary>
        private const float MaxLean = 0.6f;

        /// <summary>Rows below the middle, as fractions of the outer radius.</summary>
        private const float PlatformLevel = 0.33f, WaterLevel = 0.62f;
        private const int PlatformThickness = 4;
        /// <summary>The gap in the platform: its width, and how far from the middle it is, as fractions of the outer radius.</summary>
        private const int GapWidth = 6;
        private const float MinGapDistance = 0.25f, MaxGapDistance = 0.5f;

        private const int MinIslands = 5, MaxIslands = 8;
        private const int IslandAttempts = 200;
        /// <summary>Open tiles left around each island, so the player fits everywhere.</summary>
        private const int IslandGap = 5;

        public void Apply(WorldGenContext context, Random random)
        {
            foreach (var geode in context.Geodes)
            {
                BuildShell(context, geode, random.Next());
                GrowCrystals(context, geode, random);
                BuildPlatform(context, geode, random);
                FillPockets(context, geode);
                PlaceIslands(context, geode, random);
                FillPool(context, geode);
            }
        }

        private static void BuildShell(WorldGenContext context, Geode geode, int seed)
        {
            for (int x = geode.X - geode.RadiusX; x <= geode.X + geode.RadiusX; x++)
            {
                for (int y = geode.Y - geode.RadiusY; y <= geode.Y + geode.RadiusY; y++)
                {
                    if (!geode.Contains(x, y)) continue;

                    float noise = Math.Clamp(Noise.PerlinNoise2D(x * 0.15f, y * 0.15f, seed, 2) + 0.5f, 0f, 1f);
                    bool isInside = geode.Contains(x, y, -(MinShell + (MaxShell - MinShell) * noise));
                    context.Tiles[x, y] = (int)(isInside ? TileType.Air : geode.Block);
                    context.Walls[x, y] = (int)geode.Block;
                }
            }
        }

        /// <summary>Crystals all along the inside of the shell, which point more or less to the middle.</summary>
        private static void GrowCrystals(WorldGenContext context, Geode geode, Random random)
        {
            // They start inside the shell, where it is at its thinnest
            float radiusX = geode.RadiusX - MinShell, radiusY = geode.RadiusY - MinShell;
            for (float angle = 0; angle < MathF.Tau;)
            {
                float sin = MathF.Sin(angle), cos = MathF.Cos(angle);
                float inwards = MathF.Atan2(-sin / radiusY, -cos / radiusX) + (random.NextSingle() * 2 - 1) * MaxLean;
                bool isBig = random.Next(BigCrystalRarity) == 0;
                int length = isBig ? random.Next(MinBigCrystalLength, MaxBigCrystalLength + 1) : random.Next(MinCrystalLength, MaxCrystalLength + 1);
                float halfWidth = isBig ? 2.5f + random.NextSingle() * 1.5f : 1f + random.NextSingle() * 1.5f;
                float x = geode.X + cos * radiusX, y = geode.Y + sin * radiusY;
                float fullLength = length + MaxShell - MinShell;

                // Those in the pool end below its surface, so they never meet the ones under the platform and wall off a part of it
                float underwater = y - geode.Y - geode.RadiusY * WaterLevel;
                float rise = -MathF.Sin(inwards);
                if (underwater > 0 && rise > 0) fullLength = MathF.Min(fullLength, underwater / rise);
                GrowCrystal(context, geode, x, y, inwards, fullLength, halfWidth);

                angle += random.Next(MinCrystalSpacing, MaxCrystalSpacing + 1) / MathF.Sqrt(radiusX * sin * radiusX * sin + radiusY * cos * radiusY * cos);
            }
        }

        /// <summary>A crystal that gets thinner up to its point.</summary>
        private static void GrowCrystal(WorldGenContext context, Geode geode, float x, float y, float angle, float length, float halfWidth)
        {
            const float LeastHalfWidth = 0.75f; // any less, and the tiles of a slanted one would only touch at their corners
            float directionX = MathF.Cos(angle), directionY = MathF.Sin(angle);
            int reach = (int)MathF.Ceiling(length + halfWidth);
            for (int tileX = (int)x - reach; tileX <= x + reach; tileX++)
            {
                for (int tileY = (int)y - reach; tileY <= y + reach; tileY++)
                {
                    float along = (tileX - x) * directionX + (tileY - y) * directionY;
                    float aside = MathF.Abs((tileY - y) * directionX - (tileX - x) * directionY);
                    if (along < 0 || along > length || aside > MathF.Max(LeastHalfWidth, halfWidth * (1 - along / length))) continue;
                    if (geode.Contains(tileX, tileY)) context.Tiles[tileX, tileY] = (int)geode.Block;
                }
            }
        }

        private static void BuildPlatform(WorldGenContext context, Geode geode, Random random)
        {
            int level = geode.Y + (int)(geode.RadiusY * PlatformLevel);
            int side = random.Next(2) == 0 ? -1 : 1;
            float distance = MinGapDistance + (MaxGapDistance - MinGapDistance) * random.NextSingle();
            int gap = geode.X + side * (int)(geode.RadiusX * distance) - GapWidth / 2;
            int seed = random.Next();
            for (int x = geode.X - geode.RadiusX; x <= geode.X + geode.RadiusX; x++)
            {
                if (x >= gap && x < gap + GapWidth)
                {
                    // No crystal closes the way down
                    for (int y = level - PlatformThickness; y < geode.Y + (int)(geode.RadiusY * WaterLevel); y++) context.Tiles[x, y] = (int)TileType.Air;
                    continue;
                }

                // Low mounds on top, and an uneven underside
                int top = level - (int)MathF.Round(3 * Noise.PerlinNoise1D(x * 0.09f, seed, 2));
                int bottom = level + PlatformThickness + (int)MathF.Round(4 * MathF.Abs(Noise.PerlinNoise1D(x * 0.15f, seed + 1, 2)));
                for (int y = top; y < bottom; y++)
                {
                    if (geode.Contains(x, y)) context.Tiles[x, y] = (int)geode.Block;
                }
            }

            // Crystals hang from it, and short ones stand on it, low enough to jump over
            for (int x = geode.X - geode.RadiusX; x <= geode.X + geode.RadiusX; x += random.Next(MinCrystalSpacing, MaxCrystalSpacing + 1))
            {
                if (Math.Abs(x - gap - GapWidth / 2) < GapWidth + 2) continue;

                float lean = (random.NextSingle() * 2 - 1) * MaxLean;
                GrowCrystal(context, geode, x, level + PlatformThickness - 1, MathF.PI / 2 + lean, random.Next(3, 9), 1 + random.NextSingle() * 1.5f);
                if (random.Next(3) == 0) GrowCrystal(context, geode, x, level, -MathF.PI / 2 + lean, random.Next(2, 5), 1 + random.NextSingle());
            }
        }

        /// <summary>Closes the bits of air between the crystals that nothing connects to the rest.</summary>
        private static void FillPockets(WorldGenContext context, Geode geode)
        {
            var inside = new HashSet<(int X, int Y)> { (geode.X, geode.Y) };
            var queue = new Queue<(int X, int Y)>(inside);
            while (queue.TryDequeue(out var tile))
            {
                foreach (var next in new[] { (X: tile.X - 1, tile.Y), (X: tile.X + 1, tile.Y), (tile.X, Y: tile.Y - 1), (tile.X, Y: tile.Y + 1) })
                {
                    if (context.Tiles[next.X, next.Y] == (int)TileType.Air && inside.Add(next)) queue.Enqueue(next);
                }
            }

            for (int x = geode.X - geode.RadiusX; x <= geode.X + geode.RadiusX; x++)
            {
                for (int y = geode.Y - geode.RadiusY; y <= geode.Y + geode.RadiusY; y++)
                {
                    if (geode.Contains(x, y) && !inside.Contains((x, y))) context.Tiles[x, y] = (int)geode.Block;
                }
            }
        }

        private static void PlaceIslands(WorldGenContext context, Geode geode, Random random)
        {
            int wanted = random.Next(MinIslands, MaxIslands + 1);
            for (int i = 0; i < IslandAttempts && wanted > 0; i++)
            {
                int x = geode.X + random.Next(-geode.RadiusX * 3 / 4, geode.RadiusX * 3 / 4 + 1);
                int y = geode.Y + random.Next(-geode.RadiusY * 3 / 5, geode.RadiusY / 6 + 1);
                var island = CreateIsland(x, y, random);
                if (!island.All(tile => IsClear(context, tile.X, tile.Y))) continue;

                foreach (var (tileX, tileY) in island) context.Tiles[tileX, tileY] = (int)geode.Block;
                wanted--;
            }
        }

        /// <summary>Flat on top, with crystals of different lengths under it, the longest near the middle.</summary>
        private static HashSet<(int X, int Y)> CreateIsland(int x, int y, Random random)
        {
            var island = new HashSet<(int X, int Y)>();
            int left = random.Next(5, 13), right = random.Next(5, 13);
            int start = 0, point = 0, depth = 0;
            for (int column = -left; column <= right; column++)
            {
                if (column == -left || column > 2 * point - start)
                {
                    // The next crystal, from here to as far on the other side of its point
                    start = column;
                    point = column + random.Next(1, 3);
                    float side = point < 0 ? -point / (float)left : point / (float)right;
                    depth = 2 + (int)(random.Next(3, 8) * Math.Max(0f, 1 - side));
                }
                int bottom = Math.Max(1, depth - 2 * Math.Abs(column - point));
                for (int row = 0; row <= bottom; row++) island.Add((x + column, y + row));
            }
            return island;
        }

        private static bool IsClear(WorldGenContext context, int x, int y)
        {
            for (int nearX = x - IslandGap; nearX <= x + IslandGap; nearX++)
            {
                for (int nearY = y - IslandGap; nearY <= y + IslandGap; nearY++)
                {
                    if (!context.Contains(nearX, nearY) || context.Tiles[nearX, nearY] != (int)TileType.Air) return false;
                }
            }
            return true;
        }

        /// <summary>Fills all that is open below the waterline. The crystals can part it into several pools.</summary>
        private static void FillPool(WorldGenContext context, Geode geode)
        {
            int waterline = geode.Y + (int)(geode.RadiusY * WaterLevel);
            for (int x = geode.X - geode.RadiusX; x <= geode.X + geode.RadiusX; x++)
            {
                for (int y = waterline; y <= geode.Y + geode.RadiusY; y++)
                {
                    if (!geode.Contains(x, y) || context.Water[x, y] > 0) continue;
                    Lake.Find(context, x, y, waterline, maxSize: geode.RadiusX * geode.RadiusY * 4)?.Fill(context);
                }
            }
        }
    }
}
