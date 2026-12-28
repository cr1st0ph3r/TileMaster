using System;
using System.Collections.Generic;
using System.Linq;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Turns half of the bodies of water of the void into lava, on the surface and in the caves.
    /// Must run after all the water is placed.
    /// </summary>
    public class VoidLakePass : IWorldGenPass
    {
        public string Name => "Boiling the lakes of the void";

        public void Apply(WorldGenContext context, Random random)
        {
            if (context.Void == null) return;

            var bodies = FindWater(context).Where(body => body.Count(tile => context.Void.Contains(tile.X, tile.Y)) * 2 > body.Count).ToArray();
            random.Shuffle(bodies);
            foreach (var (x, y) in bodies.Take((bodies.Length + 1) / 2).SelectMany(body => body)) context.Lava[x, y] = true;
        }

        /// <summary>The tiles of each body of water that reaches the void, also those outside. Tiles that touch at a corner are the same one.</summary>
        public static List<List<(int X, int Y)>> FindWater(WorldGenContext context)
        {
            var bodies = new List<List<(int X, int Y)>>();
            var found = new bool[context.Width, context.Height];
            for (int x = context.Void.Left; x <= context.Void.Right; x++)
            {
                for (int y = 0; y < context.Height; y++)
                {
                    if (!context.Void.Contains(x, y) || found[x, y] || !IsWater(context, x, y)) continue;

                    var body = new List<(int X, int Y)> { (x, y) };
                    found[x, y] = true;
                    for (int i = 0; i < body.Count; i++)
                    {
                        for (int nearX = body[i].X - 1; nearX <= body[i].X + 1; nearX++)
                        {
                            for (int nearY = body[i].Y - 1; nearY <= body[i].Y + 1; nearY++)
                            {
                                if (!IsWater(context, nearX, nearY) || found[nearX, nearY]) continue;
                                found[nearX, nearY] = true;
                                body.Add((nearX, nearY));
                            }
                        }
                    }
                    bodies.Add(body);
                }
            }
            return bodies;
        }

        private static bool IsWater(WorldGenContext context, int x, int y) =>
            context.Contains(x, y) && context.Water[x, y] > 0 && !context.Lava[x, y];
    }
}
