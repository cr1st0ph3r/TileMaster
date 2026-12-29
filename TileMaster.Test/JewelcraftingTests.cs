using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class JewelcraftingTests
    {
        private const string Station = "Jewelcrafting Station";

        private readonly CraftingManager _crafting;
        private readonly Player _player = new Player();

        public JewelcraftingTests()
        {
            TestHelper.Initialize();
            _crafting = new CraftingManager();
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private Recipe FindRecipe(Items output) => Assert.Single(_crafting.Recipes, r => r.OutputItemId == (int)output);

        private void Craft(Items output)
        {
            var recipe = FindRecipe(output);
            foreach (var ingredient in recipe.Ingredients)
            {
                int missing = ingredient.Quantity - _crafting.GetTotalItemQuantity(_player, ingredient.ItemId);
                if (missing > 0) _player.AddItem(Global.ReferenceItems[ingredient.ItemId], missing);
            }
            Assert.True(_crafting.Craft(_player, recipe));
        }

        [Fact]
        public void Station_IsMadeAtTheCraftingTable_AndOpensItsOwnRecipes()
        {
            Assert.Equal("Crafting Table", FindRecipe(Items.JewelcraftingStation).RequiredStation);
            Craft(Items.JewelcraftingStation);
            Assert.Equal(1, _crafting.GetTotalItemQuantity(_player, (int)Items.JewelcraftingStation));

            var map = TestHelper.CreateTestMap();
            for (int x = 10; x < 12; x++) map.SetTile(map.GetTileAt(x, 12), (int)TileType.Stone);
            Assert.True(map.PlaceItem(1, 10 * map.TilesWide + 10, Get(Items.JewelcraftingStation)));
            Assert.Equal(Station, map.GetTileAt(10, 10).PlacedItem.Name);
            Assert.Equal(12, _crafting.GetRecipes(Station).Count(r => r.RequiredStation == Station));
        }

        [Theory]
        [InlineData(Items.Ruby, Items.RingOfVigor)]
        [InlineData(Items.Topaz, Items.RingOfMight)]
        [InlineData(Items.Emerald, Items.RingOfSwiftness)]
        [InlineData(Items.Sapphire, Items.RingOfResilience)]
        [InlineData(Items.Diamond, Items.RingOfPeace)]
        [InlineData(Items.Onyx, Items.RingOfWar)]
        public void Gemstone_IsCutFromQuartz_AndSetInItsRing(Items gemstone, Items ring)
        {
            Assert.Equal((int)gemstone, Get(gemstone).Id);
            Assert.False(Get(gemstone).IsPlaceable);
            Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, Global.UIIconsLocation, Get(gemstone).UIIcon + ".png")));

            Assert.Equal((Station, Station), (FindRecipe(gemstone).RequiredStation, FindRecipe(ring).RequiredStation));
            Assert.Contains(FindRecipe(gemstone).Ingredients, i => i.ItemId is (int)Items.Quartz or (int)Items.Amethyst or (int)Items.Citrine);
            Assert.Contains(FindRecipe(ring).Ingredients, i => i.ItemId == (int)gemstone && i.Quantity == 1);

            Craft(gemstone);
            Craft(ring);
            Assert.Equal(1, _crafting.GetTotalItemQuantity(_player, (int)ring));
            Assert.Equal(0, _crafting.GetTotalItemQuantity(_player, (int)gemstone));
        }

        [Fact]
        public void RingOfTheGuardian_CannotBeMade() =>
            Assert.DoesNotContain(_crafting.Recipes, r => r.OutputItemId == (int)Items.RingOfTheGuardian);
    }
}
