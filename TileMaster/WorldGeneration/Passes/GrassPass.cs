using System;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>Plants grass on the dirt that faces the sky, except under water.</summary>
    public class GrassPass : IWorldGenPass
    {
        public string Name => "Planting grass";

        /// <summary>Grass goes this far down into the entrances.</summary>
        private const int MaxDepth = 12;

        public void Apply(WorldGenContext context, Random random)
        {
            for (int x = 0; x < context.Width; x++)
            {
                int y = context.Surface[x];
                while (y < context.Height && context.Tiles[x, y] == (int)TileType.Air) y++;

                if (y <= context.Surface[x] + MaxDepth && context.Tiles[x, y] == (int)TileType.Dirt && context.Water[x, y - 1] == 0)
                {
                    context.Tiles[x, y] = (int)TileType.DirtWithGrass;
                }
            }
        }
    }
}
