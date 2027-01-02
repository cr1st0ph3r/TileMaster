using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class TundraTests
    {
        private const int GroundY = 45;
        private const int X = 48;

        private static WorldGenContext Generate(int seed) => WorldGenerator.Generate(
            new WorldGenContext(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, (int)(24 * Global.ChunkSize * 0.3), (int)(24 * Global.ChunkSize * 0.4)),
            WorldGenerator.CreateDefaultPasses());

        private static Map.Map CreateMap(int width)
        {
            var map = TestHelper.CreateTestMap(width, 2);
            for (int x = 0; x < map.TilesWide; x++) map.SetTile(map.GetTileAt(x, GroundY), (int)TileType.Snow);
            return map;
        }

        private static List<TileType> TreeTiles(Map.Map map) => map.Chunks.SelectMany(c => c.Tiles)
            .Where(t => TreeSpecies.IsTrunk(t.TileId) || TreeSpecies.IsLeaf(t.TileId)).Select(t => (TileType)t.TileId).ToList();

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Tundra_IsAConeOfSnowOverIce_AcrossTheSpawnFromTheDesert(int seed)
        {
            var world = Generate(seed);
            var tundra = world.Tundra;
            Assert.True(tundra.Left > world.SpawnX + 100 || tundra.Right < world.SpawnX - 100);
            Assert.NotEqual(Math.Sign(world.Desert.Center - world.SpawnX), Math.Sign(tundra.Center - world.SpawnX));

            int snow = 0, ice = 0;
            var width = new int[world.Height];
            for (int y = 0; y < world.Height; y++)
                for (int x = 0; x < world.Width; x++)
                {
                    var tile = (TileType)world.Tiles[x, y];
                    if (tile == TileType.Snow) snow++;
                    else if (tile == TileType.Ice) ice++;
                    else
                    {
                        // Neither is left well inside of the cone
                        bool isInside = Math.Abs(x - tundra.Center) < tundra.GetHalfWidth(y) - 10;
                        if (isInside) Assert.False(tile is TileType.Dirt or TileType.Stone or TileType.DirtWithGrass, $"{tile} at ({x}, {y})");
                        continue;
                    }
                    width[y]++;
                    Assert.InRange(Math.Abs(x - tundra.Center), 0, tundra.GetHalfWidth(y) + 1);
                }
            Assert.True(snow > 5000, $"{snow} snow");
            Assert.True(ice > 5000, $"{ice} ice");

            int Average(float from, float to) => (int)width[(tundra.Level + (int)(tundra.Depth * from))..(tundra.Level + (int)(tundra.Depth * to))].Average();
            Assert.True(Average(0, 0.2f) > Average(0.4f, 0.6f));
            Assert.True(Average(0.4f, 0.6f) > Average(0.8f, 1));
        }

        [Theory]
        [InlineData(GroundY)]
        [InlineData(GroundY - 1)]
        public void TreeSeed_OnSnow_GrowsIntoASnowyPine(int y)
        {
            var map = CreateMap(3);
            var tile = map.GetTileAt(X, y);
            Assert.True(map.PlaceTile(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)Items.TreeSeed].TileId));
            Assert.Equal((int)TileType.Sapling, map.GetTileAt(X, GroundY - 1).TileId);

            map.saplings.Update(SaplingManager.MaxGrowTime);

            Assert.Equal((int)TileType.BorealTrunk, map.GetTileAt(X, GroundY - 1).TileId);
            Assert.Equal(new[] { TileType.BorealTrunk, TileType.SnowyPineLeaf }.ToHashSet(), TreeTiles(map).ToHashSet());
        }

        [Fact]
        public void IpeSeed_DoesNotGrowOnSnow()
        {
            var map = CreateMap(3);
            var tile = map.GetTileAt(X, GroundY);
            Assert.False(map.PlaceTile(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)Items.PinkIpeSeed].TileId));
        }

        [Fact]
        public void FelledPine_LeavesNothingInTheAir()
        {
            var map = CreateMap(3);
            Assert.True(FeatureGenerator.PlantTree(map, X, GroundY - 1, new Random(1)));
            var foot = map.GetTileAt(X, GroundY - 1);
            map.PerformActionOnTile(foot.ChunkId, foot.GlobalId, ToolAction.MineBlock);
            map.UpdateModifiedTiles();
            Assert.Empty(TreeTiles(map));
        }

        [Fact]
        public void PlantTundra_OnlyPlantsSnowyPines_AndOnlyOnSnow()
        {
            var map = CreateMap(12);
            int edge = map.TilesWide / 2;
            for (int x = 0; x < edge; x++) map.SetTile(map.GetTileAt(x, GroundY), (int)TileType.Dirt);

            WorldDecorator.PlantTundra(map, new Random(2));

            var feet = Enumerable.Range(0, map.TilesWide).Where(x => TreeSpecies.IsTrunk(map.GetTileAt(x, GroundY - 1).TileId)).ToList();
            Assert.True(feet.Count > 8, $"{feet.Count} pines");
            Assert.All(feet, x => Assert.True(x >= edge));
            Assert.DoesNotContain(TileType.TreeLeaf, TreeTiles(map));
        }

        [Fact]
        public void SnowCanBeASlope()
        {
            var map = CreateMap(3);
            Assert.True(Map.Map.SetSlope(map.GetTileAt(X, GroundY), 0));
        }

        [Theory]
        [InlineData(Mobs.FrozenZombie, TileType.Snow, 40, true)]
        [InlineData(Mobs.FrozenZombie, TileType.Ice, 40, true)]
        [InlineData(Mobs.FrozenZombie, TileType.Snow, 255, false)]
        [InlineData(Mobs.FrozenZombie, TileType.Dirt, 40, false)]
        [InlineData(Mobs.FrozenZombie, TileType.Sand, 40, false)]
        [InlineData(Mobs.EvilSnowman, TileType.Snow, 40, true)]
        [InlineData(Mobs.EvilSnowman, TileType.Ice, 40, true)]
        [InlineData(Mobs.EvilSnowman, TileType.Snow, 255, false)]
        [InlineData(Mobs.EvilSnowman, TileType.Dirt, 40, false)]
        [InlineData(Mobs.EvilSnowman, TileType.Sand, 40, false)]
        public void FrozenEnemies_OnlyAppearInTheDarkOfTheTundra(Mobs type, TileType ground, byte light, bool appears)
        {
            const int GroundRow = 60;
            TestHelper.Initialize();
            var reference = DataLoader.LoadMobs(Global.ReferenceItems)[(int)type];
            Assert.Equal((int)type, reference.Id);
            var screen = new Rectangle(80 * 16, 45 * 16, 32 * 16, 20 * 16);
            var persistence = new Rectangle(50 * 16, 25 * 16, 92 * 16, 60 * 16);
            var map = TestHelper.CreateTestMap(6, 4, GroundRow);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = 0; y < map.TilesHigh; y++) map.SetTile(map.GetTileAt(x, y), (int)(y < GroundRow ? TileType.Air : ground));
            foreach (var chunk in map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(light, light, light);
            var mobs = new MobManager(map, null, null, new Random(1));

            Assert.Equal(appears, Enumerable.Range(0, 20).Any(_ => mobs.TryFindSpawnPosition(reference, screen, persistence, out Vector2 _)));
        }

        [Theory]
        [InlineData(Mobs.FrozenZombie, TileType.Snow, 20, true)]
        [InlineData(Mobs.IceSlime, TileType.Ice, 20, true)]
        [InlineData(Mobs.Zombie, TileType.Snow, 20, true)]  // also those that appear elsewhere too
        [InlineData(Mobs.CaveBat, TileType.Snow, 5, true)]  // high in the air
        [InlineData(Mobs.Zombie, TileType.Dirt, 20, false)]
        [InlineData(Mobs.FrozenZombie, TileType.Sand, 20, false)]
        [InlineData(Mobs.FrostMoth, TileType.Snow, 20, false)] // a critter
        public void EnemiesDefeatedInTheTundra_RarelyLeaveTheIceBow(Mobs type, TileType ground, int row, bool leaves)
        {
            const int GroundRow = 30;
            const int Defeats = 6000;
            TestHelper.Initialize();
            var reference = DataLoader.LoadMobs(Global.ReferenceItems)[(int)type];
            var map = TestHelper.CreateTestMap(3, 2, GroundRow);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = 0; y < map.TilesHigh; y++) map.SetTile(map.GetTileAt(x, y), (int)(y < GroundRow ? TileType.Air : ground));
            var mobs = new MobManager(map, null, null, new Random(1));
            var everywhere = new Rectangle(-10000, -10000, 30000, 30000);
            var step = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));

            Assert.Equal(Layer.Surface, map.GetLayer(row));
            int bows = 0;
            for (int i = 0; i < Defeats; i++)
            {
                mobs.Spawn(reference, new Vector2(map.TilesWide / 2, row) * Global.TileSize).TakeDamage(10000, Vector2.Zero);
                bows += mobs.Update(step, everywhere, everywhere).Count(drop => drop.Item.Id == (int)Items.IceBow);
            }
            if (leaves) Assert.InRange(bows / (double)Defeats, 0.002, 0.008);
            else Assert.Equal(0, bows);
        }
    }
}
