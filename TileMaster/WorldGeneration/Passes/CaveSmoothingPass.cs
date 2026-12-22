using System;
using System.Collections.Generic;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>Rounds off the caves and removes holes and floating bits too small to matter.</summary>
    public class CaveSmoothingPass : IWorldGenPass
    {
        public string Name => "Smoothing caves";

        private const int Rounds = 2;
        private const int MinCaveSize = 40;
        private const int MinIslandSize = 30;

        public void Apply(WorldGenContext context, Random random)
        {
            for (int i = 0; i < Rounds; i++) Smooth(context);
            Flip(context, cave: true, MinCaveSize);
            Flip(context, cave: false, MinIslandSize);
        }

        private static void Smooth(WorldGenContext context)
        {
            var before = (bool[,])context.Caves.Clone();
            for (int x = WorldGenContext.Border; x < context.Width - WorldGenContext.Border; x++)
            {
                for (int y = context.Surface[x]; y < context.Height - WorldGenContext.Border; y++)
                {
                    int caves = 0, solids = 0;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            // the sky is neither, so the surface keeps its shape away from the entrances
                            if (before[x + dx, y + dy]) caves++;
                            else if (context.IsGround(x + dx, y + dy)) solids++;
                        }
                    }
                    if (caves >= 5) context.Caves[x, y] = true;
                    else if (solids >= 6) context.Caves[x, y] = false;
                }
            }
        }

        /// <summary>Turns connected areas of cave (or of solid ground) smaller than the limit into the opposite.</summary>
        private static void Flip(WorldGenContext context, bool cave, int minSize)
        {
            var visited = new bool[context.Width, context.Height];
            var area = new List<(int X, int Y)>();
            for (int startX = 0; startX < context.Width; startX++)
            {
                for (int startY = context.Surface[startX]; startY < context.Height; startY++)
                {
                    if (visited[startX, startY] || context.Caves[startX, startY] != cave) continue;

                    area.Clear();
                    area.Add((startX, startY));
                    visited[startX, startY] = true;
                    for (int i = 0; i < area.Count; i++)
                    {
                        var (x, y) = area[i];
                        foreach (var (nextX, nextY) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                        {
                            if (!context.IsGround(nextX, nextY) || visited[nextX, nextY] || context.Caves[nextX, nextY] != cave) continue;
                            visited[nextX, nextY] = true;
                            area.Add((nextX, nextY));
                        }
                    }

                    if (area.Count >= minSize) continue;
                    foreach (var (x, y) in area) context.Caves[x, y] = !cave;
                }
            }
        }
    }
}
