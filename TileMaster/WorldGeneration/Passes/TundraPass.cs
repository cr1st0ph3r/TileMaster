using System;
using TileMaster.Entity.Enums;
using TileMaster.Map;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Freezes a cone of ground, wide at the surface and with its tip deep in the rock: dirt turns to snow and stone to ice.
    /// It is on the other side of the spawn from the desert, at the one closest to the ground level of a few places
    /// chosen at random: mountains reach into the sky layer, which has no biomes.
    /// Must run after the patches of dirt and stone, which freeze too, and before the caves.
    /// </summary>
    public class TundraPass : IWorldGenPass
    {
        public string Name => "Freezing the tundra";

        /// <summary>In a small world. It grows with the width of the world.</summary>
        private const int MinHalfWidth = 130;
        private const int MaxHalfWidth = 170;
        private const int SpawnDistance = 150;
        private const int EdgeDistance = 40;
        private const int Attempts = 16;

        /// <summary>Depth of the cone, as a fraction of half its width.</summary>
        private const float MinDepth = 1.5f;
        private const float MaxDepth = 1.9f;

        /// <summary>How far the sides stray from a straight line, in tiles.</summary>
        private const float Roughness = 8;

        public void Apply(WorldGenContext context, Random random)
        {
            int halfWidth = (int)(random.Next(MinHalfWidth, MaxHalfWidth + 1) * context.GetWidthScale(WorldSize.Small));
            int depth = (int)(halfWidth * (MinDepth + (MaxDepth - MinDepth) * random.NextSingle()));

            // centers are this far from the spawn
            int closest = SpawnDistance + halfWidth, furthest = context.Width / 2 - EdgeDistance - halfWidth;
            if (furthest < closest) return; // no room

            int side = random.Next(2) == 0 ? 1 : -1;
            if (context.Desert != null) side = context.Desert.Center < context.SpawnX ? 1 : -1;

            Tundra tundra = null;
            int closestToLevel = int.MaxValue;
            for (int i = 0; i < Attempts; i++)
            {
                int center = context.SpawnX + side * random.Next(closest, furthest + 1);
                int furthestFromLevel = 0, lowest = 0;
                for (int x = center - halfWidth; x <= center + halfWidth; x++)
                {
                    furthestFromLevel = Math.Max(furthestFromLevel, Math.Abs(context.Surface[x] - context.GroundLevel));
                    lowest = Math.Max(lowest, context.Surface[x]);
                }
                if (furthestFromLevel >= closestToLevel) continue;
                closestToLevel = furthestFromLevel;
                tundra = new Tundra(center - halfWidth, center + halfWidth, lowest, depth);
            }

            context.Tundra = tundra;
            Freeze(context, tundra, random.Next(), random.Next());
        }

        private static void Freeze(WorldGenContext context, Tundra tundra, int leftSeed, int rightSeed)
        {
            int bottom = Math.Min(context.Height, tundra.Level + tundra.Depth);
            for (int y = 0; y < bottom; y++)
            {
                float halfWidth = tundra.GetHalfWidth(y);
                // only inwards, so the edges at the surface are the widest part
                int left = (int)(tundra.Center - halfWidth + GetInset(y, leftSeed));
                int right = (int)(tundra.Center + halfWidth - GetInset(y, rightSeed));
                for (int x = Math.Max(left, tundra.Left); x <= Math.Min(right, tundra.Right); x++)
                {
                    context.Tiles[x, y] = Freeze(context.Tiles[x, y]);
                    context.Walls[x, y] = Freeze(context.Walls[x, y]);
                }
            }
        }

        private static float GetInset(int y, int seed) =>
            Math.Clamp(Noise.PerlinNoise1D(y * 0.08f, seed, 3) + 0.5f, 0, 1) * Roughness;

        private static int Freeze(int tile) => (TileType)tile switch
        {
            TileType.Dirt => (int)TileType.Snow,
            TileType.Stone => (int)TileType.Ice,
            _ => tile
        };
    }
}
