using System;
using System.Collections.Generic;
using System.Linq;

namespace TileMaster.WorldGeneration
{
    /// <summary>Finds places for the biomes that go where the spawn and the other biomes of the surface leave room.</summary>
    internal static class SurfaceRoom
    {
        private const int Attempts = 16;

        /// <summary>The stretches of columns, both included, that nothing else has taken.</summary>
        /// <param name="spawnDistance">Columns kept free to each side of the spawn.</param>
        /// <param name="edgeDistance">The same at the edges of the map.</param>
        /// <param name="gap">Tiles left between it and the other biomes.</param>
        public static List<(int Left, int Right)> Find(WorldGenContext context, int spawnDistance, int edgeDistance, int gap)
        {
            var taken = new List<(int Left, int Right)> { (context.SpawnX - spawnDistance, context.SpawnX + spawnDistance) };
            if (context.Desert != null) taken.Add((context.Desert.Left - gap, context.Desert.Right + gap));
            if (context.Tundra != null) taken.Add((context.Tundra.Left - gap, context.Tundra.Right + gap));
            if (context.Void != null) taken.Add((context.Void.Left - gap, context.Void.Right + gap));
            taken.Sort();

            var room = new List<(int Left, int Right)>();
            int left = edgeDistance;
            foreach (var other in taken.Append((Left: context.Width - edgeDistance, Right: context.Width)))
            {
                if (other.Left > left) room.Add((left, other.Left - 1));
                left = Math.Max(left, other.Right + 1);
            }
            return room;
        }

        /// <summary>Chooses the place closest to the ground level of a few at random: mountains reach into the sky layer, which has no biomes.</summary>
        /// <param name="room">Where it can be. At least one stretch has to be as wide as it.</param>
        /// <returns>Its first column, and the lowest row of the surface over it.</returns>
        public static (int Left, int Lowest) Choose(WorldGenContext context, Random random, List<(int Left, int Right)> room, int width)
        {
            room = room.FindAll(place => place.Right - place.Left + 1 >= width);
            int bestLeft = 0, lowest = 0, closestToLevel = int.MaxValue;
            for (int i = 0; i < Attempts; i++)
            {
                var place = room[random.Next(room.Count)];
                int left = random.Next(place.Left, place.Right - width + 2);
                int furthestFromLevel = 0, bottom = 0;
                foreach (int y in context.Surface.AsSpan(left, width))
                {
                    furthestFromLevel = Math.Max(furthestFromLevel, Math.Abs(y - context.GroundLevel));
                    bottom = Math.Max(bottom, y);
                }
                if (furthestFromLevel >= closestToLevel) continue;
                closestToLevel = furthestFromLevel;
                bestLeft = left;
                lowest = bottom;
            }
            return (bestLeft, lowest);
        }
    }
}
