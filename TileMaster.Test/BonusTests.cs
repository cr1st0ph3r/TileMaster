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
    public class BonusTests : IDisposable
    {
        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly List<ItemSet> _previousSets = Global.ItemSets;
        private readonly StillPlayer _player = new StillPlayer();

        public void Dispose() => Global.ItemSets = _previousSets;

        /// <summary>Player with a hitbox but no sprite.</summary>
        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
            public bool ResistsLava => IsImmuneToLava;
            public StillPlayer() => SetPosition(new Vector2(200, 200));
        }

        /// <summary>One of each kind of bonus. A new kind has to be added here, or <see cref="EveryKind_IsCombinedAndDescribed"/> fails.</summary>
        private static readonly Dictionary<string, Bonuses> Kinds = new()
        {
            [nameof(Bonuses.Defense)] = new() { Defense = 2 },
            [nameof(Bonuses.DefenseFactor)] = new() { DefenseFactor = 0.5f },
            [nameof(Bonuses.AttackerDamage)] = new() { AttackerDamage = 3 },
            [nameof(Bonuses.Damage)] = new() { Damage = 2 },
            [nameof(Bonuses.BonusDamage)] = new() { BonusDamage = new() { [MobFamily.Slime] = 4 } },
            [nameof(Bonuses.FamilyDefense)] = new() { FamilyDefense = new() { [MobFamily.Skeleton] = 4 } },
            [nameof(Bonuses.MeleeDamage)] = new() { MeleeDamage = 2 },
            [nameof(Bonuses.MeleeDamageFactor)] = new() { MeleeDamageFactor = 1.5f },
            [nameof(Bonuses.RangedDamage)] = new() { RangedDamage = 2 },
            [nameof(Bonuses.RangedDamageFactor)] = new() { RangedDamageFactor = 1.5f },
            [nameof(Bonuses.MagicDamage)] = new() { MagicDamage = 2 },
            [nameof(Bonuses.MagicDamageFactor)] = new() { MagicDamageFactor = 1.5f },
            [nameof(Bonuses.BurnChance)] = new() { BurnChance = 0.2f },
            [nameof(Bonuses.ManaPerKill)] = new() { ManaPerKill = 5 },
            [nameof(Bonuses.AmmoSaving)] = new() { AmmoSaving = 0.2f },
            [nameof(Bonuses.Mana)] = new() { Mana = 20 },
            [nameof(Bonuses.ManaRegeneration)] = new() { ManaRegeneration = 2 },
            [nameof(Bonuses.Health)] = new() { Health = 20 },
            [nameof(Bonuses.Regeneration)] = new() { Regeneration = 2 },
            [nameof(Bonuses.Speed)] = new() { Speed = 2 },
            [nameof(Bonuses.SpeedFactor)] = new() { SpeedFactor = 1.5f },
            [nameof(Bonuses.JumpHeightFactor)] = new() { JumpHeightFactor = 1.5f },
            [nameof(Bonuses.AirJumps)] = new() { AirJumps = 1 },
            [nameof(Bonuses.StopsLava)] = new() { StopsLava = true },
            [nameof(Bonuses.OreGlowRadius)] = new() { OreGlowRadius = 5 },
            [nameof(Bonuses.RevealsEnemies)] = new() { RevealsEnemies = true },
            [nameof(Bonuses.SpawnRateFactor)] = new() { SpawnRateFactor = 1.5f },
            [nameof(Bonuses.FishingPower)] = new() { FishingPower = 25 },
            [nameof(Bonuses.BaitSaving)] = new() { BaitSaving = 0.2f },
            [nameof(Bonuses.DoubleCatchChance)] = new() { DoubleCatchChance = 0.2f },
            [nameof(Bonuses.PotionDuration)] = new() { PotionDuration = 0.2f },
            [nameof(Bonuses.PotionStrength)] = new() { PotionStrength = 0.2f },
            [nameof(Bonuses.DoubleBrewChance)] = new() { DoubleBrewChance = 0.2f },
            [nameof(Bonuses.IngotSaving)] = new() { IngotSaving = 0.2f },
            [nameof(Bonuses.ToolSpeed)] = new() { ToolSpeed = 0.2f },
            [nameof(Bonuses.MasterworkChance)] = new() { MasterworkChance = 0.2f },
            [nameof(Bonuses.QuartzSaving)] = new() { QuartzSaving = 0.2f },
            [nameof(Bonuses.DoubleCutChance)] = new() { DoubleCutChance = 0.2f },
            [nameof(Bonuses.EnchantedRingChance)] = new() { EnchantedRingChance = 0.2f },
            [nameof(Bonuses.MealDuration)] = new() { MealDuration = 0.2f },
            [nameof(Bonuses.FishSaving)] = new() { FishSaving = 0.2f },
            [nameof(Bonuses.DoubleMealChance)] = new() { DoubleMealChance = 0.2f },
        };

        private void Wear(int slot, Item item) => _player.Equipment[slot] = new InventoryItem(item, 1);

        [Fact]
        public void EveryKind_IsCombinedAndDescribed()
        {
            foreach (var property in typeof(Bonuses).GetProperties())
            {
                Assert.True(Kinds.TryGetValue(property.Name, out var bonus), $"{property.Name} is not in this test");
                Assert.Equal(property.GetValue(bonus), property.GetValue(Bonuses.Combine(new[] { new Bonuses { }, bonus! })));
                // The defense is shown apart
                if (property.Name != nameof(Bonuses.Defense)) Assert.Single(BonusDetails.Describe(bonus!));
            }
            Assert.Empty(BonusDetails.Describe(Bonuses.Combine(Array.Empty<Bonuses>())));
        }

        [Fact]
        public void Combine_AddsAmounts_MultipliesFactors_AndKeepsTheLongestReach()
        {
            var both = Bonuses.Combine(new[]
            {
                new Bonuses { Defense = 1, AttackerDamage = 2, BonusDamage = new() { [MobFamily.Slime] = 5 }, SpeedFactor = 0.5f, JumpHeightFactor = 2f, OreGlowRadius = 20 },
                new Bonuses { Defense = 3, AttackerDamage = 4, BonusDamage = new() { [MobFamily.Slime] = 1, [MobFamily.Zombie] = 2 }, SpeedFactor = 1.5f, JumpHeightFactor = 2f, OreGlowRadius = 8 }
            });
            Assert.Equal((4, 6, 0.75f, 4f, 20), (both.Defense, both.AttackerDamage, both.SpeedFactor, both.JumpHeightFactor, both.OreGlowRadius));
            Assert.Equal(new Dictionary<MobFamily, int> { [MobFamily.Slime] = 6, [MobFamily.Zombie] = 2 }, both.BonusDamage);
        }

        [Fact]
        public void WornItem_CanDoWhatPotionsDo_OnlyWhileItIsWorn()
        {
            Wear(3, new Item { EquipmentType = EquipmentType.Feet, SpeedFactor = 1.1f, JumpHeightFactor = 1.2f, StopsLava = true, OreGlowRadius = 7 });

            Assert.Equal((1.1f, 1.2f, true), (_player.SpeedFactor, _player.JumpHeightFactor, _player.ResistsLava));
            Assert.NotNull(_player.GetOreGlow());
            Assert.Equal(new[] { "Level 1 (0 / 100 experience)", "0 defense", "+10% walking speed", "+20% jump height", "Immune to lava", "Ores glow up to 7 tiles away" }, PlayerStats.For(_player));

            _player.Equipment[3] = null;
            Assert.Equal((1f, 1f, false), (_player.SpeedFactor, _player.JumpHeightFactor, _player.ResistsLava));
            Assert.Null(_player.GetOreGlow());
        }

        [Fact]
        public void SetBonusDamage_CountsForAnyWeapon()
        {
            var items = new List<Item>
            {
                new Item { Id = 1000, Name = "Cap", EquipmentType = EquipmentType.Head },
                new Item { Id = 1001, Name = "Ring", EquipmentType = EquipmentType.Accessory }
            };
            Global.ItemSets = DataLoader.ParseItemSets("""[{ "Name": "A", "Items": ["Cap", "Ring"], "BonusDamage": { "Slime": 3 } }]""", items);
            var slime = new Mob();
            slime.Load(null, new Vector2(280, 200), DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.Slime]);
            var bow = new Item { IsWeapon = true, WeaponDamage = 4, RangedVelocity = 6 };
            Assert.Equal(0, _player.GetAttackBonuses(bow).GetBonusDamage(slime));

            Wear(0, items[0]);
            Wear(5, items[1]);
            Assert.Equal(3, _player.GetAttackBonuses(bow).GetBonusDamage(slime));

            var projectiles = new ProjectileManager(_map, _player, new[] { slime });
            projectiles.Shoot(bow, new Item { AffectedByGravity = false }, slime.GetRectangle().Center.ToVector2());
            // It was already shot
            _player.Equipment.Clear();
            for (int i = 0; i < 60; i++) projectiles.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)));
            Assert.Equal(4 + 3, slime.MaxHealth - slime.Health);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void SingleItem_CanHurtAttackers(bool held)
        {
            var item = new Item { AttackerDamage = 2, IsWeapon = held, EquipmentType = held ? null : EquipmentType.Accessory };
            if (held) _player.HeldItem = item;
            else Wear(5, item);
            var mobs = new MobManager(_map, _player, null);
            var mob = mobs.Spawn(new ReferenceMob { Name = "Test", Movement = "Walk", HitboxWidth = 16, HitboxHeight = 16, Health = 5, AttackPower = 14 }, _player.GetPosition());

            mobs.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f)), new Rectangle(-10000, -10000, 20000, 20000), new Rectangle(-10000, -10000, 20000, 20000));

            Assert.Equal(2, mob.MaxHealth - mob.Health);
        }

        [Fact]
        public void HeldWeapon_CountsOnce()
        {
            var sword = Global.ReferenceItems[(int)Items.SlimeSlayer];
            _player.HeldItem = sword;
            Assert.Equal(5, _player.GetAttackBonuses(sword).BonusDamage[MobFamily.Slime]);
            Assert.Equal(new[] { "Level 1 (0 / 100 experience)", "0 defense", "+5 damage against slimes" }, PlayerStats.For(_player));
        }

        [Theory]
        [InlineData("""[{ "Name": "A", "Defense": 1 }]""", "Defense")]
        [InlineData("""[{ "Name": "A", "BonusDamage": { "Slime": 1 } }]""", "BonusDamage")]
        [InlineData("""[{ "Name": "A", "IsAmmo": true, "BonusDamage": { "Slime": 1 }, "SpeedFactor": 2 }]""", "SpeedFactor")]
        public void BonusThatWouldDoNothing_IsReported(string json, string kind)
        {
            var error = Assert.Throws<InvalidDataException>(() => DataLoader.ParseItems(json));
            Assert.Contains($"\"A\": {kind} would", error.Message);
        }

        [Fact]
        public void UnknownBonus_IsReported()
        {
            Assert.ThrowsAny<Newtonsoft.Json.JsonException>(() => DataLoader.ParseItems("""[{ "Name": "A", "IsWeapon": true, "AtackerDamage": 1 }]"""));
        }
    }
}
