using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>Scatters blocks as described by a list of rules.</summary>
    public class DepositPass : IWorldGenPass
    {
        /// <summary>Tiles after which a vein changes direction.</summary>
        private const int VeinSegment = 3;

        private readonly IReadOnlyList<DepositRule> rules;

        public string Name { get; }

        public DepositPass(string name, IReadOnlyList<DepositRule> rules)
        {
            Name = name;
            this.rules = rules;
        }

        public void Apply(WorldGenContext context, Random random)
        {
            foreach (var rule in rules)
            {
                // each rule gets its own numbers, so changing one does not move the deposits of the next
                var ruleRandom = new Random(random.Next());
                foreach (var layer in Enum.GetValues<WorldLayer>())
                {
                    if (rule.Layers.HasFlag(layer)) Scatter(context, rule, layer, ruleRandom);
                }
            }
        }

        private static void Scatter(WorldGenContext context, DepositRule rule, WorldLayer layer, Random random)
        {
            // the chance of each column depends on how thick the layer is there, which spreads deposits evenly
            for (int x = 0; x < context.Width; x++)
            {
                var (top, bottom) = context.GetLayerRange(layer, x);
                if (top >= bottom) continue;

                double expected = (bottom - top) * rule.Density / 10000.0;
                int count = (int)expected + (random.NextDouble() < expected % 1 ? 1 : 0);
                for (int i = 0; i < count; i++) Place(context, rule, x, random.Next(top, bottom), random);
            }
        }

        private static void Place(WorldGenContext context, DepositRule rule, int x, int y, Random random)
        {
            if (rule.Shape == DepositShape.Cluster)
            {
                PlaceCluster(context, rule, x, y, random);
                return;
            }

            void Paint(int tileX, int tileY)
            {
                if (!context.Contains(tileX, tileY)) return;

                var replaced = (TileType)context.Tiles[tileX, tileY];
                if (!rule.Replaces.Contains(replaced)) return;
                context.Tiles[tileX, tileY] = (int)(replaced == TileType.Sand ? rule.TileInSand ?? rule.Tile : rule.Tile);
            }

            // squared, so most are small and a few stand out
            float size = random.NextSingle() * random.NextSingle();
            float radius = rule.MinRadius + (rule.MaxRadius - rule.MinRadius) * size;
            if (rule.Shape == DepositShape.Blob)
            {
                float flatness = 0.4f + 0.5f * random.NextSingle();
                Brush.Blob(x, y, radius, radius * flatness, 0.5f, random.Next(), Paint);
            }
            else
            {
                float angle = random.NextSingle() * MathF.PI * 2;
                int length = random.Next(rule.MinLength, rule.MaxLength + 1);
                float startX = x, startY = y;
                for (int moved = 0; moved < length; moved += VeinSegment)
                {
                    float endX = startX + MathF.Cos(angle) * VeinSegment, endY = startY + MathF.Sin(angle) * VeinSegment;
                    Brush.Tunnel(context, startX, startY, endX, endY, rule.MinRadius, radius, random.Next(), Paint, aroundEnclaves: false);
                    (startX, startY) = (endX, endY);
                    angle += (random.NextSingle() - 0.5f) * 2.5f;
                }
            }
        }

        /// <summary>Grows from a tile to random ones beside it. It never touches another of the same block, as both would look like a larger one.</summary>
        private static void PlaceCluster(WorldGenContext context, DepositRule rule, int x, int y, Random random)
        {
            int size = random.Next(rule.MinTiles, rule.MaxTiles + 1);
            var cluster = new List<(int X, int Y)>();
            var next = new List<(int X, int Y)> { (x, y) };
            while (cluster.Count < size && next.Count > 0)
            {
                int i = random.Next(next.Count);
                var tile = next[i];
                next.RemoveAt(i);
                if (cluster.Contains(tile) || !CanJoin(tile.X, tile.Y)) continue;

                cluster.Add(tile);
                next.AddRange(new[] { (tile.X - 1, tile.Y), (tile.X + 1, tile.Y), (tile.X, tile.Y - 1), (tile.X, tile.Y + 1) });
            }
            if (cluster.Count < rule.MinTiles) return;

            foreach (var (tileX, tileY) in cluster) context.Tiles[tileX, tileY] = (int)rule.Tile;

            bool CanJoin(int tileX, int tileY)
            {
                if (!context.Contains(tileX, tileY) || !rule.Replaces.Contains((TileType)context.Tiles[tileX, tileY])) return false;
                for (int nearX = tileX - 1; nearX <= tileX + 1; nearX++)
                {
                    for (int nearY = tileY - 1; nearY <= tileY + 1; nearY++)
                    {
                        if (context.Contains(nearX, nearY) && context.Tiles[nearX, nearY] == (int)rule.Tile) return false;
                    }
                }
                return true;
            }
        }
    }
}
