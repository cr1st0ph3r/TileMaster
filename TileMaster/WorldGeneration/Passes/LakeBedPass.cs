using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Covers the bottom of the water that reaches the open sky with clay and mud, whatever the ground was, except in the void.
    /// Lakes that are only in caves keep theirs. Must run after all the water is placed.
    /// </summary>
    public class LakeBedPass : IWorldGenPass
    {
        public string Name => "Settling lake beds";

        private const int MinThickness = 2;
        private const int MaxThickness = 4;

        /// <summary>The higher, the shorter the stretches of clay and of mud.</summary>
        private const float Frequency = 0.12f;

        public void Apply(WorldGenContext context, Random random)
        {
            int seed = random.Next(), thicknessSeed = random.Next();
            var isOpenWater = FindOpenWater(context);
            for (int x = 1; x < context.Width - 1; x++)
            {
                float depth = Math.Clamp(Noise.PerlinNoise1D(x * Frequency * 2, thicknessSeed, 2) + 0.5f, 0, 1);
                int thickness = MinThickness + (int)MathF.Round(depth * (MaxThickness - MinThickness));
                int soil = (int)(Noise.PerlinNoise1D(x * Frequency, seed, 2) > 0 ? TileType.Clay : TileType.Mud);
                for (int y = 1; y < context.Height - 1; y++)
                {
                    if (!isOpenWater[x, y]) continue;

                    for (int i = 1; i <= thickness && IsGround(context, x, y + i); i++) context.Tiles[x, y + i] = soil;

                    // The steep sides too, but not at the surface, so grass still reaches the shore
                    if (context.Water[x, y - 1] == 0) continue;
                    if (IsGround(context, x - 1, y)) context.Tiles[x - 1, y] = soil;
                    if (IsGround(context, x + 1, y)) context.Tiles[x + 1, y] = soil;
                }
            }
        }

        /// <summary>Every tile of the water that is above the ground somewhere, also where it goes on into a cave.</summary>
        private static bool[,] FindOpenWater(WorldGenContext context)
        {
            var isOpenWater = new bool[context.Width, context.Height];
            var queue = new Queue<(int X, int Y)>();
            void Visit(int x, int y)
            {
                if (!context.Contains(x, y) || isOpenWater[x, y] || context.Water[x, y] == 0 || context.Lava[x, y]) return;
                isOpenWater[x, y] = true;
                queue.Enqueue((x, y));
            }

            for (int x = 0; x < context.Width; x++)
                for (int y = 0; y < context.Surface[x]; y++) Visit(x, y);

            while (queue.TryDequeue(out var tile))
            {
                Visit(tile.X - 1, tile.Y);
                Visit(tile.X + 1, tile.Y);
                Visit(tile.X, tile.Y - 1);
                Visit(tile.X, tile.Y + 1);
            }
            return isOpenWater;
        }

        private static bool IsGround(WorldGenContext context, int x, int y) =>
            context.Contains(x, y) && (TileType)context.Tiles[x, y] is not (TileType.Air or TileType.VoidDirt or TileType.VoidStone);
    }
}
