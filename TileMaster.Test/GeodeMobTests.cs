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
    /// <summary>The mobs that only live in geodes: how they appear, and the drops of the slime.</summary>
    public class GeodeMobTests
    {
        private const int GroundRow = 60;

        private static ReferenceMob QuartzSlime => Get(Mobs.QuartzSlime);

        private static ReferenceMob Get(Mobs type)
        {
            TestHelper.Initialize();
            return DataLoader.LoadMobs(Global.ReferenceItems)[(int)type];
        }

        [Theory]
        [InlineData(TileType.Quartz, true, 200, true)]
        [InlineData(TileType.Amethyst, true, 200, true)]
        [InlineData(TileType.Citrine, true, 200, true)]
        [InlineData(TileType.Quartz, true, 255, false)]
        [InlineData(TileType.Quartz, false, 200, false)]
        [InlineData(TileType.Stone, true, 200, false)]
        [InlineData(TileType.FungalGrass, true, 200, false)]
        [InlineData(TileType.VoidStone, true, 200, false)]
        public void OnlyAppearsOnQuartzUnderground_AlsoInTheLightOfTheCrystals(TileType ground, bool isUnderground, byte light, bool appears)
        {
            foreach (var mob in new[] { QuartzSlime, Get(Mobs.QuartzGuardian) })
                Assert.Equal(appears, CanAppear(mob, ground, isUnderground, light));
        }

        private static bool CanAppear(ReferenceMob mob, TileType ground, bool isUnderground, byte light)
        {
            var screen = new Rectangle(80 * 16, 45 * 16, 32 * 16, 20 * 16);
            var persistence = new Rectangle(50 * 16, 25 * 16, 92 * 16, 60 * 16);
            var map = TestHelper.CreateTestMap(6, 4, isUnderground ? GroundRow - 60 : GroundRow);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = GroundRow; y < map.TilesHigh; y++) map.SetTile(map.GetTileAt(x, y), (int)ground);
            foreach (var chunk in map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(light, light, light);
            var mobs = new MobManager(map, null, null, new Random(1));

            return Enumerable.Range(0, 40).Any(_ => mobs.TryFindSpawnPosition(mob, screen, persistence, out Vector2 _));
        }

        /// <summary>What counts is where the player is: they appear off the screen, in the geode or in the caves around it.</summary>
        [Theory]
        [InlineData(Mobs.QuartzSlime)]
        [InlineData(Mobs.QuartzGuardian)]
        public void Appear_OffTheScreen_WhileThePlayerIsInAGeode(Mobs type)
        {
            const int Seed = 200;
            var reference = Get(type);
            var world = WorldGenerator.Generate(
                new WorldGenContext(Seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
                WorldGenerator.CreateDefaultPasses());
            var map = WaterTests.CreateMap(world);
            WorldDecorator.PlantCrystalTrees(map, new Random(Seed));

            Assert.All(world.Geodes, geode =>
            {
                int Find(int x, int y, Action<Point> check)
                {
                    var player = new Entity.Player();
                    while (player.Level < reference.Spawn.MinPlayerLevel) player.AddExperience(LevelRules.GetExperienceToNext(player.Level));
                    player.SetPosition(new Vector2(x, y) * Global.TileSize);
                    var mobs = new MobManager(map, player, null, new Random(1));
                    var screen = new Rectangle(geode.X * Global.TileSize - 960, geode.Y * Global.TileSize - 540, 1920, 1080);
                    var persistence = screen;
                    persistence.Inflate(960, 540);
                    int found = 0;
                    for (int i = 0; i < 100; i++)
                    {
                        if (!mobs.TryFindSpawnPosition(reference, screen, persistence, out Vector2 position)) continue;
                        found++;
                        Assert.False(screen.Intersects(new Rectangle((int)position.X, (int)position.Y, reference.HitboxWidth, reference.HitboxHeight)));
                        check((position / Global.TileSize).ToPoint());
                    }
                    return found;
                }

                map.tileShadeMgr.ComputeLighting(
                    new Rectangle(geode.X - geode.RadiusX, geode.Y - geode.RadiusY, geode.RadiusX * 2, geode.RadiusY * 2), Layer.Caverns, 0, Color.Black);
                int inside = 0;
                Find(geode.X, geode.Y + geode.RadiusY / 4, tile => inside += geode.Contains(tile.X, tile.Y) ? 1 : 0);
                Assert.True(inside >= 25, $"{geode}: {inside}");
                Assert.Equal(0, Find(geode.X, map.GetLayer(5) == Layer.Sky ? 5 : 0, _ => { }));
            });
        }

        [Fact]
        public void Slime_LeavesGelQuartzAndSometimesACrystalSeed()
        {
            var drops = QuartzSlime.Drops;
            Assert.Equal(1f, Assert.Single(drops, d => d.ItemId == (int)Items.Gel).Chance);
            Assert.Contains(drops, d => d.ItemId == (int)Items.Quartz);
            Assert.InRange(Assert.Single(drops, d => d.ItemId == (int)Items.CrystalSeed).Chance, 0.01f, 0.5f);
        }
    }
}
