using System.Reflection;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class RingTests : IDisposable
    {
        private static readonly Rectangle Everywhere = new Rectangle(-10000, -10000, 20000, 20000);
        private static readonly Items[] Rings =
        {
            Items.RingOfVigor, Items.RingOfMight, Items.RingOfSwiftness, Items.RingOfResilience, Items.RingOfPeace, Items.RingOfWar
        };

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;
        private readonly StillPlayer _player = new StillPlayer();

        public void Dispose() => Global.ReferenceMobs = _previousMobs;

        /// <summary>Player with a hitbox but no sprite.</summary>
        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
            public StillPlayer()
            {
                // Without textures, but updating the player needs the animations
                var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
                SetPosition(new Vector2(200, 200));
            }
        }

        private static GameTime Frame(float seconds) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

        // The accessories are the last slots
        private void Wear(params Items[] rings)
        {
            for (int i = 0; i < rings.Length; i++) _player.Equipment[Player.ArmorSlots + i] = new InventoryItem(Global.ReferenceItems[(int)rings[i]], 1);
        }

        [Theory]
        [InlineData(Items.RingOfTheGuardian, "Defense: 3", ItemQuality.Rare)]
        [InlineData(Items.RingOfFoxfire, "Light: light green, only while worn", ItemQuality.Rare)]
        [InlineData(Items.RingOfVigor, "+1 health per second")]
        [InlineData(Items.RingOfMight, "+1 damage")]
        [InlineData(Items.RingOfSwiftness, "+1 walking speed")]
        [InlineData(Items.RingOfResilience, "Defense: 1")]
        [InlineData(Items.RingOfPeace, "-10% enemy spawn rate")]
        [InlineData(Items.RingOfWar, "+10% enemy spawn rate")]
        public void Ring_IsAMagicalAccessory_ThatSaysWhatItDoes(Items ring, string stat, ItemQuality quality = ItemQuality.Magical)
        {
            var item = Global.ReferenceItems[(int)ring];
            Assert.Equal((int)ring, item.Id);
            Assert.Equal((quality, EquipmentType.Accessory, 1), (item.Quality, item.EquipmentType, item.StackSize));
            Assert.Equal(new[] { stat }, ItemDetails.For(item, Global.ReferenceItems, new List<Recipe>()).Stats);
            Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, Global.UIIconsLocation, item.UIIcon + ".png")));
        }

        [Fact]
        public void Vigor_BringsBackOneMoreHealthPerSecond()
        {
            int Recover()
            {
                _player.RestoreLevel(1);
                _player.TakeDamage(80, Vector2.Zero);
                int health = _player.Health;
                for (int i = 0; i < 60 * (Player.RegenerationDelay + 10); i++) _player.Update(Frame(1f / 60f), _map);
                return _player.Health - health;
            }

            Assert.InRange(Recover(), 19, 21);
            Wear(Items.RingOfVigor);
            Assert.InRange(Recover(), 29, 31);
        }

        [Fact]
        public void Might_AddsDamageToAnyMob_AndToWhatWasShot()
        {
            Wear(Items.RingOfMight);
            var bow = new Item { IsWeapon = true, WeaponDamage = 4, RangedVelocity = 6 };
            var mob = new Mob();
            mob.Load(null, new Vector2(280, 200), new ReferenceMob { Name = "Test", Movement = "Walk", HitboxWidth = 16, HitboxHeight = 16, Health = 50 });

            var projectiles = new ProjectileManager(_map, _player, new[] { mob });
            projectiles.Shoot(bow, new Item { AffectedByGravity = false }, mob.GetRectangle().Center.ToVector2());
            for (int i = 0; i < 60; i++) projectiles.Update(Frame(1f / 60f));

            Assert.Equal(4 + 1, mob.MaxHealth - mob.Health);
        }

        [Fact]
        public void Swiftness_AddsOneTilePerSecond_AndResilienceOneDefense()
        {
            Assert.Equal((1f, 0), (_player.SpeedFactor, _player.Defense));
            Wear(Items.RingOfSwiftness, Items.RingOfResilience);
            Assert.Equal(_player.MoveSpeed + Global.TileSize, _player.MoveSpeed * _player.SpeedFactor, 0.01f);
            Assert.Equal(1, _player.Defense);

            _player.AddEffect(StatusEffect.Swiftness, 10);
            Assert.Equal((_player.MoveSpeed + Global.TileSize) * 1.25f, _player.MoveSpeed * _player.SpeedFactor, 0.01f);
        }

        [Theory]
        [InlineData(MobType.Enemy, true)]
        [InlineData(MobType.Critter, false)]
        public void PeaceAndWar_ChangeHowOftenEnemiesAppear_ButNotCritters(MobType type, bool changes)
        {
            Global.ReferenceMobs = new List<ReferenceMob>
            {
                // Flies, so that it can appear anywhere in the air
                new ReferenceMob { Name = "Test", Movement = "Fly", HitboxWidth = 16, HitboxHeight = 16, Health = 5, MobType = type, Spawn = new MobSpawnRule { Chance = 0.5f } }
            };

            // The same rolls for each, so only the chance makes a difference
            int CountSpawns(params Items[] rings)
            {
                _player.Equipment.Clear();
                Wear(rings);
                int count = 0;
                for (int seed = 0; seed < 2000; seed++)
                {
                    var mobs = new MobManager(_map, _player, null, new Random(seed));
                    mobs.Update(Frame(60f), new Rectangle(200, 100, 32, 32), Everywhere);
                    count += mobs.Mobs.Count;
                }
                return count;
            }

            int normal = CountSpawns();
            Assert.True(normal > 500, $"only {normal} appeared");
            Assert.InRange(CountSpawns(Items.RingOfPeace) / (double)normal, changes ? 0.86 : 1, changes ? 0.94 : 1);
            Assert.InRange(CountSpawns(Items.RingOfWar) / (double)normal, changes ? 1.06 : 1, changes ? 1.14 : 1);
        }

        [Fact]
        public void RingOfTheGuardian_AddsThreeDefense_AndOnlyTheQuartzGuardianLeavesIt()
        {
            Wear(Items.RingOfTheGuardian);
            Assert.Equal(3, _player.Defense);

            var (mob, drop) = Assert.Single(DataLoader.LoadMobs(Global.ReferenceItems).SelectMany(mob => mob.Drops.Select(drop => (mob, drop))),
                pair => pair.drop.ItemId == (int)Items.RingOfTheGuardian);
            Assert.Equal((int)Mobs.QuartzGuardian, mob.Id);
            Assert.InRange(drop.Chance, 0.001, 0.02);
            Assert.DoesNotContain(Global.LootTiers.SelectMany(tier => tier.Items), item => item.ItemId == (int)Items.RingOfTheGuardian);
        }

        [Fact]
        public void RingOfFoxfire_ShinesGreenWhileWorn_HalfAsBrightAsATorch()
        {
            var ring = Global.ReferenceItems[(int)Items.RingOfFoxfire];
            _player.HeldItem = ring;
            Assert.Empty(_player.GetLights());

            Wear(Items.RingOfFoxfire);
            var light = Assert.Single(_player.GetLights()).Item;
            Assert.Equal(Global.ReferenceItems[(int)Items.Torch].LightIntensity / 2, light.LightIntensity);
            Assert.Equal(Global.ReferenceItems[(int)Items.GreenTorch].LightColor, light.LightColor);
            Assert.False(light.IsFlickeringLight);
        }

        [Fact]
        public void RingOfFoxfire_OnlyComesFromTheFungalBrute()
        {
            var (mob, drop) = Assert.Single(DataLoader.LoadMobs(Global.ReferenceItems).SelectMany(mob => mob.Drops.Select(drop => (mob, drop))),
                pair => pair.drop.ItemId == (int)Items.RingOfFoxfire);
            Assert.Equal((int)Mobs.FungalBrute, mob.Id);
            Assert.InRange(drop.Chance, 0.001, 0.02);
            Assert.DoesNotContain(Global.LootTiers.SelectMany(tier => tier.Items), item => item.ItemId == (int)Items.RingOfFoxfire);
            Assert.DoesNotContain(new CraftingManager().Recipes, recipe => recipe.OutputItemId == (int)Items.RingOfFoxfire);
        }

        [Fact]
        public void EveryRing_IsARareDrop_AndInTheChestsOfTheCaves()
        {
            var mobs = DataLoader.LoadMobs(Global.ReferenceItems);
            foreach (int ring in Rings.Select(ring => (int)ring))
            {
                var drops = mobs.SelectMany(mob => mob.Drops).Where(drop => drop.ItemId == ring).ToList();
                Assert.NotEmpty(drops);
                Assert.All(drops, drop => Assert.InRange(drop.Chance, 0.001, 0.01));

                foreach (var tier in Global.LootTiers)
                {
                    bool isInCaves = tier.Layer >= Layer.Caverns;
                    Assert.Equal(isInCaves ? 1 : 0, tier.Items.Count(item => item.ItemId == ring && item.Chance < 0.1));
                }
            }
        }
    }
}
