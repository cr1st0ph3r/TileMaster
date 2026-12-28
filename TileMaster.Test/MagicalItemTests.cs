using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class MagicalItemTests
    {
        private readonly Map.Map _map = TestHelper.CreateTestMap();

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private static Mob Spawn(Mobs mob, Vector2 position)
        {
            var spawned = new Mob();
            spawned.Load(null, position, DataLoader.LoadMobs(Global.ReferenceItems)[(int)mob]);
            return spawned;
        }

        [Fact]
        public void SlimeSlayer_IsAWoodenSword_ExceptForItsBonus()
        {
            var different = new[] { nameof(Item.Id), nameof(Item.Name), nameof(Item.Description), nameof(Item.VariantOf), nameof(Item.Quality), nameof(Item.BonusDamage) };
            foreach (var property in typeof(Item).GetProperties().Where(p => !different.Contains(p.Name)))
            {
                Assert.Equal(property.GetValue(Get(Items.WoodenSword)), property.GetValue(Get(Items.SlimeSlayer)));
            }
            Assert.Equal(ItemQuality.Magical, Get(Items.SlimeSlayer).Quality);
            Assert.Equal(ItemQuality.Normal, Get(Items.WoodenSword).Quality);
        }

        [Theory]
        [InlineData(Items.SlimeSlayer, Mobs.Slime, 10)]
        [InlineData(Items.SlimeSlayer, Mobs.RedSlime, 6)] // defense of 4
        [InlineData(Items.SlimeSlayer, Mobs.Zombie, 5)]
        [InlineData(Items.WoodenSword, Mobs.Slime, 5)]
        public void Sword_HurtsMoreTheMobsOfItsBonus(Items item, Mobs target, int expected)
        {
            var sword = Get(item).Clone();
            sword.Texture = FakeTexture(24, 24);
            var player = new TestPlayer();
            var mob = Spawn(target, new Vector2(320, 210));

            player.Swing(sword, player.GetPosition() + new Vector2(100, 0));
            while (player.CurrentSwing.IsActive)
            {
                player.CurrentSwing.Update(1f / 60f);
                player.HitMobs(new[] { mob }, _map);
            }

            Assert.Equal(expected, mob.MaxHealth - mob.Health);
        }

        [Theory]
        [InlineData(Mobs.Slime, 4 + 3 + 2)]
        [InlineData(Mobs.Zombie, 4)]
        public void Projectile_AddsTheBonusOfWeaponAndAmmo(Mobs target, int expected)
        {
            var bow = new Item { WeaponDamage = 4, RangedVelocity = 6, BonusDamage = new() { [MobFamily.Slime] = 3 } };
            var arrow = new Item { AffectedByGravity = false, BonusDamage = new() { [MobFamily.Slime] = 2 } };
            var mob = Spawn(target, new Vector2(380, 200));
            var projectiles = new ProjectileManager(_map, new TestPlayer(), new[] { mob });

            projectiles.Shoot(bow, arrow, mob.GetRectangle().Center.ToVector2());
            for (int i = 0; i < 60; i++) projectiles.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)));

            Assert.Equal(expected, mob.MaxHealth - mob.Health);
        }

        [Fact]
        public void SlimeSlayer_IsMadeFromAWoodenSwordAndGel()
        {
            var crafting = new CraftingManager();
            var player = new TestPlayer();
            player.AddItem(Get(Items.WoodenSword), 1);
            player.AddItem(Get(Items.Gel), 9);
            Assert.DoesNotContain(crafting.GetAvailableRecipes(player, "Crafting Table"), r => r.Name == "Slime Slayer");
            player.AddItem(Get(Items.Gel), 1);
            Assert.DoesNotContain(crafting.GetAvailableRecipes(player, "Crafting Table"), r => r.Name == "Slime Slayer");
            player.RestoreLevel(3);

            Assert.True(crafting.Craft(player, Assert.Single(crafting.GetAvailableRecipes(player, "Crafting Table"), r => r.Name == "Slime Slayer")));

            int Owned(Items item) => crafting.GetTotalItemQuantity(player, (int)item);
            Assert.Equal(new[] { 1, 0, 0 }, new[] { Owned(Items.SlimeSlayer), Owned(Items.WoodenSword), Owned(Items.Gel) });
        }

        [Fact]
        public void EveryMob_IsOfTheFamilyInItsName()
        {
            Assert.All(DataLoader.LoadMobs(Global.ReferenceItems), mob => Assert.EndsWith(mob.Family.ToString()!, mob.Name));
        }

        [Fact]
        public void NameColor_IsGreenForMagicalItems_AndBlueForRareOnes()
        {
            Assert.Equal(Color.White, CommonComponents.GetNameColor(ItemQuality.Normal));
            var magical = CommonComponents.GetNameColor(ItemQuality.Magical);
            Assert.True(magical.G > 2 * magical.R && magical.G > 2 * magical.B);
            var rare = CommonComponents.GetNameColor(ItemQuality.Rare);
            Assert.True(rare.B > 2 * rare.R && rare.B > 1.5 * rare.G);
        }

        [Fact]
        public void Variant_KeepsWhatItDoesNotSay()
        {
            var items = DataLoader.ParseItems("""
                [{ "Id": 0, "Name": "Better", "VariantOf": "Plain", "WeaponDamage": 9 },
                 { "Id": 1, "Name": "Plain", "WeaponDamage": 5, "WeaponKnockback": 2 }]
                """);

            Assert.Equal(new[] { 9, 5 }, items.Select(i => i.WeaponDamage));
            Assert.Equal(new[] { 2, 2 }, items.Select(i => i.WeaponKnockback));
            Assert.Equal("Better", items[0].Name);
            Assert.Null(items[1].VariantOf);
        }

        [Theory]
        [InlineData("""[{ "Name": "A", "VariantOf": "B" }]""")]
        [InlineData("""[{ "Name": "A" }, { "Name": "B", "VariantOf": "A" }, { "Name": "C", "VariantOf": "B" }]""")]
        public void Variant_OfSomethingInvalid_IsReported(string json)
        {
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseItems(json));
        }

        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
            public ToolSwing CurrentSwing => (ToolSwing)typeof(Player)
                .GetField("_swing", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(this)!;
            public TestPlayer() => SetPosition(new Vector2(300, 200));
        }

        // Only the size matters, so skip the constructor that requires a graphics device
        private static Texture2D FakeTexture(int width, int height)
        {
            var texture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
            GC.SuppressFinalize(texture);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(Texture2D).GetField("width", flags)!.SetValue(texture, width);
            typeof(Texture2D).GetField("height", flags)!.SetValue(texture, height);
            return texture;
        }
    }
}
