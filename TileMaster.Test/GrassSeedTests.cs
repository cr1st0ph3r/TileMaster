using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The seeds that turn bare soil into grass, and the mobs that leave them. The floor is at row 20, two blocks thick.</summary>
    public class GrassSeedTests
    {
        private const int Floor = 20;
        private const int X = 23;

        private readonly Map.Map _map = TestHelper.CreateTestMap();

        private void Set(int x, int y, TileType type) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private TileType Get(int x, int y) => (TileType)_map.GetTileAt(x, y).TileId;

        private void SetFloor(TileType type)
        {
            for (int x = 0; x < _map.TilesWide; x++)
            {
                Set(x, Floor, type);
                Set(x, Floor + 1, type);
            }
        }

        private bool Sow(Items seed, int x, int y) => _map.SowGrass(_map.GetTileAt(x, y), Global.ReferenceItems[(int)seed].Sows!.Value);

        [Theory]
        [InlineData(Items.GrassSeed, TileType.Dirt, TileType.DirtWithGrass)]
        [InlineData(Items.FungalGrassSeed, TileType.Mud, TileType.FungalGrass)]
        [InlineData(Items.VoidGrassSeed, TileType.VoidDirt, TileType.VoidGrass)]
        [InlineData(Items.AshGrassSeed, TileType.Ash, TileType.AshGrass)]
        [InlineData(Items.DarkForestGrassSeed, TileType.Mud, TileType.DarkForestGrass)]
        public void Seed_TurnsItsSoilIntoGrass_WhichSpreads(Items seed, TileType soil, TileType grass)
        {
            foreach (int y in new[] { Floor, Floor - 1 })
            {
                SetFloor(soil);
                Assert.True(Sow(seed, X, y));
                Assert.Equal(grass, Get(X, Floor));
                Assert.Equal(soil, Get(X + 1, Floor));
                Assert.False(Sow(seed, X, y));
            }

            _map.grass.SpreadChance = 1;
            _map.grass.TallGrassChance = 0;
            _map.grass.GrowGrass(_map.GetTileAt(X, Floor).ChunkId);
            Assert.Equal(new[] { grass, grass, grass }, new[] { Get(X - 1, Floor), Get(X, Floor), Get(X + 1, Floor) });
        }

        [Fact]
        public void Seed_OnlyGrowsOnItsOwnSoil()
        {
            var seeds = new[] { Items.GrassSeed, Items.FungalGrassSeed, Items.VoidGrassSeed, Items.AshGrassSeed, Items.DarkForestGrassSeed };
            var homes = new[] { TileType.Dirt, TileType.Mud, TileType.VoidDirt, TileType.Ash, TileType.Mud };
            var soils = new[] { TileType.Dirt, TileType.Mud, TileType.VoidDirt, TileType.Ash, TileType.Stone };
            for (int s = 0; s < soils.Length; s++)
            {
                SetFloor(soils[s]);
                for (int i = 0; i < seeds.Length; i++)
                {
                    if (homes[i] != soils[s]) Assert.False(Sow(seeds[i], X, Floor));
                }
                Assert.Equal(soils[s], Get(X, Floor));
            }
        }

        [Fact]
        public void Seed_NeedsAir()
        {
            SetFloor(TileType.Dirt);
            Assert.False(Sow(Items.GrassSeed, X, Floor + 1)); // buried
            Assert.False(Sow(Items.GrassSeed, X, Floor - 5)); // nothing below

            _map.water.SetWater(_map.GetTileAt(X, Floor - 1), WaterManager.Full);
            Assert.False(Sow(Items.GrassSeed, X, Floor));
        }

        [Fact]
        public void OnlyTheGrassOfMud_IsSownOnCeilings()
        {
            SetFloor(TileType.Mud);
            Assert.True(Sow(Items.FungalGrassSeed, X, Floor + 1));
            SetFloor(TileType.Mud);
            Assert.True(Sow(Items.DarkForestGrassSeed, X, Floor + 1));
            SetFloor(TileType.Dirt);
            Assert.False(Sow(Items.GrassSeed, X, Floor + 1));
        }

        [Theory]
        [InlineData(Items.GrassSeed, TileType.Dirt, false)]
        [InlineData(Items.FungalGrassSeed, TileType.Mud, false)]
        [InlineData(Items.VoidGrassSeed, TileType.VoidDirt, true)]
        [InlineData(Items.AshGrassSeed, TileType.Ash, true)]
        [InlineData(Items.DarkForestGrassSeed, TileType.Mud, false)]
        public void Lava_OnlyStopsTheGrassItKills(Items seed, TileType soil, bool grows)
        {
            SetFloor(soil);
            _map.water.SetWater(_map.GetTileAt(X + GrassManager.LavaRange, Floor - 1), WaterManager.Full, true);
            Assert.Equal(grows, Sow(seed, X, Floor));
        }

        [Fact]
        public void Seed_KeepsTheSlope()
        {
            SetFloor(TileType.Dirt);
            Assert.True(Map.Map.SetSlope(_map.GetTileAt(X, Floor), 0));
            Assert.True(Sow(Items.GrassSeed, X, Floor));
            Assert.Equal(TileType.DirtWithGrass, Get(X, Floor));
            Assert.True(_map.GetTileAt(X, Floor).IsSlope);
        }

        [Fact]
        public void MinedGrass_GivesNoSeed()
        {
            SetFloor(TileType.Dirt);
            Assert.True(Sow(Items.GrassSeed, X, Floor));
            var tile = _map.GetTileAt(X, Floor);
            var drops = Enumerable.Range(0, 2).SelectMany(_ => _map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock));
            Assert.Equal("Dirt", Assert.Single(drops).Name);
        }

        [Fact]
        public void Player_UsesUpTheSeed_OnlyWhereItGrows()
        {
            SetFloor(TileType.Dirt);
            Set(X + 1, Floor, TileType.Stone);
            var player = new Player();
            var mobs = new MobManager(_map, player, null, new Random(1));
            var actions = new PlayerActions(_map, player, new ProjectileManager(_map, player, mobs.Mobs), new BombManager(_map, player, mobs.Mobs));
            var messages = new List<string>();
            _map.Notified += (message, _, _) => messages.Add(message);
            player.Teleport(new Vector2(20, Floor - 3) * Global.TileSize);
            player.UpdateGridPosition(_map);
            player.ActionBar[0] = new InventoryItem(Global.ReferenceItems[(int)Items.GrassSeed], 3);

            void Use(int x, bool onBackground = false)
            {
                player.UseCooldown = 0;
                actions.UseItem(new MapCursor(_map, new Vector2(x + 0.5f, Floor + 0.5f) * Global.TileSize), 0, onBackground, true);
            }

            Use(X + 1);
            Assert.Equal(3, player.ActionBar[0].Quantity);
            Assert.Equal("Grass Seeds only grow on dirt that touches air, away from lava.", Assert.Single(messages));

            Use(X);
            Assert.Equal(TileType.DirtWithGrass, Get(X, Floor));
            Assert.Equal(2, player.ActionBar[0].Quantity);
            Assert.True(player.UseCooldown > 0);

            Use(X); // still held there: nothing is used up, and nothing is said
            Assert.Equal(2, player.ActionBar[0].Quantity);
            Assert.Single(messages);

            Use(X - 1, onBackground: true); // not a block, so it is used as always
            Assert.Equal(TileType.DirtWithGrass, Get(X - 1, Floor));
        }

        [Fact]
        public void EnemiesOfEachBiome_RarelyLeaveItsSeed()
        {
            var mobs = DataLoader.LoadMobs(Global.ReferenceItems);
            var seeds = Global.ReferenceItems.Where(item => item.Sows != null).ToDictionary(item => item.Id);
            Assert.Equal(5, seeds.Count);

            string[] Droppers(Items seed) => mobs.Where(mob => mob.Drops.Any(drop => drop.ItemId == (int)seed)).Select(mob => mob.Name).Order().ToArray();
            string[] Enemies(Biome biome) => mobs.Where(mob => mob.MobType == MobType.Enemy && mob.Spawn?.Biome == biome).Select(mob => mob.Name).Order().ToArray();

            Assert.Equal(new[] { "Giant Slime", "Green Slime", "Raincoat Zombie" }, Droppers(Items.GrassSeed));
            Assert.Equal(Enemies(Biome.Fungal), Droppers(Items.FungalGrassSeed));
            Assert.Equal(5, Enemies(Biome.DarkForest).Length);
            Assert.Equal(Enemies(Biome.DarkForest), Droppers(Items.DarkForestGrassSeed));
            Assert.Equal(Enemies(Biome.Void), Droppers(Items.VoidGrassSeed));
            Assert.Equal(Enemies(Biome.Underworld), Droppers(Items.AshGrassSeed));
            Assert.All(mobs.SelectMany(mob => mob.Drops).Where(drop => seeds.ContainsKey(drop.ItemId)), drop => Assert.Equal((0.005, 1, 1), (drop.Chance, drop.Min, drop.Max)));
        }

        [Fact]
        public void Sows_MustBeAGrass()
        {
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseItems("""[{ "Id": 0, "Name": "Test", "Sows": "Stone" }]"""));
        }
    }
}
