using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class BurningTests
    {
        private const int Floor = 25;
        private const int Fps = 60;
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / Fps));

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly LavaTests.TestPlayer _player = new LavaTests.TestPlayer();

        private static Item Get(Items item) => Global.ReferenceItems.Single(i => i.Id == (int)item);

        public BurningTests()
        {
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, Floor), (int)TileType.Stone);
            _player.SetPosition(Vector2.Zero); // it has no size before
            Stand(_player);
        }

        private static void Stand(Entity.Entity entity) =>
            entity.SetPosition(new Vector2(15 * Global.TileSize, Floor * Global.TileSize - entity.GetRectangle().Height));

        private Mob CreateMob(Mobs kind, int level = 1)
        {
            var mob = new Mob();
            mob.Load(null, Vector2.Zero, DataLoader.LoadMobs(Global.ReferenceItems)[(int)kind], level);
            Stand(mob);
            return mob;
        }

        private void Fill(bool lava, int amount = WaterManager.Full)
        {
            for (int x = 0; x < _map.TilesWide; x++)
                for (int y = Floor - 4; y < Floor; y++) _map.water.SetWater(_map.GetTileAt(x, y), amount, lava);
        }

        private void Run(float seconds)
        {
            for (int i = 0; i < seconds * Fps; i++) _player.Update(Frame, _map, new KeyboardState());
        }

        private void Run(Mob mob, float seconds)
        {
            for (int i = 0; i < seconds * Fps; i++) mob.Update(Frame, _map);
        }

        [Fact]
        public void Lava_KeepsThePlayerBurning_AndFor3SecondsMore()
        {
            Fill(lava: true);
            Run(1f);
            Assert.Equal(3f, _player.Effects[StatusEffect.Burning], 0.05f);

            Fill(lava: false, amount: 0);
            Run(2.8f);
            Assert.True(_player.IsBurning);
            Run(0.3f);
            Assert.False(_player.IsBurning);
        }

        [Fact]
        public void Lava_SetsMobsOnFire_WhichDoesNotCountAsAnAttack()
        {
            var mob = CreateMob(Mobs.Zombie, 20);
            Fill(lava: true);
            Run(mob, 0.1f);
            Assert.True(mob.IsBurning);

            Fill(lava: false, amount: 0);
            int health = mob.Health;
            Run(mob, 3.1f);
            Assert.Equal(health - 12, mob.Health);
            Assert.False(mob.IsBurning);
            Assert.False(mob.WasAttacked);
        }

        [Fact]
        public void LavaWard_StopsLavaFromSettingThePlayerOnFire()
        {
            _player.AddEffect(StatusEffect.LavaWard, 10f);
            Fill(lava: true);
            Run(1f);
            Assert.False(_player.IsBurning);
            Assert.Equal(_player.MaxHealth, _player.Health);
        }

        [Theory]
        [InlineData(StatusEffect.Burning, 12)]
        [InlineData(StatusEffect.VoidFlames, 24)]
        public void Fire_TakesHealthEachSecond_WhateverTheArmor(StatusEffect fire, int lost)
        {
            _player.Equipment[1] = new InventoryItem(Get(Items.IronChestplate), 1);
            _player.AddEffect(fire, 3f);
            Run(3.1f);
            Assert.Equal(_player.MaxHealth - lost, _player.Health);
        }

        [Fact]
        public void Burning_DoesNotProtectFromHits_AndHurtsAfterThem()
        {
            _player.AddEffect(StatusEffect.Burning, 3f);
            Run(0.6f);
            Assert.Equal(_player.MaxHealth - 4, _player.Health);
            Assert.False(_player.IsImmune);

            Run(0.8f);
            _player.TakeDamage(10, Vector2.Zero);
            Run(0.2f);
            Assert.True(_player.IsImmune);
            Assert.Equal(_player.MaxHealth - 18, _player.Health);
        }

        [Theory]
        [InlineData(StatusEffect.Burning)]
        [InlineData(StatusEffect.VoidFlames)]
        [InlineData(StatusEffect.Burning, StatusEffect.VoidFlames)]
        public void Water_PutsOutTheFire(params StatusEffect[] fires)
        {
            var mob = CreateMob(Mobs.Zombie);
            foreach (var fire in fires)
            {
                _player.AddEffect(fire, 3f);
                mob.AddEffect(fire, 3f);
            }
            Fill(lava: false);

            Run(0.05f);
            Run(mob, 0.05f);
            Assert.False(_player.IsBurning);
            Assert.False(mob.IsBurning);
        }

        [Theory]
        [InlineData(Weather.Rainy, false, false, false)]
        [InlineData(Weather.FoggyRain, false, false, false)]
        [InlineData(Weather.Overcast, false, false, true)]
        [InlineData(Weather.Rainy, true, false, true)]
        [InlineData(Weather.Rainy, false, true, true)]
        public void Rain_PutsOutTheFire_UnlessSomethingKeepsItOff(Weather weather, bool roof, bool wall, bool burns)
        {
            Shelter(roof, wall);
            _map.weather.Restore(weather, 100f);
            var mob = CreateMob(Mobs.Zombie);
            mob.AddEffect(StatusEffect.Burning, 3f);
            _player.AddEffect(StatusEffect.Burning, 3f);

            Run(0.05f);
            Run(mob, 0.05f);
            Assert.Equal(burns, _player.IsBurning);
            Assert.Equal(burns, mob.IsBurning);
        }

        [Fact]
        public void Snow_DoesNotPutOutTheFire()
        {
            _map.weather.Restore(Weather.Rainy, 100f);
            _map.weather.Update(Frame, Biome.TundraForest);
            _player.AddEffect(StatusEffect.Burning, 3f);
            Run(0.05f);
            Assert.True(_player.IsBurning);
        }

        [Fact]
        public void Lava_StillHurtsInTheRain_ButSetsNothingOnFire()
        {
            _map.weather.Restore(Weather.Rainy, 100f);
            Fill(lava: true);
            Run(0.05f);
            Assert.False(_player.IsBurning);
            Assert.Equal(_player.MaxHealth - Entity.Entity.LavaDamage, _player.Health);
        }

        [Theory]
        [InlineData(StatusEffect.Burning, false, false)]
        [InlineData(StatusEffect.Burning, true, true)]
        [InlineData(StatusEffect.VoidFlames, false, false)]
        [InlineData(StatusEffect.VoidFlames, true, true)]
        public void Hits_DontSetFireInTheRain(StatusEffect fire, bool roof, bool burns)
        {
            Shelter(roof, wall: false);
            _map.weather.Restore(Weather.Rainy, 100f);
            var mob = CreateMob(Mobs.Zombie);
            new HitDebuff { Type = fire, Seconds = 3 }.Apply(mob, _map, new Random(1));
            Assert.Equal(burns, mob.IsBurning);
        }

        private void Shelter(bool roof, bool wall)
        {
            for (int x = 0; x < _map.TilesWide; x++)
            {
                if (roof) _map.SetTile(_map.GetTileAt(x, Floor - 8), (int)TileType.Stone);
                for (int y = Floor - 4; wall && y < Floor; y++) _map.GetBackgroundTileAt(x, y).TileId = (int)TileType.Stone;
            }
        }

        [Fact]
        public void BurningMob_GivesLight()
        {
            var mob = CreateMob(Mobs.Slime);
            Assert.Empty(mob.GetLights());
            mob.AddEffect(StatusEffect.Burning, 3f);
            Assert.True(Assert.Single(mob.GetLights()).Item.IsFlickeringLight);
        }

        [Theory]
        [InlineData(Items.FireArrow, StatusEffect.Burning, 0.45, 0.55)]
        [InlineData(Items.VoidArrow, StatusEffect.VoidFlames, 0.03, 0.07)]
        [InlineData(Items.WoodenArrow, null, 0, 0)]
        public void Arrows_SetSomeOfTheMobsTheyHitOnFire(Items arrow, StatusEffect? fire, double min, double max)
        {
            const int Shots = 2000;
            var random = new Random(1);
            int burning = 0;
            for (int i = 0; i < Shots; i++)
            {
                var mob = CreateMob(Mobs.Zombie, 20);
                var start = mob.GetRectangle().Center.ToVector2() - new Vector2(30, 0);
                var projectile = new Projectile(Get(arrow), start, new Vector2(1200, 0), 2000, 1, 0) { Targets = new[] { mob }, Random = random };
                for (int step = 0; step < 10 && projectile.IsActive; step++) projectile.Update(Frame, _map);

                Assert.True(mob.WasAttacked);
                if (!mob.IsBurning) continue;
                burning++;
                Assert.Equal(fire, Assert.Single(mob.Fires));
                Assert.Equal(3f, mob.Effects[fire!.Value]);
            }
            Assert.InRange(burning / (double)Shots, min, max);
        }

        [Theory]
        [InlineData(Items.WoodenArrow, 0, 0)]
        [InlineData(Items.FireArrow, 0.45, 0.55)]
        [InlineData(Items.VoidArrow, 0, 0)]
        public void VoidBow_AddsVoidFlamesToWhatTheArrowDoes(Items arrow, double minBurning, double maxBurning)
        {
            const int Shots = 4000;
            var random = new Random(1);
            int burning = 0, voidFlames = 0;
            for (int i = 0; i < Shots; i++)
            {
                var mob = CreateMob(Mobs.Zombie, 20);
                var start = mob.GetRectangle().Center.ToVector2() - new Vector2(30, 0);
                var projectile = new Projectile(Get(arrow), start, new Vector2(1200, 0), 2000, 1, 0) { Weapon = Get(Items.VoidBow), Targets = new[] { mob }, Random = random };
                for (int step = 0; step < 10 && projectile.IsActive; step++) projectile.Update(Frame, _map);

                if (mob.Effects.ContainsKey(StatusEffect.Burning)) burning++;
                if (mob.Effects.ContainsKey(StatusEffect.VoidFlames)) voidFlames++;
            }
            Assert.InRange(burning / (double)Shots, minBurning, maxBurning);
            // Also with the void arrow, whose chance doesn't add up with that of the bow
            Assert.InRange(voidFlames / (double)Shots, 0.038, 0.062);
        }

        [Fact]
        public void IceBow_FreezesAFewOfTheMobsItHits()
        {
            const int Shots = 4000;
            var random = new Random(1);
            var bow = Get(Items.IceBow);
            int frozen = 0;
            for (int i = 0; i < Shots; i++)
            {
                var mob = CreateMob(Mobs.Zombie, 20);
                var start = mob.GetRectangle().Center.ToVector2() - new Vector2(30, 0);
                var arrow = new Projectile(bow, start, new Vector2(1200, 0), 2000, 1, 0) { Weapon = bow, Targets = new[] { mob }, Random = random };
                for (int step = 0; step < 10 && arrow.IsActive; step++) arrow.Update(Frame, _map);
                if (mob.Effects.ContainsKey(StatusEffect.Frozen)) frozen++;
            }
            Assert.InRange(frozen / (double)Shots, 0.038, 0.062);
        }

        [Theory]
        [InlineData("\"IsAmmo\": true, \"HitDebuff\": { \"Type\": \"Burning\", \"Seconds\": 0 }")]
        [InlineData("\"IsAmmo\": true, \"HitDebuff\": { \"Type\": \"Burning\", \"Seconds\": 3, \"Chance\": 1.5 }")]
        [InlineData("\"IsAmmo\": true, \"HitDebuff\": { \"Type\": \"BrokenArmor\", \"Seconds\": 3 }")]
        [InlineData("\"IsWeapon\": true, \"HitDebuff\": { \"Type\": \"Burning\", \"Seconds\": 3 }")]
        public void DebuffsThatWouldDoNothing_AreReported(string properties)
        {
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseItems($"[{{ \"Id\": 0, \"Name\": \"Test\", {properties} }}]"));
        }

        [Theory]
        [InlineData(16, 16)]
        [InlineData(28, 20)]
        [InlineData(18, 42)]
        [InlineData(112, 80)]
        public void Flames_StayOnTheBody(int width, int height)
        {
            for (double time = 0; time < 5; time += 0.05)
            {
                Assert.All(FlameManager.GetFlames(width, height, 7, time), flame =>
                {
                    Assert.InRange(flame.Frame, 0, FlameManager.Frames - 1);
                    Assert.InRange(flame.Opacity, 0f, 1f);
                    Assert.InRange(flame.Offset.X, -FlameManager.FrameWidth / 2f, width - FlameManager.FrameWidth / 2f);
                    Assert.InRange(flame.Offset.Y, 0f, height - FlameManager.FrameHeight);
                });
            }
        }

        [Fact]
        public void Flames_OnlyMoveWhileTheyAreNotSeen()
        {
            const double Step = 0.01;
            var before = FlameManager.GetFlames(112, 80, 7, 0).ToList();
            var places = new HashSet<Vector2>();
            for (double time = Step; time < 5; time += Step)
            {
                var now = FlameManager.GetFlames(112, 80, 7, time).ToList();
                for (int i = 0; i < now.Count; i++)
                {
                    places.Add(now[i].Offset);
                    // It never appears or disappears at once
                    Assert.InRange(Math.Abs(now[i].Opacity - before[i].Opacity), 0f, 0.1f);
                    if (now[i].Offset != before[i].Offset) Assert.InRange(now[i].Opacity, 0f, 0.1f);
                }
                before = now;
            }
            Assert.True(places.Count > before.Count * 3, $"{places.Count} places");
        }

        [Fact]
        public void Flames_AreMoreOnLargerBodies_AndDifferentOnEachOne()
        {
            Assert.True(FlameManager.GetFlames(112, 80, 7, 1).Count() > 5 * FlameManager.GetFlames(28, 20, 7, 1).Count());
            Assert.NotEqual(FlameManager.GetFlames(28, 20, 7, 1), FlameManager.GetFlames(28, 20, 8, 1));
        }
    }
}
