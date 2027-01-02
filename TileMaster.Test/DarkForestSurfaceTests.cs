using TileMaster.Entity.Enums;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using TileMaster.WorldGeneration.Passes;
using Xunit;

namespace TileMaster.Test
{
    public class DarkForestSurfaceTests
    {
        private static WorldGenContext Generate(int seed, bool wild = true)
        {
            TestHelper.Initialize();
            var world = new WorldGenContext(seed, WorldSize.Small.Width * Global.ChunkSize, WorldSize.Small.Height * Global.ChunkSize, Global.GroundLevel, Global.RockLevel);
            return WorldGenerator.Generate(world, WorldGenerator.CreateDefaultPasses().Where(pass => wild || pass is not DarkForestSurfacePass));
        }

        private static bool IsAir(WorldGenContext world, int x, int y) => world.Tiles[x, y] == (int)TileType.Air;

        /// <summary>Open tiles with ground above them, not deeper than the surface goes.</summary>
        private static int CountRoofed(WorldGenContext world)
        {
            int roofed = 0;
            for (int x = world.DarkForest.Left; x <= world.DarkForest.Right; x++)
            {
                bool roof = false;
                for (int y = 0; y < world.DarkForest.Level; y++)
                {
                    if (!IsAir(world, x, y)) roof = true;
                    else if (roof) roofed++;
                }
            }
            return roofed;
        }

        [Theory]
        [InlineData(1)]
        [InlineData(5)]
        [InlineData(9)]
        [InlineData(77)]
        public void Surface_IsFullOfHollows_AndOnlyThatOfTheForest(int seed)
        {
            var world = Generate(seed);
            var plain = Generate(seed, wild: false);
            var forest = world.DarkForest;
            Assert.Equal(plain.DarkForest, forest);

            int wildRoofed = CountRoofed(world), plainRoofed = CountRoofed(plain);
            Assert.True(wildRoofed > plainRoofed + 400, $"{wildRoofed} open tiles under a roof, {plainRoofed} without the pass");

            int ceilings = 0;
            for (int x = forest.Left; x <= forest.Right; x++)
            {
                Assert.True(world.Surface[x] >= Math.Min(plain.Surface[x] - 12, world.GroundLevel - 49), $"column {x} reaches into the sky layer");
                for (int y = 0; y < forest.Level; y++)
                {
                    if (world.Tiles[x, y] == (int)TileType.DarkForestGrass && IsAir(world, x, y + 1)) ceilings++;
                }
            }
            Assert.True(ceilings > 60, $"{ceilings} blocks of grass on ceilings");
        }

        [Fact]
        public void OtherGround_KeepsItsShape()
        {
            var random = new Random(1);
            var world = new WorldGenContext(3, 600, 500, Global.GroundLevel, Global.RockLevel);
            new TerrainPass().Apply(world, random);
            new RockLayerPass().Apply(world, random);
            var before = (int[])world.Surface.Clone();

            new DarkForestSurfacePass().Apply(world, random); // there is no forest
            Assert.Equal(before, world.Surface);

            world.DarkForest = new DarkForest(100, 400, before[100..401].Max(), 300);
            new DarkForestSurfacePass().Apply(world, random);
            Assert.NotEqual(before, world.Surface);
            Assert.Equal(before[..100], world.Surface[..100]);
            Assert.Equal(before[401..], world.Surface[401..]);
        }

        [Fact]
        public void Pools_LieOnTopOfHollows_AndNeverRunOut()
        {
            int raised = 0;
            foreach (int seed in new[] { 1, 5, 77 })
            {
                var world = Generate(seed);
                var forest = world.DarkForest;
                for (int x = forest.Left; x <= forest.Right; x++)
                {
                    bool water = false;
                    for (int y = 1; y < forest.Level; y++)
                    {
                        if (world.Water[x, y] == 0)
                        {
                            if (water && IsAir(world, x, y) && y > world.Surface[x]) { raised++; break; }
                            continue;
                        }
                        water = true;
                        foreach (var (nextX, nextY) in new[] { (x - 1, y), (x + 1, y), (x, y + 1) })
                            Assert.False(IsAir(world, nextX, nextY) && world.Water[nextX, nextY] == 0, $"seed {seed}: the water at {x}, {y} runs out");
                    }
                }
            }
            Assert.True(raised > 10, $"{raised} columns of water over an open place");
        }
    }
}
