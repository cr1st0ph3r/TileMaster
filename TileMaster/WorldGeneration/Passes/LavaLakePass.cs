using System;
using System.Linq;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>Fills the bottom of most caverns in the depths, and of tunnels and small caves there, with lava.</summary>
    public class LavaLakePass : IWorldGenPass
    {
        public string Name => "Melting the depths";

        private const double CavernChance = 0.75;
        /// <summary>Pools are also tried at one random place for every so many tiles, most of which are not in a cave.</summary>
        private const int TilesPerPool = 600;
        private const int MinSize = 8;

        public void Apply(WorldGenContext context, Random random)
        {
            foreach (var cavern in context.Caverns)
            {
                if (cavern.Y < context.LavaLevel || random.NextDouble() >= CavernChance) continue;
                Fill(context, cavern.X, cavern.Y, maxDepth: random.Next(3, Math.Max(5, cavern.RadiusY)), maxSize: cavern.RadiusX * cavern.RadiusY * 3 / 2);
            }

            for (int i = context.Width * (context.Height - context.LavaLevel) / TilesPerPool; i > 0; i--)
            {
                int x = random.Next(context.Width), y = random.Next(context.LavaLevel, context.Height);
                int maxDepth = random.Next(2, 6);
                if (context.IsGround(x, y)) Fill(context, x, y, maxDepth, maxSize: 90);
            }
        }

        private static void Fill(WorldGenContext context, int x, int y, int maxDepth, int maxSize)
        {
            if (context.Enclaves.Any(enclave => enclave.Contains(x, y))) return;
            var lake = Lake.FindDeepest(context, x, y, maxDepth, maxSize, top: context.LavaLevel);
            if (lake != null && lake.Tiles.Count >= MinSize) lake.Fill(context, lava: true);
        }
    }
}
