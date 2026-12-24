using System;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Turns the sand over caves to sandstone, or it would fall as soon as the player gets there.
    /// Must run after everything else that opens tiles.
    /// </summary>
    public class SandSupportPass : IWorldGenPass
    {
        public string Name => "Settling the sand";

        private const int MinThickness = 1;
        private const int MaxThickness = 3;

        public void Apply(WorldGenContext context, Random random)
        {
            for (int x = 0; x < context.Width; x++)
            {
                int thickness = random.Next(MinThickness, MaxThickness + 1);
                for (int y = 0; y < context.Height - 1; y++)
                {
                    if (context.Tiles[x, y] != (int)TileType.Sand || context.Tiles[x, y + 1] != (int)TileType.Air) continue;
                    for (int i = 0; i < thickness && context.Tiles[x, y - i] == (int)TileType.Sand; i++)
                    {
                        context.Tiles[x, y - i] = (int)TileType.Sandstone;
                    }
                }
            }
        }
    }
}
