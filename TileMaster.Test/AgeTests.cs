using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Misc;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Uses the save file, so it must not run at the same time as other tests that do.</summary>
    public class AgeTests
    {
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new Player();
        private readonly List<(Age From, Age To)> _reached = new List<(Age From, Age To)>();

        public AgeTests()
        {
            _player.AgeReached += (from, to) => _reached.Add((from, to));
        }

        private static InventoryItem Stack(Items item, int quantity = 1) => new InventoryItem(Global.ReferenceItems[(int)item], quantity);

        private void Craft(Items output)
        {
            var crafting = new CraftingManager();
            var recipe = crafting.Recipes.Single(r => r.OutputItemId == (int)output);
            foreach (var ingredient in recipe.Ingredients) _player.AddItem(Global.ReferenceItems[ingredient.ItemId], ingredient.Quantity);
            Assert.True(crafting.Craft(_player, recipe));
        }

        [Theory]
        [InlineData(Items.CopperSword, Age.Copper)]
        [InlineData(Items.Torch, Age.Copper)]
        [InlineData(Items.BronzeHelmet, Age.Bronze)]
        [InlineData(Items.BronzePickaxe, Age.Bronze)]
        [InlineData(Items.IronBoots, Age.Iron)]
        [InlineData(Items.IronBucket, Age.Iron)]
        [InlineData(Items.SteelSword, Age.Iron)]
        [InlineData(Items.VoidSword, Age.Iron)]
        public void MakingAnItem_BringsThePlayerToItsAge(Items item, Age expected)
        {
            Craft(item);
            Assert.Equal(expected, _player.Age);
        }

        [Fact]
        public void EveryRecipeOfMetalGear_HasTheAgeOfItsMetal()
        {
            foreach (var recipe in new CraftingManager().Recipes.Where(r => r.RequiredStation == "Anvil"))
            {
                bool Uses(Items item) => recipe.Ingredients.Any(i => i.ItemId == (int)item);
                Age? expected = Uses(Items.IronIngot) || Uses(Items.VoidIngot) ? Age.Iron : Uses(Items.BronzeIngot) ? Age.Bronze : null;
                Assert.True(expected == Global.ReferenceItems[recipe.OutputItemId].Age, recipe.Name);
            }
        }

        [Fact]
        public void EachAge_IsReachedOnce_AndNeverLost()
        {
            Craft(Items.BronzeBoots);
            Craft(Items.BronzeGloves);
            Craft(Items.IronBoots);
            Craft(Items.BronzeSword);

            Assert.Equal(new[] { (Age.Copper, Age.Bronze), (Age.Bronze, Age.Iron) }, _reached);
            Assert.Equal(Age.Iron, _player.Age);
        }

        [Fact]
        public void PickingUpAnItem_DoesNotReachItsAge()
        {
            _player.AddItem(Global.ReferenceItems[(int)Items.IronSword], 1);
            Assert.Equal(Age.Copper, _player.Age);
            Assert.Empty(_reached);
        }

        [Theory]
        [InlineData(Age.Copper, "Copper Ore")]
        [InlineData(Age.Bronze, "Copper Ore", "Tin Ore")]
        [InlineData(Age.Iron, "Copper Ore", "Tin Ore", "Iron Ore")]
        public void SlimesAndZombies_DropTheOresUpToTheAge(Age age, params string[] expected)
        {
            _player.Age = age;
            var mobs = new MobManager(_map, _player, null, new Random(1));
            var references = DataLoader.LoadMobs(Global.ReferenceItems).Where(m => m.MobType == MobType.Enemy).ToList();
            Assert.Equal(24, references.Count);

            foreach (var reference in references)
            {
                var ores = new HashSet<string>();
                for (int i = 0; i < 400; i++)
                {
                    mobs.Spawn(reference, new Vector2(100, 100)).TakeDamage(1000, Vector2.Zero);
                    ores.UnionWith(mobs.Update(Frame, Everywhere, Everywhere).Select(d => d.Item.Name).Where(name => name.EndsWith(" Ore")));
                }
                Assert.True(ores.SetEquals(expected), $"{reference.Name}: {string.Join(", ", ores)}");
            }
        }

        [Fact]
        public void Age_IsSavedWithThePlayer()
        {
            _player.Age = Age.Bronze;
            SaveDataManager.SavePlayerData(_player);
            Assert.Equal(Age.Bronze, SaveDataManager.LoadPlayerData().Age);
        }

        [Fact]
        public void OlderSaves_GetTheAgeOfTheGear()
        {
            Assert.Equal(Age.Copper, _player.GuessAge());

            _player.ActionBar[0] = null;
            _player.ActionBar[1] = Stack(Items.CopperPickaxe);
            // None of these say what the player has made
            _player.Inventory[0] = Stack(Items.IronOre, 5);
            _player.Inventory[1] = Stack(Items.SteelSword);
            Assert.Equal(Age.Copper, _player.GuessAge());

            _player.Inventory[2] = Stack(Items.BronzeSword);
            Assert.Equal(Age.Bronze, _player.GuessAge());

            _player.Equipment[0] = Stack(Items.IronHelmet);
            Assert.Equal(Age.Iron, _player.GuessAge());
        }

        [Fact]
        public void Banner_FadesInAndOut()
        {
            var banner = new Banner("Title", "Subtitle");
            Assert.Equal(0f, banner.Opacity);
            banner.Update(Banner.Duration / 2);
            Assert.Equal(1f, banner.Opacity);
            Assert.False(banner.IsOver);
            banner.Update(Banner.Duration / 2);
            Assert.Equal(0f, banner.Opacity);
            Assert.True(banner.IsOver);
        }
    }
}
