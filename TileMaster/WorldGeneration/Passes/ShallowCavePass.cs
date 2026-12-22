using System;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>Digs small, mostly level burrows in the dirt. Many are closed off, to be found by digging.</summary>
    public class ShallowCavePass : IWorldGenPass
    {
        public string Name => "Digging burrows";

        /// <summary>Average tiles between burrows along the map.</summary>
        private const int Spacing = 42;
        /// <summary>Tiles kept closed between a burrow and the open air.</summary>
        private const int Roof = 9;

        public void Apply(WorldGenContext context, Random random)
        {
            void Paint(int x, int y)
            {
                if (context.IsGround(x, y - Roof)) context.Carve(x, y);
            }

            for (int i = 0; i < context.Width / Spacing; i++)
            {
                int x = random.Next(context.Width);
                var (top, bottom) = context.GetLayerRange(WorldLayer.Dirt, x);
                if (bottom - top < 15) continue;

                int y = random.Next(top + 5, bottom);
                int length = random.Next(18, 50) * (random.Next(2) == 0 ? 1 : -1);
                Brush.Tunnel(context, x, y, x + length, y + random.Next(-8, 13), 1.7f, 3f, random.Next(), Paint);
                if (random.Next(3) == 0)
                {
                    Brush.Blob(x, y, random.Next(6, 11), random.Next(3, 6), 0.4f, random.Next(), Paint, floor: 0.6f);
                }
            }
        }
    }
}
