using System;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>Plants grass on the dirt that faces the sky, except under water, and on the dirt of the void also under lava. The ash of the underworld and the mud of the dark forest get their own everywhere.</summary>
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

                if (y == context.Height || y > context.Surface[x] + MaxDepth) continue;
                bool isDry = context.Water[x, y - 1] == 0;
                if (context.Tiles[x, y] == (int)TileType.Dirt && isDry) context.Tiles[x, y] = (int)TileType.DirtWithGrass;
                if (context.Tiles[x, y] == (int)TileType.VoidDirt && (isDry || context.Lava[x, y - 1])) context.Tiles[x, y] = (int)TileType.VoidGrass;
            }

            if (context.DarkForest is DarkForest forest)
            {
                for (int y = 1; y <= forest.Level + forest.Depth; y++)
                {
                    for (int x = forest.Left; x <= forest.Right; x++)
                    {
                        if (context.Tiles[x, y] == (int)TileType.Mud && forest.Contains(x, y) && FungalPass.CanGrowGrass(context, x, y)) context.Tiles[x, y] = (int)TileType.DarkForestGrass;
                    }
                }
            }

            foreach (var cavern in context.UnderworldCaverns)
            {
                for (int x = cavern.Left; x <= cavern.Right; x++)
                {
                    for (int y = cavern.Top; y <= cavern.Bottom + 1; y++)
                    {
                        if (context.Tiles[x, y] == (int)TileType.Ash && context.Tiles[x, y - 1] == (int)TileType.Air) context.Tiles[x, y] = (int)TileType.AshGrass;
                    }
                }
            }
        }
    }
}
