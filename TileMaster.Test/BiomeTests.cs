using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class BiomeTests
    {
        private const int GroundRow = 60;
        private const int Tile = 16;

        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
        private static readonly Rectangle Persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);

        /// <summary>Flat ground in daylight, with the block that <paramref name="ground"/> gives for each column and row.</summary>
        private static Map.Map CreateMap(Func<int, int, TileType> ground)
        {
            var map = TestHelper.CreateTestMap(6, 4, GroundRow);
            for (int y = 0; y < map.TilesHigh; y++)
                for (int x = 0; x < map.TilesWide; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (y >= GroundRow)
                    {
                        tile.TileId = (int)ground(x, y);
                        tile.IsOccupied = tile.IsSolid = true;
                    }
                    tile.SetColor(255, 255, 255);
                }
            return map;
        }

        private static ReferenceMob SandSlime => DataLoader.LoadMobs(DataLoader.LoadItems(null))[(int)Mobs.SandSlime];

        [Theory]
        [InlineData(TileType.Dirt, Biome.Forest)]
        [InlineData(TileType.DirtWithGrass, Biome.Forest)]
        [InlineData(TileType.Sand, Biome.Desert)]
        [InlineData(TileType.Sandstone, Biome.Desert)]
        [InlineData(TileType.Snow, Biome.TundraForest)]
        [InlineData(TileType.Ice, Biome.TundraForest)]
        [InlineData(TileType.Stone, null)]
        public void Biome_ComesFromTheMostCommonBlock(TileType most, Biome? expected)
        {
            foreach (var other in new[] { TileType.Dirt, TileType.Sand, TileType.Stone })
            {
                // One block in three is of another kind
                var map = CreateMap((x, y) => (x + y) % 3 == 0 ? other : most);
                Assert.Equal(expected, BiomeFinder.GetBiome(map, 90, GroundRow - 1));
            }
        }

        [Theory]
        [InlineData(TileType.Clay)]
        [InlineData(TileType.Mud)]
        public void ClayAndMud_DoNotChangeTheBiome(TileType soil)
        {
            var map = CreateMap((x, y) => (x + y) % 3 == 0 ? TileType.Sand : soil);
            Assert.Equal(Biome.Desert, BiomeFinder.GetBiome(map, 90, GroundRow - 1));
        }

        [Fact]
        public void Biome_IsOnlyOnTheSurface()
        {
            var map = CreateMap((x, y) => TileType.Sand);
            Assert.Equal(Biome.Desert, BiomeFinder.GetBiome(map, 90, GroundRow - 1));

            map.GroundLevel = GroundRow - 60; // puts the ground in the caverns
            Assert.Null(BiomeFinder.GetBiome(map, 90, GroundRow - 1));
        }

        [Fact]
        public void Biome_IsNone_WhereThereAreNoBlocks()
        {
            var map = CreateMap((x, y) => TileType.Sand);
            Assert.Null(BiomeFinder.GetBiome(map, 90, GroundRow - BiomeFinder.Below - 1));
            Assert.Null(BiomeFinder.GetBiome(map, -500, GroundRow));
        }

        [Fact]
        public void SandSlime_DoesNotAppearInTheForest()
        {
            var map = CreateMap((x, y) => TileType.Dirt);
            for (int seed = 0; seed < 20; seed++)
                Assert.False(new MobManager(map, null, null, new Random(seed)).TryFindSpawnPosition(SandSlime, Screen, Persistence, out _));
        }

        [Fact]
        public void SandSlime_AppearsOnTheDesertSide_WhenTheForestIsAlsoInRange()
        {
            const int Edge = 96;
            var map = CreateMap((x, y) => x < Edge ? TileType.Dirt : TileType.Sand);
            int found = 0;
            for (int seed = 0; seed < 50; seed++)
            {
                if (!new MobManager(map, null, null, new Random(seed)).TryFindSpawnPosition(SandSlime, Screen, Persistence, out Vector2 position)) continue;
                found++;
                Assert.True(position.X >= Edge * Tile, $"appeared at column {position.X / Tile}");
            }
            Assert.True(found > 25, $"{found} of 50");
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void GeneratedWorlds_HaveEachBiomeWhereItWasPut_AndNowhereElse(int seed)
        {
            const int WidthChunks = 48, HeightChunks = 24;
            int height = HeightChunks * Global.ChunkSize;
            var world = WorldGenerator.Generate(
                new WorldGenContext(seed, WidthChunks * Global.ChunkSize, height, (int)(height * 0.3), (int)(height * 0.4)),
                WorldGenerator.CreateDefaultPasses());

            var map = TestHelper.CreateTestMap(WidthChunks, HeightChunks, world.GroundLevel);
            for (int y = 0; y < world.Height; y++)
                for (int x = 0; x < world.Width; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    tile.TileId = world.Tiles[x, y];
                    tile.IsOccupied = tile.TileId != (int)TileType.Air;
                }

            int desert = 0, forest = 0, tundra = 0, columns = 0, tundraColumns = 0, inVoid = 0, voidColumns = 0, inDark = 0, darkColumns = 0, others = 0;
            for (int x = 0; x < world.Width; x++)
            {
                var biome = BiomeFinder.GetBiome(map, x, world.Surface[x] - 1);
                // The tops of the mountains are in the sky, where there are no biomes
                bool hasBiome = map.GetLayer(world.Surface[x] - 1) == Layer.Surface;
                if (x >= world.Desert.Left && x <= world.Desert.Right)
                {
                    columns++;
                    if (biome == Biome.Desert) desert++;
                }
                else if (x >= world.Tundra.Left && x <= world.Tundra.Right)
                {
                    if (hasBiome) tundraColumns++;
                    if (biome == Biome.TundraForest) tundra++;
                }
                else if (world.Void != null && x >= world.Void.Left && x <= world.Void.Right)
                {
                    if (hasBiome) voidColumns++;
                    if (biome == Biome.Void) inVoid++;
                }
                else if (world.DarkForest != null && x >= world.DarkForest.Left && x <= world.DarkForest.Right)
                {
                    if (hasBiome) darkColumns++;
                    if (biome == Biome.DarkForest) inDark++;
                }
                else
                {
                    if (world.Void == null || x < world.Void.Left - BiomeFinder.HalfWidth || x > world.Void.Right + BiomeFinder.HalfWidth) Assert.NotEqual(Biome.Void, biome);
                    if (world.DarkForest == null || x < world.DarkForest.Left - BiomeFinder.HalfWidth || x > world.DarkForest.Right + BiomeFinder.HalfWidth) Assert.NotEqual(Biome.DarkForest, biome);
                    if (x < world.Tundra.Left - BiomeFinder.HalfWidth || x > world.Tundra.Right + BiomeFinder.HalfWidth) Assert.NotEqual(Biome.TundraForest, biome);
                    if (x < world.Desert.Left - BiomeFinder.HalfWidth || x > world.Desert.Right + BiomeFinder.HalfWidth) Assert.NotEqual(Biome.Desert, biome);
                    if (hasBiome) others++;
                    if (biome == Biome.Forest) forest++;
                }
            }
            Assert.True(desert > columns * 0.8, $"{desert} of {columns} columns of the desert");
            Assert.True(tundra > tundraColumns * 0.8, $"{tundra} of {tundraColumns} columns of the tundra");
            Assert.True(tundraColumns > (world.Tundra.Right - world.Tundra.Left) / 2, $"only {tundraColumns} columns of the tundra are on the surface layer");
            Assert.True(inVoid >= voidColumns * 0.8, $"{inVoid} of {voidColumns} columns of the void");
            Assert.True(inDark >= darkColumns * 0.8, $"{inDark} of {darkColumns} columns of the dark forest");
            Assert.True(forest > others * 0.8, $"{forest} of {others} other columns");
        }
    }
}
