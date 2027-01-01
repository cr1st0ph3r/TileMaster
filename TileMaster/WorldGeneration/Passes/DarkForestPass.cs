using System;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Map;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Turns a wide shaft of ground, from the surface to a tip in the lower half of the map, into mud. Only the patches of one material
    /// in the other are left as stone, for the ores. It goes where the spawn, the desert, the tundra and the void leave room, and
    /// is as narrow as that room. There is none if it is too little.
    /// Must run after the patches of dirt and stone, and before the caves. <see cref="GrassPass"/> covers it with its grass later.
    /// </summary>
    public class DarkForestPass : IWorldGenPass
    {
        public string Name => "Growing the dark forest";

        /// <summary>In a medium world. It grows with the width of the world.</summary>
        private const int MinWidth = 340;
        private const int MaxWidth = 460;
        /// <summary>The narrowest one that is still worth it, in small worlds.</summary>
        private const int LeastWidth = 90;
        /// <summary>It is no more dangerous than the forest, so it can be close to the spawn.</summary>
        private const int SpawnDistance = 70;
        private const int EdgeDistance = 20;
        /// <summary>Tiles left between it and the other biomes.</summary>
        private const int Gap = 8;

        /// <summary>Depth, as a fraction of the width, and the least of it.</summary>
        private const float RelativeDepth = 1.4f;
        private const int MinDepth = 300;
        /// <summary>Rows left below it, for the underworld.</summary>
        private const int BottomDistance = UnderworldPass.MaxReach + 5;

        /// <summary>Rows around the line of the rock where dirt and stone reach into each other, so neither is a patch in the other.</summary>
        private const int RockBlend = 16;

        /// <summary>How far the sides stray from a straight line, in tiles.</summary>
        private const float Roughness = 8;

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

            context.DarkForest = new DarkForest(left, left + width - 1, lowest, depth);
            TurnToMud(context, context.DarkForest, random.Next(), random.Next());
        }

        private static void TurnToMud(WorldGenContext context, DarkForest forest, int leftSeed, int rightSeed)
        {
            for (int y = 0; y <= forest.Level + forest.Depth; y++)
            {
                float halfWidth = forest.GetHalfWidth(y);
                // only inwards, so the edges at the surface are the widest part
                int left = (int)MathF.Ceiling(forest.Center - halfWidth + GetInset(y, leftSeed));
                int right = (int)(forest.Center + halfWidth - GetInset(y, rightSeed));
                for (int x = left; x <= right; x++)
                {
                    // Above the line of the rock the patches are of stone, and below it of dirt
                    int fromRock = y - context.RockLine[x];
                    TileType? patch = Math.Abs(fromRock) <= RockBlend ? null : fromRock < 0 ? TileType.Stone : TileType.Dirt;
                    var tile = (TileType)context.Tiles[x, y];
                    if (tile is TileType.Dirt or TileType.Stone) context.Tiles[x, y] = (int)(tile == patch ? TileType.Stone : TileType.Mud);
                    if ((TileType)context.Walls[x, y] is TileType.Dirt or TileType.Stone) context.Walls[x, y] = (int)TileType.Mud;
                }
            }
        }

        private static float GetInset(int y, int seed) =>
            Math.Clamp(Noise.PerlinNoise1D(y * 0.06f, seed, 3) + 0.5f, 0, 1) * Roughness;
    }
}
