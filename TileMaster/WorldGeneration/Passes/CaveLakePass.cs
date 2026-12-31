using System;
using System.Linq;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>Fills the bottom of many caverns, and of some tunnels and small caves, with water.</summary>
    public class CaveLakePass : IWorldGenPass
    {
        public string Name => "Flooding caves";

        private const double CavernChance = 0.55;
        /// <summary>Pools are also tried at one random place for every so many tiles, most of which are not in a cave.</summary>
        private const int TilesPerPool = 2500;
        /// <summary>Anything smaller looks more like a leak than a lake.</summary>
        private const int MinSize = 12;
        /// <summary>Tiles around the caverns of the underworld without water.</summary>
        private const int WetMargin = 15;

        public void Apply(WorldGenContext context, Random random)
        {
            foreach (var cavern in context.Caverns)
            {
                if (random.NextDouble() >= CavernChance) continue;
                if (context.FungalCaverns.Contains(cavern))
                {
                    // Only in a hollow of the floor, as fungi don't grow in the water
                    Fill(context, cavern.X, cavern.Y, maxDepth: random.Next(3, 7), maxSize: cavern.RadiusX * 3);
                    continue;
                }
                Fill(context, cavern.X, cavern.Y, maxDepth: random.Next(3, Math.Max(5, cavern.RadiusY)), maxSize: cavern.RadiusX * cavern.RadiusY * 3 / 2);
            }

            for (int i = context.Width * context.Height / TilesPerPool; i > 0; i--)
            {
                int x = random.Next(context.Width), y = random.Next(context.Height);
                int maxDepth = random.Next(2, 6);
                if (context.IsGround(x, y)) Fill(context, x, y, maxDepth, maxSize: 90);
            }
        }

        private static void Fill(WorldGenContext context, int x, int y, int maxDepth, int maxSize)
        {
            if (context.Enclaves.Any(enclave => enclave.Contains(x, y))) return; // geodes have their own, and dungeons are dry

            var lake = Lake.FindDeepest(context, x, y, maxDepth, maxSize);
            if (lake == null || lake.Tiles.Count < MinSize) return;
            // Water that ran down into the underworld would be gone at once
            var (lowestX, lowestY) = lake.Tiles[0];
            if (context.UnderworldCaverns.Exists(cavern => cavern.Contains(lowestX, lowestY, WetMargin))) return;
            lake.Fill(context);
        }
    }
}
