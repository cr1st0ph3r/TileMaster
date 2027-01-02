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
            if (context.DarkForest != null) ClearOldHillsides(context, context.DarkForest);
        }

        /// <summary>
        /// The arches of the dark forest open to the side, far below the surface: there the wall goes away where nothing is above it
        /// any more and the sky is next to it, and so do specks of it. Shafts, with ground on both sides, keep theirs.
        /// </summary>
        private static void ClearOldHillsides(WorldGenContext context, DarkForest forest)
        {
            bool IsOpen(int x, int y) => context.Tiles[x, y] == (int)TileType.Air;

            var isUnderTheSky = new bool[context.Width];
            Array.Fill(isUnderTheSky, true, forest.Left, forest.Right - forest.Left + 1);
            for (int y = 0; y <= forest.Level; y++)
            {
                for (int x = forest.Left; x <= forest.Right; x++)
                {
                    if (!IsOpen(x, y))
                    {
                        isUnderTheSky[x] = false;
                        continue;
                    }

                    int start = x;
                    bool reachesSky = false;
                    for (; x <= forest.Right && IsOpen(x, y); x++) reachesSky |= context.Walls[x, y] == (int)TileType.Air;
                    for (int open = start; reachesSky && open < x; open++)
                    {
                        if (isUnderTheSky[open]) context.Walls[open, y] = (int)TileType.Air;
                    }
                    x--; // the loop goes on to the block that ends the gap
                }
            }

            // Specks of wall alone in the sky
            for (int y = 1; y <= forest.Level; y++)
            {
                for (int x = forest.Left; x <= forest.Right; x++)
                {
                    if (!IsOpen(x, y) || context.Walls[x, y] == (int)TileType.Air) continue;
                    int around = -1; // without itself
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            if (!IsOpen(x + dx, y + dy) || context.Walls[x + dx, y + dy] != (int)TileType.Air) around++;
                        }
                    }
                    if (around < 3) context.Walls[x, y] = (int)TileType.Air;
                }
            }
        }
    }
}
