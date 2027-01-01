using System;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Map;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Turns a wide and deep shaft of ground, from the surface to the depths, into the blocks of the void. It goes where the
    /// spawn, the desert and the tundra leave room, at the place closest to the ground level of a few chosen at random. In a small
    /// world it is as narrow as that room, and there is none if it is too little.
    /// Must run after the patches of dirt and stone, which change too, and before the caves.
    /// </summary>
    public class VoidPass : IWorldGenPass
    {
        public string Name => "Opening the void";

        /// <summary>In a medium world, the smallest with room for it. It grows with the width of the world.</summary>
        private const int MinWidth = 340;
        private const int MaxWidth = 440;
        /// <summary>The narrowest one that is still worth it, in small worlds.</summary>
        private const int LeastWidth = 110;
        private const int SpawnDistance = 150;
        private const int EdgeDistance = 20;
        /// <summary>Tiles left between it and the desert or the tundra.</summary>
        private const int Gap = 8;

        /// <summary>Depth, as a fraction of the width, and the least of it.</summary>
        private const float RelativeDepth = 1.4f;
        private const int MinDepth = 300;
        /// <summary>Rows left below it, for the underworld.</summary>
        private const int BottomDistance = UnderworldPass.MaxReach + 5;

        /// <summary>How far the sides stray from a straight line, in tiles.</summary>
        private const float Roughness = 10;

        public void Apply(WorldGenContext context, Random random)
        {
            int wanted = (int)(random.Next(MinWidth, MaxWidth + 1) * context.GetWidthScale(WorldSize.Medium));
            var room = SurfaceRoom.Find(context, SpawnDistance, EdgeDistance, Gap);
            if (room.Count == 0) return;

            int width = Math.Min(wanted, room.Max(place => place.Right - place.Left + 1));
            if (width < LeastWidth) return;
            var (left, lowest) = SurfaceRoom.Choose(context, random, room, width);

            int depth = Math.Min(Math.Max(MinDepth, (int)(width * RelativeDepth)), context.Height - BottomDistance - lowest);
            if (depth <= 0) return;

            context.Void = new VoidLand(left, left + width - 1, lowest, depth);
            Corrupt(context, context.Void, random.Next(), random.Next());
        }

        private static void Corrupt(WorldGenContext context, VoidLand land, int leftSeed, int rightSeed)
        {
            for (int y = 0; y <= land.Level + land.Depth; y++)
            {
                float halfWidth = land.GetHalfWidth(y);
                // only inwards, so the edges at the surface are the widest part
                int left = (int)MathF.Ceiling(land.Center - halfWidth + GetInset(y, leftSeed));
                int right = (int)(land.Center + halfWidth - GetInset(y, rightSeed));
                for (int x = left; x <= right; x++)
                {
                    context.Tiles[x, y] = Corrupt(context.Tiles[x, y]);
                    context.Walls[x, y] = Corrupt(context.Walls[x, y]);
                }
            }
        }

        private static float GetInset(int y, int seed) =>
            Math.Clamp(Noise.PerlinNoise1D(y * 0.06f, seed, 3) + 0.5f, 0, 1) * Roughness;

        private static int Corrupt(int tile) => (TileType)tile switch
        {
            TileType.Dirt => (int)TileType.VoidDirt,
            TileType.Stone => (int)TileType.VoidStone,
            _ => tile
        };
    }
}
