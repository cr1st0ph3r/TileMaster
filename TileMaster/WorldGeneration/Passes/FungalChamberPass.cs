using System;
using TileMaster.Entity.Enums;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Opens a huge chamber, much larger than any cavern, in the middle of each place where the fungal biome will be.
    /// Must run before the caverns, which keep away from it. <see cref="TunnelPass"/> links it to those around,
    /// and <see cref="FungalPass"/> covers it all with fungi later.
    /// </summary>
    public class FungalChamberPass : IWorldGenPass
    {
        public string Name => "Opening fungal chambers";

        /// <summary>There is one chamber for every so many tiles of the map.</summary>
        private const int TilesPerChamber = 500000;
        /// <summary>Tiles between the middles of two of them.</summary>
        private const int Spacing = 260;
        private const int Attempts = 400;

        private const int MinRadiusX = 52, MaxRadiusX = 66;
        private const int MinRadiusY = 21, MaxRadiusY = 26;

        /// <summary>Tiles kept between a chamber and the frozen or sandy ground, the lava and the edges of the map.</summary>
        private const int Margin = 15;

        public void Apply(WorldGenContext context, Random random)
        {
            int wanted = Math.Max(1, context.Width * context.Height / TilesPerChamber);
            for (int i = 0; i < Attempts && context.FungalCaverns.Count < wanted; i++)
            {
                // Smaller ones when there is no room for the others
                float size = 1 - 0.4f * i / Attempts;
                int radiusX = (int)(random.Next(MinRadiusX, MaxRadiusX + 1) * size), radiusY = (int)(random.Next(MinRadiusY, MaxRadiusY + 1) * size);

                int left = radiusX + Margin, right = context.Width - radiusX - Margin;
                int top = Math.Max(context.RockLevel, context.GroundLevel + FungalPass.MinDepth) + radiusY + Margin;
                int bottom = Math.Min(context.LavaLevel, context.Height) - radiusY - Margin;
                if (left >= right || top >= bottom) continue;

                var chamber = new Cavern(random.Next(left, right), random.Next(top, bottom), radiusX, radiusY);
                if (context.FungalCaverns.Exists(other => AreTooClose(chamber, other)) || !IsSuitable(context, chamber)) continue;

                context.FungalCaverns.Add(chamber);
                context.Caverns.Add(chamber);
                Carve(context, chamber, random.Next());
            }
        }

        private static bool AreTooClose(Cavern a, Cavern b)
        {
            int dx = a.X - b.X, dy = a.Y - b.Y;
            return dx * dx + dy * dy < Spacing * Spacing;
        }

        private static bool IsSuitable(WorldGenContext context, Cavern chamber)
        {
            for (int x = chamber.X - chamber.RadiusX - Margin; x <= chamber.X + chamber.RadiusX + Margin; x += 4)
            {
                for (int y = chamber.Y - chamber.RadiusY - Margin; y <= chamber.Y + chamber.RadiusY + Margin; y += 4)
                {
                    if (!context.Contains(x, y)) continue;
                    if ((TileType)context.Tiles[x, y] is TileType.Snow or TileType.Ice or TileType.Sand or TileType.Sandstone
                        or TileType.VoidDirt or TileType.VoidStone) return false;
                    if (context.DarkForest?.Contains(x, y) == true) return false;
                }
            }
            return true;
        }

        /// <summary>A vault with an uneven ceiling, over a wide floor with hills and hollows.</summary>
        private static void Carve(WorldGenContext context, Cavern chamber, int seed)
        {
            for (int x = chamber.X - chamber.RadiusX; x <= chamber.X + chamber.RadiusX; x++)
            {
                float side = Math.Abs(x - chamber.X) / (float)chamber.RadiusX;
                float vault = MathF.Sqrt(1 - side * side);
                float bowl = MathF.Sqrt(1 - MathF.Pow(side, 6)); // steep only next to the walls

                float ceiling = chamber.RadiusY * vault * (0.95f + 0.5f * Noise.PerlinNoise2D(x * 0.05f, 0.5f, seed, 3));
                float floor = chamber.RadiusY * bowl * (0.75f + 0.55f * Noise.PerlinNoise2D(x * 0.045f, 9.5f, seed, 3));
                for (int y = (int)(chamber.Y - ceiling); y <= chamber.Y + floor; y++) context.Carve(x, y);
            }
        }
    }
}
