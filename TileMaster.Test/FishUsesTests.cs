using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Food, potions and weapons made from fish.</summary>
    public class FishUsesTests : IDisposable
    {
        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;
        private readonly TestPlayer _player;

        public FishUsesTests()
        {
            TestHelper.Initialize();
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            _player = new TestPlayer();
            _player.SetPosition(new Vector2(200, 200));
        }

        public void Dispose() => Global.ReferenceMobs = _previousMobs;

        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
            public ToolSwing CurrentSwing => (ToolSwing)typeof(Player).GetField("_swing", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(this)!;
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private void Consume(Items item) => Assert.True(_player.Drink(Get(item).Potion, out _));

        [Theory]
        [InlineData(Items.CookedFish, "Campfire", Items.Carp, 1)]
        [InlineData(Items.CookedFish, "Campfire", Items.Icefin, 1)]
        [InlineData(Items.MushroomStew, "Campfire", Items.Sporefish, 1, Items.Trout, 1, Items.Fungus, 2)]
        [InlineData(Items.GoldenRoast, "Campfire", Items.GoldenCarp, 1, Items.Sunpetal, 2)]
        [InlineData(Items.AnglerPotion, "Alchemy Table", Items.Trout, 1, Items.Sunpetal, 1, Items.GlassBottle, 1)]
        [InlineData(Items.ThornsPotion, "Alchemy Table", Items.Sandfish, 1, Items.Cactus, 1, Items.GlassBottle, 1)]
        [InlineData(Items.CalmPotion, "Alchemy Table", Items.BlindCavefish, 1, Items.Paleroot, 1, Items.GlassBottle, 1)]
        [InlineData(Items.ClarityPotion, "Alchemy Table", Items.CrystalTetra, 1, Items.Paleroot, 1, Items.GlassBottle, 1)]
        [InlineData(Items.RockfishMaul, "Anvil", Items.Rockfish, 2, Items.BronzeIngot, 4, Items.Wood, 2)]
        [InlineData(Items.IcefinBlade, "Anvil", Items.Icefin, 3, Items.BronzeIngot, 4, Items.Wood, 1)]
        [InlineData(Items.AnglerTome, "Crafting Table", Items.VoidAngler, 2, Items.ArcaneTome, 1)]
        public void AreMadeAtTheirStation(Items made, string station, params object[] ingredients)
        {
            var crafting = new CraftingManager();
            for (int i = 0; i < ingredients.Length; i += 2) _player.AddItem(Get((Items)ingredients[i]), (int)ingredients[i + 1]);

            Assert.True(crafting.Craft(_player, Assert.Single(crafting.GetAvailableRecipes(_player, station), r => r.OutputItemId == (int)made)));
            var left = Assert.Single(_player.ActionBar.Values.Concat(_player.Inventory.Values), stack => stack != null);
            Assert.Equal((Get(made).Name, 1), (left.Item.Name, left.Quantity));
        }

        [Fact]
        public void EveryFish_IsUsedByARecipe() => Assert.All(Global.ReferenceItems.Where(item => item.IsFish), fish =>
            Assert.Contains(new CraftingManager().Recipes, recipe => recipe.Ingredients.Any(ingredient => ingredient.Accepts(fish.Id))));

        [Fact]
        public void OnlyTheLastMealCounts_AndMealsAreNoPotions()
        {
            Consume(Items.CookedFish);
            Assert.Equal(1, _player.ActiveBonuses.Regeneration);
            int health = _player.MaxHealth;

            Consume(Items.GoldenRoast);
            Assert.Equal(new[] { StatusEffect.Feasted }, _player.Effects.Keys);
            Assert.Equal((3, 3, health + 40), (_player.ActiveBonuses.Regeneration, _player.ActiveBonuses.Damage, _player.MaxHealth));

            Consume(Items.MushroomStew);
            Assert.Equal(new[] { StatusEffect.Hearty }, _player.Effects.Keys);
            Assert.Equal(0, _player.Records.PotionsDrunk);

            Consume(Items.CalmPotion);
            Assert.Equal(2, _player.Effects.Count);
            Assert.Equal(1, _player.Records.PotionsDrunk);
        }

        [Fact]
        public void Potions_GiveTheirBonus()
        {
            foreach (var potion in new[] { Items.AnglerPotion, Items.ThornsPotion, Items.CalmPotion, Items.ClarityPotion }) Consume(potion);

            var bonuses = _player.ActiveBonuses;
            Assert.Equal((25, 6, 0.5f), (bonuses.FishingPower, bonuses.AttackerDamage, bonuses.SpawnRateFactor));
            Assert.Equal((3, 3), (bonuses.ManaRegeneration, bonuses.MagicDamage));
        }

        [Theory]
        [InlineData("""[{ "Name": "Soup", "Potion": { "Effect": "Swiftness", "Seconds": 5, "IsMeal": true } }]""")]
        [InlineData("""[{ "Name": "Broth", "Potion": { "Effect": "WellFed", "Seconds": 5 } }]""")]
        public void MealsAndPotions_CantGiveTheEffectsOfTheOther(string json) =>
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseItems(json));

        [Fact]
        public void IcefinBlade_SometimesFreezes_ButTheMaulNever()
        {
            Assert.InRange(CountFrozen(Items.IcefinBlade), 60 * 0.1, 60 * 0.5);
            Assert.Equal(0, CountFrozen(Items.RockfishMaul));
        }

        /// <summary>How many of 60 zombies that a weapon hits are frozen.</summary>
        private int CountFrozen(Items weapon)
        {
            var map = TestHelper.CreateTestMap(3, 2);
            var random = new Random(1);
            int frozen = 0;
            for (int i = 0; i < 60; i++)
            {
                var mobs = new MobManager(map, _player, null, random);
                var zombie = mobs.Spawn(Global.ReferenceMobs[(int)Mobs.Zombie], _player.GetPosition() + new Vector2(8, 0));
                _player.Swing(Get(weapon), _player.GetPosition() + new Vector2(100, 0));
                for (int step = 0; step < 30; step++)
                {
                    _player.CurrentSwing.Update(1 / 60f);
                    _player.HitMobs(mobs.Mobs, map, random);
                }
                Assert.True(zombie.Health < zombie.MaxHealth);
                if (zombie.Effects.ContainsKey(StatusEffect.Frozen)) frozen++;
            }
            return frozen;
        }
    }
}
