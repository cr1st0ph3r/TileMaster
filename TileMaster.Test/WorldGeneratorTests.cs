using TileMaster.Entity.Enums;
using TileMaster.WorldGeneration;
using TileMaster.WorldGeneration.Passes;
using Xunit;

namespace TileMaster.Test
{
    public class WorldGeneratorTests
    {
        // other tests shrink the map; use the size of a real one
        private static WorldGenContext CreateContext(int seed) =>
            new(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel);

        private static WorldGenContext Generate(int seed) =>
            WorldGenerator.Generate(CreateContext(seed), WorldGenerator.CreateDefaultPasses());

        /// <summary>Every air tile that can be reached from the sky without digging.</summary>
        private static bool[,] FindOpenAir(WorldGenContext world)
        {
            var open = new bool[world.Width, world.Height];
            var queue = new Queue<(int X, int Y)>();
            queue.Enqueue((0, 0));
            open[0, 0] = true;
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                {
                    if (!world.Contains(nx, ny) || open[nx, ny] || world.Tiles[nx, ny] != (int)TileType.Air) continue;
                    open[nx, ny] = true;
                    queue.Enqueue((nx, ny));
                }
            }
            return open;
        }

        [Fact]
        public void SameSeed_GivesTheSameWorld()
        {
            var first = Generate(1234);
            var second = Generate(1234);

            Assert.Equal(first.Tiles, second.Tiles);
            Assert.Equal(first.Walls, second.Walls);
            Assert.NotEqual(first.Tiles, Generate(1235).Tiles);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        [InlineData(99999999)]
        public void EveryCavern_CanBeReachedFromTheSurface(int seed)
        {
            var world = Generate(seed);
            var open = FindOpenAir(world);

            Assert.True(world.Caverns.Count > 50, $"only {world.Caverns.Count} caverns");
            Assert.All(world.Caverns, cavern => Assert.True(open[cavern.X, cavern.Y], $"{cavern} is closed off"));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Entrances_AreOnBothSidesOfTheSpawn_ButNotOnIt(int seed)
        {
            var world = Generate(seed);

            Assert.Contains(world.Entrances, x => x < world.SpawnX && x > world.SpawnX - 130);
            Assert.Contains(world.Entrances, x => x > world.SpawnX && x < world.SpawnX + 130);
            for (int x = world.SpawnX - 20; x <= world.SpawnX + 20; x++)
            {
                Assert.NotEqual((int)TileType.Air, world.Tiles[x, world.Surface[x]]);
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void DirtAndStone_AreFoundInEachOthersLayers(int seed)
        {
            var world = Generate(seed);
            int surfaceStone = 0, stoneInDirt = 0, dirtInRock = 0, granite = 0;
            for (int x = 0; x < world.Width; x++)
            {
                if (world.Tiles[x, world.Surface[x]] == (int)TileType.Stone) surfaceStone++;
                for (int y = world.Surface[x]; y < world.Height; y++)
                {
                    // far enough from the rock line to not count the transition
                    if (world.Tiles[x, y] == (int)TileType.Stone && y < world.RockLine[x] - 20) stoneInDirt++;
                    if (world.Tiles[x, y] == (int)TileType.Dirt && y > world.RockLine[x] + 20) dirtInRock++;
                    if (world.Tiles[x, y] == (int)TileType.Granite) granite++;
                }
            }
            Assert.InRange(surfaceStone, 10, world.Width / 4);
            Assert.True(stoneInDirt > 500, $"{stoneInDirt} stone in the dirt");
            Assert.True(dirtInRock > 3000, $"{dirtInRock} dirt in the rock");
            Assert.True(granite > 200, $"{granite} granite");
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void IronOre_IsFoundInTheRockLayersOnly(int seed)
        {
            var world = Generate(seed);
            int ore = 0, stone = 0;
            for (int x = 0; x < world.Width; x++)
                for (int y = 0; y < world.Height; y++)
                {
                    if (world.Tiles[x, y] == (int)TileType.Stone) stone++;
                    if (world.Tiles[x, y] != (int)TileType.IronOre) continue;
                    ore++;
                    // veins can wander a little out of the layer they start in
                    Assert.True(y > world.RockLine[x] - 30, $"ore at ({x}, {y}), rock starts at {world.RockLine[x]}");
                }
            Assert.InRange(ore / (double)stone, 0.002, 0.03);
        }

        [Fact]
        public void Deposits_StayInTheirBlocksAndNearTheirLayers()
        {
            var world = CreateContext(5);
            var rule = new DepositRule
            {
                Tile = TileType.Granite, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Deep,
                Density = 5, MinRadius = 2, MaxRadius = 4
            };
            WorldGenerator.Generate(world, new IWorldGenPass[] { new TerrainPass(), new RockLayerPass(), new DepositPass("Test", new[] { rule }) });

            var rows = new List<int>();
            for (int x = 0; x < world.Width; x++)
                for (int y = 0; y < world.Height; y++)
                    if (world.Tiles[x, y] == (int)TileType.Granite) rows.Add(y);

            Assert.NotEmpty(rows);
            Assert.True(rows.Min() >= world.DeepLevel - 10);
        }
    }
}
