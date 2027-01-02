using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class CraftingTableTests
    {
        private const int X = 10;
        private const int Y = 10;

        private readonly Map.Map _map = TestHelper.CreateTestMap();

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private static int Id(Map.Map map, int x, int y) => y * map.TilesWide + x;

        [Fact]
        public void DropItems_Exist()
        {
            Assert.All(Global.ReferenceTiles.Where(t => t.DropItem != null),
                t => Assert.Contains(Global.ReferenceItems, i => i.Name == t.DropItem));
        }

        [Fact]
        public void Trunks_DropWood_ButLeavesDropNothing()
        {
            _map.SetTile(1, Id(_map, X, Y), (int)TileType.TreeTrunk);
            _map.SetTile(1, Id(_map, X, Y - 1), (int)TileType.TreeLeaf);

            Assert.Empty(_map.PerformActionOnTile(1, Id(_map, X, Y - 1), ToolAction.MineBlock));
            Assert.Contains(_map.PerformActionOnTile(1, Id(_map, X, Y), ToolAction.MineBlock), i => i.Name == "Wood");
            Assert.Equal((int)TileType.Air, _map.GetTileAt(X, Y).TileId);
        }

        [Fact]
        public void Table_IsMadeByHandFromWood()
        {
            var player = new Player();
            var crafting = new CraftingManager();
            player.AddItem(Get(Items.Stone), 100);
            Assert.Empty(crafting.GetAvailableRecipes(player));

            player.AddItem(Get(Items.Wood), 10);
            var recipe = Assert.Single(crafting.GetAvailableRecipes(player), r => r.Name == "Crafting Table");

            Assert.True(crafting.Craft(player, recipe));
            var items = player.ActionBar.Values.Concat(player.Inventory.Values).Where(i => i != null).ToList();
            Assert.Contains(items, i => i.Item.Name == "Crafting Table");
            Assert.DoesNotContain(items, i => i.Item.Name == "Wood");
        }

        [Fact]
        public void FurnaceAndAnvil_NeedTheTable()
        {
            var player = new Player();
            player.AddItem(Get(Items.Stone), 100);
            var crafting = new CraftingManager();

            Assert.Equal(new[] { "Anvil", "Furnace", "Slate Tiles" }, crafting.GetAvailableRecipes(player, "Crafting Table").Select(r => r.Name).Order());
            Assert.Empty(crafting.GetAvailableRecipes(player, "Anvil"));
        }

        [Fact]
        public void Table_TakesTwoByTwoTilesAndIsGivenBackWhenMined()
        {
            _map.SetTile(1, Id(_map, X, Y + 2), (int)TileType.Stone);
            Assert.True(_map.PlaceItem(1, Id(_map, X, Y), Get(Items.CraftingTable)));
            Assert.NotEqual(Microsoft.Xna.Framework.Point.Zero, _map.GetTileAt(X + 1, Y + 1).MultiTileOffset);

            Assert.Equal("Crafting Table", Assert.Single(_map.PerformActionOnTile(1, Id(_map, X + 1, Y + 1), ToolAction.MineBlock)).Name);
            Assert.Null(_map.GetTileAt(X, Y).PlacedItem);
        }
    }
}
