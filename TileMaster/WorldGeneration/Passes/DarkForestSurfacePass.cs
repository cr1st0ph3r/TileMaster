using System;
using TileMaster.Entity.Enums;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Makes the surface of the dark forest wild: hills hollowed out into arches and grottos, ledges that stand on pillars or float,
    /// and sunken hollows under overhanging edges, many of them with a pool, which <see cref="SurfaceLakePass"/> fills.
    /// <see cref="WorldGenContext.Surface"/> is the top of all of it. What is open below is marked as cave, so it is smoothed with the others.
    /// Must run after <see cref="DarkForestPass"/>, and before the caves.
    /// </summary>
    public class DarkForestSurfacePass : IWorldGenPass
    {
        public string Name => "Overgrowing the dark forest";

        private enum Landform { Arch, Ledge, Hollow }
        /// <summary>They take turns in an order that changes each time, so that every forest with room has all of them.</summary>
        private static readonly Landform[] Landforms = { Landform.Arch, Landform.Ledge, Landform.Hollow, Landform.Ledge };

        /// <summary>Columns at the edges of the forest that keep their shape, as its sides are uneven.</summary>
        private const int EdgeDistance = 12;
        /// <summary>Columns over which the roughness of the ground grows from the edges.</summary>
        private const float Fade = 14;
        private const float Roughness = 12;

        /// <summary>Of mountains only a part is left above this height over the ground level, or there would be no room on them.</summary>
        private const int MountainFoot = 6;
        private const float MountainRest = 0.2f;
        /// <summary>Columns over which they get to that height from the edges.</summary>
        private const float MountainFade = 34;

        private const int MinWidth = 34;
        private const int MinSpacing = 5;
        private const int MaxSpacing = 18;

        /// <summary>Nothing reaches further above the ground level: not far over it starts the sky, which has no biomes.</summary>
        private const int MaxElevation = 42;
        /// <summary>Least thickness of what is over an open place, without the pool on it.</summary>
        private const int Roof = 7;
        /// <summary>The same for the edges that hang over a hollow.</summary>
        private const int Edge = 5;
        /// <summary>The surface is never above it.</summary>
        private const int MinRow = 10;

        public void Apply(WorldGenContext context, Random random)
        {
            if (context.DarkForest is not DarkForest forest) return;

            int left = forest.Left + EdgeDistance, right = forest.Right - EdgeDistance;
            Roughen(context, left, right, random.Next());

            var order = (Landform[])Landforms.Clone();
            int turn = 0;
            for (int x = left + random.Next(2, MaxSpacing); right - x >= MinWidth;)
            {
                if (turn % order.Length == 0) random.Shuffle(order);
                var landform = order[turn++ % order.Length];
                int width = Math.Min(right - x, landform switch
                {
                    Landform.Arch => random.Next(50, 82),
                    Landform.Ledge => random.Next(36, 60),
                    _ => random.Next(38, 62)
                });
                switch (landform)
                {
                    case Landform.Arch: AddArch(context, random, x, x + width); break;
                    case Landform.Ledge: AddLedge(context, random, x, x + width); break;
                    default: AddHollow(context, random, x, x + width); break;
                }
                x += width + random.Next(MinSpacing, MaxSpacing);
            }
        }

        private static void Roughen(WorldGenContext context, int left, int right, int seed)
        {
            for (int x = left; x <= right; x++)
            {
                int fromEdge = Math.Min(x - left, right - x);
                float above = Math.Max(0, context.GroundLevel - MountainFoot - context.Surface[x]);
                int lowered = (int)(above * (1 - MountainRest) * Math.Min(1, fromEdge / MountainFade));
                float strength = Math.Min(1, fromEdge / Fade);
                SetSurface(context, x, Math.Max(MinRow, context.Surface[x] + lowered + (int)MathF.Round(Noise.PerlinNoise1D(x * 0.055f, seed, 3) * Roughness * strength)));
            }
        }

        /// <summary>A steep hill with a chamber, open to one side or to both.</summary>
        private static void AddArch(WorldGenContext context, Random random, int left, int right)
        {
            int level = (context.Surface[left] + context.Surface[right]) / 2;
            int height = Math.Min(random.Next(20, 30), level - GetHighest(context));
            if (height < 2 * Roof)
            {
                AddHollow(context, random, left, right);
                return;
            }

            int leftLevel = context.Surface[left], rightLevel = context.Surface[right];
            int seed = random.Next();
            float middle = (left + right) / 2f, halfWidth = (right - left) / 2f;
            for (int x = left; x <= right; x++)
            {
                float side = Math.Abs(x - middle) / halfWidth;
                float rise = height * MathF.Pow(1 - side * side * side, 0.6f) * (1 + Noise.PerlinNoise1D(x * 0.09f, seed, 3) * 0.45f);
                int top = (int)MathF.Round(Lerp(leftLevel, rightLevel, (x - left) / (float)(right - left)) - rise);
                SetSurface(context, x, Math.Min(context.Surface[x], Flatten(context, top)));
            }

            int pool = height >= 24 && random.Next(2) == 0 ? AddPool(context, random, (int)middle + random.Next(-6, 7), halfWidth) : 0;
            float centerX = middle + random.Next(-5, 6);
            float radiusX = halfWidth * 0.55f, radiusY = Math.Max(6, height - Roof - pool - 2);
            int wallSeed = random.Next();
            void Open(int x, int y)
            {
                // Not out of the top: the roof and the pool on it stay whole
                if (x <= left - 4 || x >= right + 4 || y < context.Surface[x] + (x > left + 3 && x < right - 3 ? Roof - 2 : 0)) return;
                context.Carve(x, y);
            }
            Brush.Blob(centerX, level - 2, radiusX, radiusY, 0.28f, random.Next(), Open, floor: 0.5f);

            bool opensLeft = random.Next(4) > 0, opensRight = !opensLeft || random.Next(4) > 0;
            if (opensLeft) Brush.Tunnel(context, centerX - radiusX * 0.6f, level - 4, left - 2, leftLevel - 3, 3.6f, 5.5f, random.Next(), Open);
            if (opensRight) Brush.Tunnel(context, centerX + radiusX * 0.6f, level - 4, right + 2, rightLevel - 3, 3.6f, 5.5f, random.Next(), Open);

            // The sky shows through the middle, in a frame of wall
            OpenWalls(context, left - 3, right + 3, level - height, level + 2, (x, y) =>
            {
                float dx = (x - centerX) / (radiusX * 0.95f), dy = (y - level) / (radiusY * 0.85f);
                return MathF.Sqrt(dx * dx + dy * dy) < 0.85f + Noise.PerlinNoise2D(x * 0.1f, y * 0.1f, wallSeed, 3) * 0.7f;
            });
            context.Pools.Add(((int)centerX, level, level + 1));
            AddRocks(context, random, left, right);
        }

        /// <summary>A plate of ground over the surface, on one pillar or two, or floating.</summary>
        private static void AddLedge(WorldGenContext context, Random random, int left, int right)
        {
            var ground = (int[])context.Surface.Clone();
            int highest = int.MaxValue;
            for (int x = left; x <= right; x++) highest = Math.Min(highest, ground[x]);

            int thickness = random.Next(Roof, Roof + 4);
            int top = Math.Max(GetHighest(context), highest - random.Next(9, 14) - thickness);
            if (highest - top - thickness < 6)
            {
                AddHollow(context, random, left, right);
                return;
            }

            int topSeed = random.Next(), bottomSeed = random.Next(), wallSeed = random.Next();
            float middle = (left + right) / 2f, halfWidth = (right - left) / 2f;
            for (int x = left; x <= right; x++) SetSurface(context, x, Flatten(context, top + (int)MathF.Round(Noise.PerlinNoise1D(x * 0.07f, topSeed, 3) * 9)));
            AddPool(context, random, (int)middle + random.Next(-5, 6), halfWidth);

            var pillars = random.Next(5) switch
            {
                0 => Array.Empty<float>(),
                1 => new[] { left + halfWidth * 0.35f, right - halfWidth * 0.35f },
                2 => new[] { middle + random.Next(-4, 5) },
                3 => new[] { left + halfWidth * 0.4f },
                _ => new[] { right - halfWidth * 0.4f }
            };
            float thin = random.Next(3, 6);
            for (int x = left; x <= right; x++)
            {
                float side = (x - middle) / halfWidth;
                // It gets thinner to the sides, and is uneven from below
                float body = thickness * MathF.Pow(1 - side * side * side * side, 0.5f) * (1 + Noise.PerlinNoise1D(x * 0.13f, bottomSeed, 3) * 0.7f);
                int from = Math.Max(context.Surface[x] + 4, top + 3 + (int)MathF.Round(body));
                for (int y = from; y < ground[x]; y++)
                {
                    // Wider at both ends, and bent a bit
                    float end = Math.Abs(y - (from + ground[x]) / 2f) / Math.Max(1, (ground[x] - from) / 2f);
                    float bend = Noise.PerlinNoise1D(y * 0.12f, wallSeed, 2) * 6;
                    float fromPillar = float.MaxValue;
                    foreach (float pillar in pillars) fromPillar = Math.Min(fromPillar, Math.Abs(x - pillar - bend) - thin - 3 * end * end);
                    if (fromPillar <= 0) continue;

                    context.Carve(x, y);
                    // Some wall stays next to the pillars and under the plate
                    float ragged = Noise.PerlinNoise2D(x * 0.14f, y * 0.14f, wallSeed, 3) * 9;
                    if (fromPillar > 3 + ragged && y - from > 1 + ragged) context.Walls[x, y] = (int)TileType.Air;
                }
            }
            AddRocks(context, random, left, right);
        }

        /// <summary>A wide pit whose edges hang over it, with a way down on one side.</summary>
        private static void AddHollow(WorldGenContext context, Random random, int left, int right)
        {
            int direction = random.Next(2) * 2 - 1;
            float middle = (left + right) / 2f, halfWidth = (right - left) / 2f;
            int level = Math.Max(context.Surface[(int)middle], Math.Max(context.Surface[left], context.Surface[right]));
            float radiusX = halfWidth * 0.85f, radiusY = random.Next(8, 12);
            float centerY = level + radiusY + 2;
            float openTo = halfWidth * (0.15f + 0.2f * random.NextSingle());
            int edgeSeed = random.Next();

            Brush.Blob(middle, centerY, radiusX, radiusY, 0.3f, random.Next(), (x, y) =>
            {
                if (context.IsGround(x, y - Edge)) context.Carve(x, y);
            }, floor: 0.7f);
            bool IsUnderTheSky(int x, int y) => Math.Abs(x - middle) < openTo + Noise.PerlinNoise1D(y * 0.1f, edgeSeed, 3) * 6;
            for (int x = left; x <= right; x++)
            {
                for (int y = context.Surface[x]; y <= centerY; y++)
                {
                    if (IsUnderTheSky(x, y)) context.Carve(x, y);
                }
            }
            int start = direction > 0 ? right : left;
            Brush.Tunnel(context, start, context.Surface[start] - 1, middle + direction * radiusX * 0.5f, centerY + radiusY * 0.3f, 2.8f, 4.2f, random.Next(), context.Carve);

            OpenWalls(context, left, right, 0, (int)(centerY + radiusY), (x, y) => IsUnderTheSky(x, y));
            context.Pools.Add(((int)middle, (int)centerY, (int)(centerY + radiusY * 0.3f)));
            AddRocks(context, random, left, right);
        }

        /// <summary>A bowl in the top of something.</summary>
        /// <returns>Its depth.</returns>
        private static int AddPool(WorldGenContext context, Random random, int middle, float halfWidth)
        {
            int depth = random.Next(3, 5);
            int radius = Math.Min(random.Next(6, 11), (int)(halfWidth * 0.5f));
            int rim = Math.Max(context.Surface[middle - radius], context.Surface[middle + radius]);
            for (int x = middle - radius; x <= middle + radius; x++)
            {
                float side = (x - middle) / (float)radius;
                SetSurface(context, x, rim + (int)MathF.Round(depth * MathF.Sqrt(Math.Max(0, 1 - side * side))));
            }
            context.Pools.Add((middle, rim + 1, rim + 1));
            return depth;
        }

        /// <summary>A few stones on the surface. Too many, and it would no longer be the dark forest.</summary>
        private static void AddRocks(WorldGenContext context, Random random, int left, int right)
        {
            for (int i = random.Next(1, 3); i > 0; i--)
            {
                int x = random.Next(left + 4, right - 3);
                Brush.Blob(x, context.Surface[x] + 2, random.Next(3, 6), random.Next(2, 5), 0.4f, random.Next(), (rockX, rockY) =>
                {
                    if (context.Contains(rockX, rockY) && context.Tiles[rockX, rockY] == (int)TileType.Mud) context.Tiles[rockX, rockY] = (int)TileType.Stone;
                });
            }
        }

        private static void OpenWalls(WorldGenContext context, int left, int right, int top, int bottom, Func<int, int, bool> isOpen)
        {
            for (int x = left; x <= right; x++)
            {
                for (int y = Math.Max(top, context.Surface[x]); y <= bottom; y++)
                {
                    if (context.Caves[x, y] && isOpen(x, y)) context.Walls[x, y] = (int)TileType.Air;
                }
            }
        }

        /// <summary>Raises a column with mud, or lowers it.</summary>
        private static void SetSurface(WorldGenContext context, int x, int top)
        {
            int before = context.Surface[x];
            for (int y = top; y < before; y++) context.Tiles[x, y] = context.Walls[x, y] = (int)TileType.Mud;
            for (int y = before; y < top; y++) context.Tiles[x, y] = context.Walls[x, y] = (int)TileType.Air;
            context.Surface[x] = top;
        }

        private static int GetHighest(WorldGenContext context) => Math.Max(MinRow, context.GroundLevel - MaxElevation);

        /// <summary>Lowers what gets close to the highest row, the more the higher it is, so that tops are not cut flat.</summary>
        private static int Flatten(WorldGenContext context, int top)
        {
            const float Margin = 8;
            float below = top - GetHighest(context);
            return below >= Margin ? top : GetHighest(context) + (int)MathF.Round(Margin * MathF.Exp(below / Margin - 1));
        }

        private static float Lerp(float from, float to, float amount) => from + (to - from) * amount;
    }
}
