using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Manager;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Opens small air pockets full of moss in the rock. Nothing connects them to the caves, so their moss
    /// stays inside until the player digs a way in. Must run after everything else that opens tiles.
    /// </summary>
    public class MossPocketPass : IWorldGenPass
    {
        public string Name => "Growing moss";

        /// <summary>Solid tiles left between a pocket and any other open tile, and between it and the snow and ice, where moss does not grow.</summary>
        public const int Seal = 5;

        /// <summary>There is one pocket for every so many tiles of the map.</summary>
        private const int TilesPerPocket = 24000;
        private const int AttemptsPerPocket = 200;

        public void Apply(WorldGenContext context, Random random)
        {
            int wanted = context.Width * context.Height / TilesPerPocket;
            int firstType = random.Next(MossManager.Types.Length);
            for (int i = wanted * AttemptsPerPocket; i > 0 && context.MossPockets.Count < wanted; i--)
            {
                int x = random.Next(context.Width);
                int top = context.GetLayerRange(WorldLayer.Rock, x).Top;
                if (top >= context.Height) continue;
                int y = random.Next(top, context.Height);

                var pocket = new List<(int X, int Y)>();
                Brush.Blob(x, y, random.Next(5, 12), random.Next(3, 7), 0.35f, random.Next(), (tileX, tileY) => pocket.Add((tileX, tileY)), floor: 0.7f);
                if (!pocket.TrueForAll(tile => IsSealed(context, tile.X, tile.Y))) continue;

                // taking turns, so every world has all of them
                var type = MossManager.Types[(firstType + context.MossPockets.Count) % MossManager.Types.Length];
                Open(context, pocket, type);
                context.MossPockets.Add((x, y));
            }
        }

        private static bool IsSealed(WorldGenContext context, int x, int y)
        {
            for (int nearX = x - Seal; nearX <= x + Seal; nearX++)
            {
                for (int nearY = y - Seal; nearY <= y + Seal; nearY++)
                {
                    // Most of the dark forest is mud, where it doesn't grow either
                    if (!context.IsGround(nearX, nearY) || context.DarkForest?.Contains(nearX, nearY) == true ||
                        (TileType)context.Tiles[nearX, nearY] is TileType.Air or TileType.Snow or TileType.Ice or TileType.FungalGrass
                            or TileType.VoidDirt or TileType.VoidStone or TileType.VoidGranite or TileType.VoidOre
                            or TileType.Ash or TileType.Basalt or TileType.AshGrass
                            or TileType.Quartz or TileType.Amethyst or TileType.Citrine or TileType.DungeonBrick) return false;
                }
            }
            return true;
        }

        private static void Open(WorldGenContext context, List<(int X, int Y)> pocket, TileType moss)
        {
            foreach (var (x, y) in pocket) context.Tiles[x, y] = (int)TileType.Air;
            foreach (var (x, y) in pocket)
            {
                for (int nearX = x - 1; nearX <= x + 1; nearX++)
                {
                    for (int nearY = y - 1; nearY <= y + 1; nearY++)
                    {
                        // moss needs stone, so patches of dirt give way; ores stay
                        var tile = (TileType)context.Tiles[nearX, nearY];
                        if (tile == TileType.Stone || tile == TileType.Dirt) context.Tiles[nearX, nearY] = (int)moss;
                    }
                }
            }
        }
    }
}
