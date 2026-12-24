using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Entity.Tiles;
using Xunit;

namespace TileMaster.Test
{
    public class IronOreTests
    {
        [Fact]
        public void IsASolidBlock_ThatGivesItselfBackWhenMined()
        {
            var map = TestHelper.CreateTestMap();
            var ore = Global.ReferenceItems[(int)Items.IronOre];
            var tile = map.GetTileAt(5, 5);
            map.SetTile(map.GetTileAt(5, 6), (int)TileType.Stone);

            Assert.True(map.PlaceTile(1, tile.GlobalId, ore.TileId));
            Assert.Equal((int)TileType.IronOre, tile.TileId);
            Assert.True(tile.IsSolid && tile.IsOccupied);

            var pickaxe = Global.ReferenceItems[(int)Items.Pickaxe];
            Assert.Same(ore, Assert.Single(map.PerformActionOnTile(1, tile.GlobalId, ToolAction.MineBlock, pickaxe)));
            Assert.Equal((int)TileType.Air, tile.TileId);
        }

        [Fact]
        public void UsesItsThreeTextures()
        {
            TestHelper.Initialize();
            var variants = Global.AtlasMap["IronOre1"];
            var used = new HashSet<Microsoft.Xna.Framework.Rectangle>();
            for (int x = 0; x < 50; x++) used.Add(variants.GetVariant(x, 7));

            Assert.Equal(new[] { "IronOre1", "IronOre2", "IronOre3" }.Select(name => Global.AtlasMap[name].Rectangle).ToHashSet(), used);
        }

        [Fact]
        public void Furnace_SmeltsTwoOresIntoAnIngot_AndLeavesTheOddOne()
        {
            TestHelper.Initialize();
            var recipes = new CraftingManager().Recipes;
            var furnace = new ProcessingStation("Furnace");
            furnace.Inputs[0] = new InventoryItem(Global.ReferenceItems[(int)Items.IronOre], 5);

            furnace.Update(1.9, recipes);
            Assert.True(furnace.IsWorking);
            Assert.Null(furnace.Outputs[0]);

            furnace.Update(60, recipes);
            Assert.False(furnace.IsWorking);
            Assert.Equal(1, furnace.Inputs[0].Quantity);
            Assert.Equal(((int)Items.IronIngot, 2), (furnace.Outputs[0].ItemId, furnace.Outputs[0].Quantity));
        }

        [Fact]
        public void IronBucket_IsMadeFromIngotsAtTheAnvil()
        {
            TestHelper.Initialize();
            var recipe = Assert.Single(new CraftingManager().Recipes, r => r.OutputItemId == (int)Items.IronBucket);

            Assert.Equal("Anvil", recipe.RequiredStation);
            var ingredient = Assert.Single(recipe.Ingredients);
            Assert.Equal(((int)Items.IronIngot, 3), (ingredient.ItemId, ingredient.Quantity));
        }
    }
}
