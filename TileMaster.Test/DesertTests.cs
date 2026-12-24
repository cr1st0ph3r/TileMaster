using TileMaster.Entity.Enums;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class DesertTests
    {
        private static WorldGenContext Generate(int seed) => WorldGenerator.Generate(
            new WorldGenContext(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, (int)(24 * Global.ChunkSize * 0.3), (int)(24 * Global.ChunkSize * 0.4)),
            WorldGenerator.CreateDefaultPasses());

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Sand_IsOnlyInTheDesert_AwayFromTheSpawn_AndNeverInMidAir(int seed)
        {
            var world = Generate(seed);
            Assert.True(world.Desert.Left > world.SpawnX + 100 || world.Desert.Right < world.SpawnX - 100);

            int sand = 0, sandySurface = 0;
            for (int x = 0; x < world.Width; x++)
            {
                if (world.Tiles[x, world.Surface[x]] == (int)TileType.Sand) sandySurface++;
                for (int y = 0; y < world.Height; y++)
                {
                    if (world.Tiles[x, y] != (int)TileType.Sand) continue;
                    sand++;
                    Assert.InRange(x, world.Desert.Left, world.Desert.Right);
                    Assert.NotEqual((int)TileType.Air, world.Tiles[x, y + 1]);
                }
            }
            int width = world.Desert.Right - world.Desert.Left;
            Assert.True(sandySurface > width / 2, $"{sandySurface} of {width}");
            Assert.True(sand > width * 15, $"{sand} sand");
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Sandstone_IsTheRockOfTheDesert_AndHoldsTheSandOverCaves(int seed)
        {
            var world = Generate(seed);
            int sandstone = 0, overCaves = 0;
            for (int x = 0; x < world.Width; x++)
            {
                for (int y = 1; y < world.Height - 1; y++)
                {
                    if (world.Tiles[x, y] != (int)TileType.Sandstone) continue;
                    sandstone++;
                    Assert.InRange(x, world.Desert.Left, world.Desert.Right);
                    Assert.Equal((int)TileType.Sand, world.Walls[x, y]); // only where there was sand
                    if (world.Tiles[x, y + 1] == (int)TileType.Air) overCaves++;
                }
            }
            Assert.True(sandstone > 50, $"{sandstone} sandstone");
            Assert.True(overCaves > 0);
        }

        [Fact]
        public void SomeDeserts_HaveAnOasis_AndNoOtherLakesOnTheSurface()
        {
            var worlds = new WorldGenContext[8];
            Parallel.For(0, worlds.Length, seed => worlds[seed] = Generate(seed));

            int oases = 0;
            foreach (var world in worlds)
            {
                var wet = Enumerable.Range(world.Desert.Left, world.Desert.Right - world.Desert.Left + 1)
                    .Where(x => world.Water[x, world.Surface[x] - 1] > 0).ToList();
                if (wet.Count > 0) oases++;
                Assert.All(wet, x => Assert.True(world.Desert.IsOasis(x)));
            }
            Assert.InRange(oases, 1, worlds.Length - 1);
        }

        [Fact]
        public void PlantDesert_PutsPalmsAroundWaterAndCactiElsewhere()
        {
            const int GroundY = 45;
            var map = TestHelper.CreateTestMap(12, 2);
            for (int x = 0; x < Global.MapWidth; x++) map.SetTile(map.GetTileAt(x, GroundY), (int)TileType.Sand);
            for (int x = 80; x <= 90; x++)
            {
                map.SetTile(map.GetTileAt(x, GroundY), (int)TileType.Water);
                map.SetTile(map.GetTileAt(x, GroundY + 1), (int)TileType.Sand);
            }

            WorldDecorator.PlantDesert(map, new Random(2));

            var feet = Enumerable.Range(0, Global.MapWidth).ToLookup(x => (TileType)map.GetTileAt(x, GroundY - 1).TileId);
            Assert.NotEmpty(feet[TileType.TreeTrunk]);
            Assert.All(feet[TileType.TreeTrunk], x => Assert.InRange(x, 60, 110));
            Assert.True(feet[TileType.Cactus].Count() > 5);
            Assert.All(feet[TileType.Cactus], x => Assert.False(x > 66 && x < 104));
        }
    }
}
