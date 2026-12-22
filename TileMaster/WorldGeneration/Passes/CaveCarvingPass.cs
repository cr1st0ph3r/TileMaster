using System;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>Empties the tiles that the cave passes marked.</summary>
    public class CaveCarvingPass : IWorldGenPass
    {
        public string Name => "Carving caves";

        /// <summary>Entrances have no wall this far down, so the sky shows through instead of the old outline of the hill.</summary>
        private const int OpenWallDepth = 6;

        public void Apply(WorldGenContext context, Random random)
        {
            for (int x = 0; x < context.Width; x++)
            {
                int openDepth = OpenWallDepth + random.Next(-1, 2);
                for (int y = context.Surface[x]; y < context.Height; y++)
                {
                    if (!context.Caves[x, y]) continue;
                    context.Tiles[x, y] = (int)TileType.Air;
                    if (y < context.Surface[x] + openDepth) context.Walls[x, y] = (int)TileType.Air;
                }
            }
        }
    }
}
