using System;
using System.Linq;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Opens large chambers in the rock, spaced apart and growing with depth.
    /// They are the landmarks that the tunnels link together.
    /// </summary>
    public class CavernPass : IWorldGenPass
    {
        public string Name => "Opening caverns";

        /// <summary>Solid tiles left between caverns, sideways and up and down.</summary>
        private const int GapX = 26;
        private const int GapY = 20;

        public void Apply(WorldGenContext context, Random random)
        {
            int attempts = context.Width * context.Height / 200;
            for (int i = 0; i < attempts; i++)
            {
                int x = random.Next(context.Width);
                int top = context.GetLayerRange(WorldLayer.Rock, x).Top + 12;
                if (top >= context.Height) continue;
                int y = random.Next(top, context.Height);

                float depth = (y - top) / (float)(context.Height - top); // 0 at the top of the rock, 1 at the bottom
                // a few are much larger than the rest
                float size = 0.6f + 1.3f * MathF.Pow(random.NextSingle(), 2);
                var cavern = new Cavern(x, y, (int)((13 + 15 * depth) * size), (int)((6 + 6 * depth) * size));

                if (x - cavern.RadiusX < 10 || x + cavern.RadiusX > context.Width - 10 || y + cavern.RadiusY > context.Height - 10) continue;
                if (context.Caverns.Exists(other => AreTooClose(cavern, other))) continue;
                if (context.UnderworldCaverns.Exists(other => y + cavern.RadiusY > other.Top - GapY && x + cavern.RadiusX > other.Left - GapX && x - cavern.RadiusX < other.Right + GapX)) continue;
                if (context.Enclaves.Any(enclave => AreTooClose(cavern, new Cavern(enclave.X, enclave.Y, enclave.RadiusX, enclave.RadiusY)))) continue;

                context.Caverns.Add(cavern);
                Carve(context, cavern, random);
            }
        }

        private static bool AreTooClose(Cavern a, Cavern b)
        {
            float dx = (a.X - b.X) / (float)(a.RadiusX + b.RadiusX + GapX);
            float dy = (a.Y - b.Y) / (float)(a.RadiusY + b.RadiusY + GapY);
            return dx * dx + dy * dy < 1;
        }

        private static void Carve(WorldGenContext context, Cavern cavern, Random random)
        {
            // overlapping lobes at different heights look less like a plain ellipse
            Brush.Blob(cavern.X, cavern.Y, cavern.RadiusX * 0.7f, cavern.RadiusY, 0.45f, random.Next(), context.Carve, floor: 0.6f);
            foreach (int side in new[] { -1, 1 })
            {
                float size = 0.4f + 0.4f * random.NextSingle();
                Brush.Blob(cavern.X + side * cavern.RadiusX * 0.6f, cavern.Y + (random.NextSingle() - 0.5f) * cavern.RadiusY,
                    cavern.RadiusX * size, cavern.RadiusY * size, 0.45f, random.Next(), context.Carve, floor: 0.6f);
            }
        }
    }
}
