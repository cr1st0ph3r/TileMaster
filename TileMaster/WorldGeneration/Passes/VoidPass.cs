using System;
using System.Collections.Generic;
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
        private const int Attempts = 16;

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
            var room = FindRoom(context);
            if (room.Count == 0) return;

            int width = Math.Min(wanted, room.Max(place => place.Right - place.Left + 1));
            if (width < LeastWidth) return;
            room.RemoveAll(place => place.Right - place.Left + 1 < width);

            int bestLeft = 0, lowest = 0, closestToLevel = int.MaxValue;
            for (int i = 0; i < Attempts; i++)
            {
                var place = room[random.Next(room.Count)];
                int left = random.Next(place.Left, place.Right - width + 2);
                var surface = context.Surface.AsSpan(left, width);
                int furthestFromLevel = 0, bottom = 0;
                foreach (int y in surface)
                {
                    furthestFromLevel = Math.Max(furthestFromLevel, Math.Abs(y - context.GroundLevel));
                    bottom = Math.Max(bottom, y);
                }
                if (furthestFromLevel >= closestToLevel) continue;
                closestToLevel = furthestFromLevel;
                bestLeft = left;
                lowest = bottom;
            }

            int depth = Math.Min(Math.Max(MinDepth, (int)(width * RelativeDepth)), context.Height - BottomDistance - lowest);
            if (depth <= 0) return;

            context.Void = new VoidLand(bestLeft, bestLeft + width - 1, lowest, depth);
            Corrupt(context, context.Void, random.Next(), random.Next());
        }

        /// <summary>The stretches of columns, both included, that nothing else has taken.</summary>
        private static List<(int Left, int Right)> FindRoom(WorldGenContext context)
        {
            var taken = new List<(int Left, int Right)> { (context.SpawnX - SpawnDistance, context.SpawnX + SpawnDistance) };
            if (context.Desert != null) taken.Add((context.Desert.Left - Gap, context.Desert.Right + Gap));
            if (context.Tundra != null) taken.Add((context.Tundra.Left - Gap, context.Tundra.Right + Gap));
            taken.Sort();

            var room = new List<(int Left, int Right)>();
            int left = EdgeDistance;
            foreach (var other in taken.Append((Left: context.Width - EdgeDistance, Right: context.Width)))
            {
                if (other.Left > left) room.Add((left, other.Left - 1));
                left = Math.Max(left, other.Right + 1);
            }
            return room;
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
