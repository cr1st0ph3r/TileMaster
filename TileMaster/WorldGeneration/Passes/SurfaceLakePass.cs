using System;
using System.Linq;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Makes lakes under the open sky: first in the hollows made for them, then in the valleys that can hold water, and then in basins dug where the
    /// ground is even and has no caves close below. The only lake in the desert is the oasis.
    /// </summary>
    public class SurfaceLakePass : IWorldGenPass
    {
        public string Name => "Filling lakes";

        private const int SpawnDistance = 45;
        /// <summary>Tiles between the edges of two lakes.</summary>
        private const int Gap = 40;

        // valleys
        private const int MinValleyLakeSize = 40;
        private const int MaxValleyLakeSize = 1100;
        private const int MaxValleyLakeDepth = 16;

        // hollows
        private const int MaxPoolSize = 400;
        private const int MaxPoolDepth = 8;

        // dug basins
        private const int TilesPerBasin = 260;
        /// <summary>The ground across a basin may not vary more than this.</summary>
        private const int MaxUnevenness = 2;
        /// <summary>Solid tiles needed between a basin and the caves.</summary>
        private const int Bed = 4;

        public void Apply(WorldGenContext context, Random random)
        {
            var taken = new bool[context.Width];
            Take(context, taken, context.SpawnX - SpawnDistance, context.SpawnX + SpawnDistance);

            if (context.Desert != null)
            {
                if (context.Desert.HasOasis) DigOasis(context, random, taken);
                Take(context, taken, context.Desert.Left, context.Desert.Right);
            }

            foreach (var pool in context.Pools) FillPool(context, pool.X, pool.Y, pool.Top, taken);

            for (int x = 1; x < context.Width - 1; x++)
            {
                if (IsLowPoint(context, x)) FillValley(context, x, random.Next(5, MaxValleyLakeDepth), taken);
            }

            int basins = context.Width / TilesPerBasin;
            for (int attempts = context.Width; attempts > 0 && basins > 0; attempts--)
            {
                int halfWidth = random.Next(9, 26);
                int depth = Math.Clamp(halfWidth / 3 + random.Next(0, 4), 4, 10);
                if (TryDigBasin(context, random.Next(context.Width), halfWidth, depth, taken)) basins--;
            }
        }

        /// <summary>Digs a lake as close to the middle of the desert as the caves allow, or none.</summary>
        private static void DigOasis(WorldGenContext context, Random random, bool[] taken)
        {
            int halfWidth = random.Next(15, 23), depth = random.Next(5, 9);
            for (int distance = 0; distance <= Desert.OasisRadius - halfWidth; distance++)
            {
                if (TryDigBasin(context, context.Desert.Center - distance, halfWidth, depth, taken) ||
                    TryDigBasin(context, context.Desert.Center + distance, halfWidth, depth, taken)) return;
            }
        }

        /// <summary>Lowest row within a few tiles, and the first of them if there are several.</summary>
        private static bool IsLowPoint(WorldGenContext context, int x)
        {
            const int Radius = 8;
            for (int other = Math.Max(0, x - Radius); other <= Math.Min(context.Width - 1, x + Radius); other++)
            {
                if (context.Surface[other] > context.Surface[x] || (other < x && context.Surface[other] == context.Surface[x])) return false;
            }
            return true;
        }

        /// <summary>Fills a hollow, unless a cave drains it. Other lakes can be close to it, but not in the same columns.</summary>
        private static void FillPool(WorldGenContext context, int x, int y, int top, bool[] taken)
        {
            if (context.Tiles[x, y] != (int)TileType.Air) return;
            var lake = Lake.FindDeepest(context, x, y, 2 * MaxPoolDepth, MaxPoolSize, top);
            if (lake == null || lake.Tiles.Max(tile => tile.Y) > top + MaxPoolDepth) return;

            lake.Fill(context);
            Take(context, taken, lake.Tiles.Min(tile => tile.X), lake.Tiles.Max(tile => tile.X));
        }

        private static void FillValley(WorldGenContext context, int x, int maxDepth, bool[] taken)
        {
            var lake = Lake.FindDeepest(context, x, context.Surface[x] - 1, maxDepth, MaxValleyLakeSize);
            if (lake == null || lake.Tiles.Count < MinValleyLakeSize) return;

            int left = lake.Tiles.Min(tile => tile.X), right = lake.Tiles.Max(tile => tile.X);
            if (IsTaken(taken, left, right)) return;
            // what looks like a valley may only be the mouth of a cave
            if (!lake.Tiles.Any(tile => tile.Y < context.Surface[tile.X])) return;

            lake.Fill(context);
            Take(context, taken, left - Gap, right + Gap);
        }

        private static bool TryDigBasin(WorldGenContext context, int centerX, int halfWidth, int depth, bool[] taken)
        {
            int left = centerX - halfWidth, right = centerX + halfWidth;
            if (left < Gap || right >= context.Width - Gap || IsTaken(taken, left, right)) return false;

            // The lower of the two shores, or the water would run off
            int waterline = Math.Max(context.Surface[left], context.Surface[right]);
            for (int x = left; x <= right; x++)
            {
                if (Math.Abs(context.Surface[x] - waterline) > MaxUnevenness) return false;
            }
            for (int x = left - Bed; x <= right + Bed; x++)
            {
                for (int y = context.Surface[x]; y <= waterline + depth + Bed; y++)
                {
                    if (context.Tiles[x, y] == (int)TileType.Air) return false;
                }
            }

            for (int x = left + 1; x < right; x++)
            {
                float side = (x - centerX) / (float)halfWidth;
                int bottom = waterline + (int)MathF.Round(depth * MathF.Pow(1 - side * side, 0.75f)); // first row that stays
                for (int y = context.Surface[x]; y < bottom; y++)
                {
                    context.Tiles[x, y] = (int)TileType.Air;
                    context.Walls[x, y] = (int)TileType.Air;
                }
                context.Surface[x] = Math.Max(context.Surface[x], bottom);
            }

            Lake.Find(context, centerX, waterline, waterline, maxSize: 2 * halfWidth * (depth + MaxUnevenness))?.Fill(context);
            Take(context, taken, left - Gap, right + Gap);
            return true;
        }

        private static bool IsTaken(bool[] taken, int left, int right)
        {
            for (int x = left; x <= right; x++)
            {
                if (taken[x]) return true;
            }
            return false;
        }

        private static void Take(WorldGenContext context, bool[] taken, int left, int right)
        {
            for (int x = Math.Max(0, left); x <= Math.Min(context.Width - 1, right); x++) taken[x] = true;
        }
    }
}
