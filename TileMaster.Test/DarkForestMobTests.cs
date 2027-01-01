using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.MobMovement;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The enemies of the dark forest and the poison of two of them. Their seed is tested with those of the other kinds of grass.</summary>
    public class DarkForestMobTests
    {
        private const int Tile = 16;
        private const int GroundRow = 60;
        private const int CeilingRow = 38;
        private const int MobX = 60;

        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));
        private static readonly Rectangle Everywhere = new Rectangle(0, 0, 10000, 10000);
        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
        private static readonly Rectangle Persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);

        private readonly Map.Map _map = CreateForest();
        private readonly TestPlayer _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly ProjectileManager _projectiles;
        private readonly List<Projectile> _thrown = new List<Projectile>();
        private readonly List<ReferenceMob> _all = DataLoader.LoadMobs(Global.ReferenceItems);

        public DarkForestMobTests()
        {
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _projectiles = new ProjectileManager(_map, _player, _mobs.Mobs);
            _mobs.Thrown += _projectiles.Add;
            _mobs.Thrown += _thrown.Add;
            _player.SetPosition(Vector2.Zero); // it has no size before
            PlacePlayer(5);
        }

        // Without graphics there is no texture to tell that it has one
        private class TestPlayer : LavaTests.TestPlayer
        {
            public void SetHealth(int health) => Health = health;
        }

        /// <summary>Mud from <see cref="GroundRow"/> down, with a row of something on top, by day under trees.</summary>
        private static Map.Map CreateForest(TileType floor = TileType.DarkForestGrass, TileType soil = TileType.Mud, int groundLevel = 80, byte light = 204)
        {
            var map = TestHelper.CreateTestMap(6, 4, groundLevel);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = GroundRow; y < map.TilesHigh; y++) Set(map, x, y, y == GroundRow ? floor : soil);
            foreach (var chunk in map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(light, light, light);
            map.dayNight.TimeOfDay = 0.5f;
            return map;
        }

        private static void Set(Map.Map map, int x, int y, TileType type) => map.SetTile(map.GetTileAt(x, y), (int)type);

        private ReferenceMob Get(Mobs id) => _all[(int)id];

        private void PlacePlayer(int x) => _player.SetPosition(new Vector2(x * Tile, GroundRow * Tile - _player.GetRectangle().Height));

        private Mob PlaceOnGround(Mobs id, int x = MobX) => _mobs.Spawn(Get(id), new Vector2(x * Tile, GroundRow * Tile - Get(id).HitboxHeight));

        private Mob PlaceSpider(TileType ceiling = TileType.Mud)
        {
            for (int x = MobX - 1; x <= MobX + 2; x++) Set(_map, x, CeilingRow, ceiling);
            return _mobs.Spawn(Get(Mobs.VineSpider), new Vector2(MobX, CeilingRow + 1) * Tile, roosts: true);
        }

        private void Run(float seconds)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                _mobs.Update(Frame, Everywhere, Everywhere);
                _projectiles.Update(Frame);
            }
        }

        private bool CanAppear(Mobs id, Map.Map map, bool roosts = false)
        {
            var mobs = new MobManager(map, null, null, new Random(1));
            return Enumerable.Range(0, 30).Any(_ => mobs.TryFindSpawnPosition(Get(id), Screen, Persistence, out Vector2 _, roosts));
        }

        #region Where and when
        [Theory]
        [InlineData(Mobs.MossSlime, "Moss Slime", 50, 13, 3, 130)]
        [InlineData(Mobs.OvergrownZombie, "Overgrown Zombie", 60, 17, 4, 80)]
        [InlineData(Mobs.Hornet, "Hornet", 25, 9, 1, 190)]
        [InlineData(Mobs.VineSpider, "Vine Spider", 40, 15, 2, 140)]
        [InlineData(Mobs.Treant, "Treant", 180, 28, 8, 50)]
        public void Enemies_AreAsStrongAsTheyShould(Mobs id, string name, int health, int attack, int defense, int speed)
        {
            var mob = Get(id);
            Assert.Equal((int)id, mob.Id);
            Assert.Equal((name, health, attack, defense, speed), (mob.Name, mob.Health, mob.AttackPower, mob.Defense, mob.MoveSpeed));
            Assert.Equal((MobType.Enemy, Biome.DarkForest), (mob.MobType, mob.Spawn.Biome));
        }

        // Light of the surface by day under the trees, and of the night
        [Theory]
        [InlineData(Mobs.MossSlime, true, true, true)]
        [InlineData(Mobs.OvergrownZombie, false, true, true)]
        [InlineData(Mobs.Hornet, true, false, false)]
        [InlineData(Mobs.Treant, true, true, false)]
        public void Enemies_OnlyAppearInTheirForest(Mobs id, bool day, bool night, bool caves)
        {
            bool CanBe(TileType floor, int groundLevel, bool isDay)
            {
                var map = CreateForest(floor, groundLevel: groundLevel, light: isDay ? (byte)204 : (byte)98);
                map.dayNight.TimeOfDay = isDay ? 0.5f : 0f;
                return CanAppear(id, map);
            }

            Assert.Equal(day, CanBe(TileType.DarkForestGrass, 80, true));
            Assert.Equal(night, CanBe(TileType.DarkForestGrass, 80, false));
            Assert.Equal(caves, CanBe(TileType.DarkForestGrass, 0, false));
            Assert.False(CanBe(TileType.FungalGrass, 0, false));
            Assert.False(CanBe(TileType.DirtWithGrass, 80, true));
            Assert.False(CanBe(TileType.DirtWithGrass, 80, false));
        }

        [Fact]
        public void OfTheForest_OnlyTheCrittersAreThere_AndNotTheRaincoatZombie()
        {
            var forest = CreateForest(TileType.DirtWithGrass, TileType.Dirt, light: 90);
            var dark = CreateForest(light: 90);
            foreach (var map in new[] { forest, dark })
            {
                map.weather.Restore(Weather.Rainy, 100f);
                map.dayNight.TimeOfDay = 0.5f;
            }
            Assert.True(CanAppear(Mobs.RaincoatZombie, forest));
            Assert.False(CanAppear(Mobs.RaincoatZombie, dark));
            Assert.True(CanAppear(Mobs.Zombie, dark));

            var critters = _all.Where(mob => mob.MobType == MobType.Critter && mob.Spawn?.Biome == Biome.Forest).ToList();
            Assert.NotEmpty(critters);
            foreach (var critter in critters)
            {
                var map = CreateForest();
                map.dayNight.TimeOfDay = critter.Spawn.Time == SpawnTime.Night ? 0f : 0.5f;
                if (critter.Spawn.NeedsRain) map.weather.Restore(Weather.Rainy, 100f);
                Assert.True(CanAppear((Mobs)critter.Id, map), critter.Name);
            }
        }

        [Fact]
        public void TheRareOnes_AreFewAtOnce()
        {
            Assert.Equal(2, Get(Mobs.Hornet).Spawn.MaxOfKind);
            Assert.Equal(1, Get(Mobs.Treant).Spawn.MaxOfKind);
            Assert.All(_all.Where(mob => mob.MobType == MobType.Enemy && mob.Spawn?.Biome == Biome.DarkForest && mob.Id != (int)Mobs.Treant),
                mob => Assert.True(mob.Spawn.Chance > Get(Mobs.Treant).Spawn.Chance, mob.Name));
        }

        [Fact]
        public void Hornets_LeaveAtDusk_AndTheZombieAtDawn()
        {
            var hornet = _mobs.Spawn(Get(Mobs.Hornet), new Vector2(MobX, 50) * Tile);
            var zombie = PlaceOnGround(Mobs.OvergrownZombie);
            Run(0.1f);
            Assert.False(hornet.IsRetreating);

            _map.dayNight.TimeOfDay = 0f;
            Run(0.1f);
            Assert.True(hornet.IsRetreating);
            Assert.False(zombie.IsRetreating);

            _map.dayNight.TimeOfDay = 0.5f;
            Run(0.1f);
            Assert.False(hornet.IsRetreating);
            Assert.True(zombie.IsRetreating);
        }
        #endregion

        #region Vine spider
        [Theory]
        [InlineData(TileType.Mud, 0)]
        [InlineData(TileType.TreeLeaf, 80)]
        public void Spiders_AppearHangingFromCeilings_AndUnderLeaves(TileType ceiling, int groundLevel)
        {
            var map = CreateForest(groundLevel: groundLevel, light: 90);
            Assert.False(CanAppear(Mobs.VineSpider, map, roosts: true)); // nothing to hang from

            for (int x = 0; x < map.TilesWide; x++)
                for (int y = CeilingRow - 2; y <= CeilingRow; y++) Set(map, x, y, ceiling);
            // Among the vines
            for (int x = 0; x < map.TilesWide && ceiling == TileType.TreeLeaf; x++)
                for (int y = CeilingRow + 1; y <= CeilingRow + 10; y++) Set(map, x, y, TileType.Vine);
            var mobs = new MobManager(map, null, null, new Random(1));
            Vector2 position = Vector2.Zero;
            Assert.Contains(Enumerable.Range(0, 30), _ => mobs.TryFindSpawnPosition(Get(Mobs.VineSpider), Screen, Persistence, out position, roosts: true));
            Assert.Equal((CeilingRow + 1) * Tile, position.Y);

            // By day it is too bright
            foreach (var chunk in map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(204, 204, 204);
            Assert.False(CanAppear(Mobs.VineSpider, map, roosts: true));
        }

        [Theory]
        [InlineData(TileType.Mud)]
        [InlineData(TileType.TreeLeaf)]
        public void Spider_HangsStillOnItsThread_UntilThePlayerIsUnderneath(TileType ceiling)
        {
            var spider = PlaceSpider(ceiling);
            Run(8f);
            Assert.True(spider.IsRoosting);
            Vector2 hanging = spider.GetPosition();
            Assert.InRange(hanging.Y, (CeilingRow + 2) * Tile, (CeilingRow + 2 + Ambush.MaxThreadTiles) * Tile);

            PlacePlayer(MobX + 5); // beside it
            Run(1f);
            Assert.Equal(hanging, spider.GetPosition());

            PlacePlayer(MobX);
            Run(2.5f);
            Assert.False(spider.IsRoosting);
            Assert.True(_player.Health < _player.MaxHealth);
            Assert.Contains(StatusEffect.Poisoned, _player.Effects.Keys);

            // It stays on the ground and goes after the player
            PlacePlayer(MobX + 20);
            Run(4f);
            Assert.True(spider.GetPosition().X > (MobX + 15) * Tile, $"only got to {spider.GetPosition()}");
            Assert.Equal(GroundRow * Tile, spider.GetRectangle().Bottom, 2f);
        }

        [Fact]
        public void Spider_DoesNotNoticeThePlayerBelowABlock()
        {
            var spider = PlaceSpider();
            for (int x = MobX - 4; x <= MobX + 4; x++) Set(_map, x, GroundRow - 5, TileType.Mud);
            PlacePlayer(MobX);
            Run(3f);
            Assert.True(spider.IsRoosting);
        }

        [Fact]
        public void Spider_LetsGo_WhenHurtOrWithoutItsCeiling()
        {
            var hurt = PlaceSpider();
            hurt.TakeDamage(5, Vector2.Zero);
            Run(0.1f);
            Assert.False(hurt.IsRoosting);

            var other = PlaceSpider();
            Run(1f);
            Assert.True(other.IsRoosting);
            for (int x = MobX - 1; x <= MobX + 2; x++) Set(_map, x, CeilingRow, TileType.Air);
            Run(0.1f);
            Assert.False(other.IsRoosting);
        }

        [Fact]
        public void Thread_LeavesRoomAboveTheGround()
        {
            for (int x = MobX - 1; x <= MobX + 2; x++) Set(_map, x, GroundRow - 8, TileType.Mud);
            for (int i = 0; i < 20; i++) _mobs.Spawn(Get(Mobs.VineSpider), new Vector2(MobX, GroundRow - 7) * Tile, roosts: true);
            Run(8f);
            Assert.All(_mobs.Mobs, spider => Assert.True(GroundRow * Tile - spider.GetRectangle().Bottom >= 4 * Tile, $"{spider.GetRectangle()}"));
        }
        #endregion

        #region Zombie and treant
        [Fact]
        public void OvergrownZombie_Heals_OnceLeftAlone()
        {
            var zombie = PlaceOnGround(Mobs.OvergrownZombie);
            zombie.TakeDamage(44, Vector2.Zero);
            Assert.Equal(20, zombie.Health);
            Run(Mob.RegenerationDelay - 0.2f);
            Assert.Equal(20, zombie.Health);
            Run(2.2f);
            Assert.InRange(zombie.Health, 25, 26);

            zombie.TakeDamage(9, Vector2.Zero);
            int health = zombie.Health;
            Run(Mob.RegenerationDelay - 0.2f);
            Assert.Equal(health, zombie.Health);
            Run(20f);
            Assert.Equal(zombie.MaxHealth, zombie.Health);
        }

        [Fact]
        public void OtherMobs_DoNotHeal()
        {
            var slime = PlaceOnGround(Mobs.MossSlime);
            slime.TakeDamage(10, Vector2.Zero);
            int health = slime.Health;
            Run(10f);
            Assert.Equal(health, slime.Health);
        }

        [Theory]
        [InlineData(14)]
        [InlineData(-14)]
        public void Treant_ThrowsLogsFromADistance(int distance)
        {
            PlacePlayer(MobX + distance);
            PlaceOnGround(Mobs.Treant);
            Run(2f);
            Assert.Equal("Log", Assert.Single(_thrown).AmmunitionItem.Name);
            Assert.Equal(_player.MaxHealth - Get(Mobs.Treant).Throw.Damage, _player.Health);
        }

        [Fact]
        public void Treant_HitsHardUpClose_AndIsHardlyPushed()
        {
            PlacePlayer(MobX + 1);
            var treant = PlaceOnGround(Mobs.Treant);
            Run(0.1f);
            Assert.Empty(_thrown);
            Assert.Equal(_player.MaxHealth - 28, _player.Health);

            treant.velocity = Vector2.Zero;
            treant.ApplyKnockback(new Vector2(200, 0));
            Assert.Equal(50, treant.velocity.X);
        }

        [Fact]
        public void Treant_AlwaysLeavesWood_AndTheSlimeGel()
        {
            for (int i = 0; i < 100; i++)
            {
                int Count(Mobs id, Items item)
                {
                    PlaceOnGround(id).TakeDamage(1000, Vector2.Zero);
                    return Assert.Single(_mobs.Update(Frame, Everywhere, Everywhere), drop => drop.Item.Id == (int)item).Quantity;
                }
                Assert.InRange(Count(Mobs.Treant, Items.Wood), 5, 10);
                Assert.InRange(Count(Mobs.MossSlime, Items.Gel), 1, 3);
            }
        }
        #endregion

        #region Poison
        private void RunPlayer(float seconds)
        {
            for (int i = 0; i < seconds * 60; i++) _player.Update(Frame, _map);
        }

        [Fact]
        public void Poison_TakesTwoHealthEachSecond_WhateverTheArmor()
        {
            _player.Equipment[1] = new InventoryItem(Global.ReferenceItems[(int)Items.IronChestplate], 1);
            _player.AddEffect(StatusEffect.Poisoned, 5f);
            RunPlayer(5.1f);
            Assert.Equal(_player.MaxHealth - 10, _player.Health);
            Assert.Empty(_player.Effects);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(4)]
        public void Poison_NeverTakesTheLastPointOfHealth(int health)
        {
            _player.SetHealth(health);
            _player.AddEffect(StatusEffect.Poisoned, 5f);
            RunPlayer(4.9f);
            Assert.Equal(1, _player.Health);
        }

        [Fact]
        public void Poison_DoesNotSaveFromOtherHarm()
        {
            _player.SetHealth(3); // one more comes back before it burns
            _player.AddEffect(StatusEffect.Poisoned, 5f);
            _player.AddEffect(StatusEffect.Burning, 5f);
            RunPlayer(0.6f);
            Assert.Equal(0, _player.Health);
        }

        [Fact]
        public void Water_DoesNotWashOffThePoison()
        {
            for (int y = GroundRow - 6; y < GroundRow; y++)
                for (int x = 0; x < 12; x++) _map.water.SetWater(_map.GetTileAt(x, y), WaterManager.Full);
            _player.AddEffect(StatusEffect.Poisoned, 5f);
            RunPlayer(0.6f);
            Assert.Contains(StatusEffect.Poisoned, _player.Effects.Keys);
            Assert.Equal(_player.MaxHealth - 2, _player.Health);
        }

        [Fact]
        public void OnlyHornetsAndSpiders_Poison()
        {
            var poisonous = _all.Where(mob => mob.HitDebuff?.Type == StatusEffect.Poisoned).ToList();
            Assert.Equal(new[] { "Hornet", "Vine Spider" }, poisonous.Select(mob => mob.Name));
            Assert.All(poisonous, mob => Assert.Equal((5f, 1.0), (mob.HitDebuff.Seconds, (double)mob.HitDebuff.Chance)));

            PlacePlayer(MobX);
            _mobs.Spawn(Get(Mobs.Hornet), _player.GetPosition());
            Run(0.1f);
            Assert.Contains(StatusEffect.Poisoned, _player.Effects.Keys);
        }
        #endregion

        [Fact]
        public void TheAlmanac_TellsWhatSetsThemApart()
        {
            IReadOnlyList<string> Describe(Mobs id) => MobDetails.For(Get(id), Global.ReferenceItems, Difficulty.Normal, Age.Iron).Stats;

            Assert.Contains("Hits: poisoned for 5 s", Describe(Mobs.Hornet));
            Assert.Contains("Leaves the surface at dusk", Describe(Mobs.Hornet));
            Assert.Contains("Hangs on a thread, and drops on who walks underneath", Describe(Mobs.VineSpider));
            Assert.Contains("Heals 3 health per second when left alone", Describe(Mobs.OvergrownZombie));
            Assert.Contains("Throws: Log (16 damage)", Describe(Mobs.Treant));
        }

        [Theory]
        [InlineData("""{ "Name": "Test", "Movement": "Walk", "Spawn": { "Chance": 1, "RoostChance": 0.5 } }""")]
        [InlineData("""{ "Name": "Test", "Movement": "Walk", "Regeneration": -1 }""")]
        public void WrongData_IsReported(string json)
        {
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseMobs($"[{json}]", Global.ReferenceItems));
        }
    }
}
