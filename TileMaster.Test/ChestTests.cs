using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class ChestTests
    {
        private const int X = 10;
        private const int Y = 10;

        private static int Id(Map.Map map, int x, int y) => y * map.TilesWide + x;

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 0)]
        [InlineData(0, 1)]
        [InlineData(1, 1)]
        public void Chest_CanOnlyBeMinedWhenEmpty(int dx, int dy)
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id(map, X, Y + 2), (int)TileType.Stone);
            Assert.True(map.PlaceItem(1, Id(map, X, Y), Global.ReferenceItems[(int)Items.Chest]));
            var tile = map.GetTileAt(X, Y);
            var container = map.containers.GetContainer(tile.ContainerId!.Value);
            container.Items[39] = new InventoryItem(Global.ReferenceItems[(int)Items.Stone], 1);

            for (int i = 0; i < 5; i++) Assert.Empty(map.PerformActionOnTile(1, Id(map, X + dx, Y + dy), ToolAction.MineBlock));
            Assert.Equal("Chest", tile.PlacedItem.Name);
            Assert.Equal(0, tile.MiningProgress);
            Assert.Equal(1, map.containers.GetContainer(container.Id).Items[39].Quantity);

            container.Items[39] = null;
            Assert.Equal("Chest", Assert.Single(map.PerformActionOnTile(1, Id(map, X + dx, Y + dy), ToolAction.MineBlock)).Name);
            Assert.Null(tile.PlacedItem);
            Assert.Null(map.containers.GetContainer(container.Id));
        }

        [Fact]
        public void TakeAll_EmptiesTheChest()
        {
            TestHelper.Initialize();
            var stone = Global.ReferenceItems[(int)Items.Stone];
            var player = new Player();
            player.ActionBar[0] = new InventoryItem(stone, 1);
            var container = new Container();
            container.Items[0] = new InventoryItem(stone, 5);
            container.Items[39] = new InventoryItem(Global.ReferenceItems[(int)Items.Anvil], 1);

            player.TakeAll(container);

            Assert.Equal(40, container.Items.Count);
            Assert.All(container.Items.Values, Assert.Null);
            Assert.Equal(6, player.ActionBar[0].Quantity);
            Assert.Equal("Anvil", player.ActionBar[1].Item.Name);
        }

        [Fact]
        public void TakeAll_LeavesWhatDoesNotFit()
        {
            TestHelper.Initialize();
            var stone = Global.ReferenceItems[(int)Items.Stone];
            var anvil = Global.ReferenceItems[(int)Items.Anvil];
            var player = new Player();
            for (int i = 0; i < 10; i++) player.ActionBar[i] = new InventoryItem(stone, stone.StackSize);
            for (int i = 0; i < Player.InventorySlots; i++) player.Inventory[i] = new InventoryItem(stone, stone.StackSize);
            player.Inventory[7].Quantity -= 2;
            var container = new Container();
            container.Items[0] = new InventoryItem(anvil, 1);
            container.Items[1] = new InventoryItem(stone, 5);

            player.TakeAll(container);

            Assert.Equal(1, container.Items[0].Quantity);
            Assert.Equal(3, container.Items[1].Quantity);
            Assert.Equal(stone.StackSize, player.Inventory[7].Quantity);
        }

        [Fact]
        public void TakeFrom_TakesOnlyThatStack()
        {
            TestHelper.Initialize();
            var stone = Global.ReferenceItems[(int)Items.Stone];
            var player = new Player();
            var container = new Container();
            container.Items[3] = new InventoryItem(stone, 5);
            container.Items[4] = new InventoryItem(stone, 7);

            player.TakeFrom(container, 3);
            player.TakeFrom(container, 20); // Empty

            Assert.Null(container.Items[3]);
            Assert.Equal(7, container.Items[4].Quantity);
            Assert.Equal(5, player.ActionBar[0].Quantity);
        }

        [Fact]
        public void Store_FillsStacksOfTheSameItem_ThenTheFirstEmptySlot()
        {
            TestHelper.Initialize();
            var stone = Global.ReferenceItems[(int)Items.Stone];
            var player = new Player();
            player.Inventory[13] = new InventoryItem(stone, 5);
            var container = new Container();
            container.Items[0] = new InventoryItem(Global.ReferenceItems[(int)Items.Anvil], 1);
            container.Items[8] = new InventoryItem(stone, stone.StackSize - 2);

            container.Store(player.Inventory, 13);

            Assert.Null(player.Inventory[13]);
            Assert.Equal(stone.StackSize, container.Items[8].Quantity);
            Assert.Equal(3, container.Items[1].Quantity);
        }

        [Fact]
        public void Store_LeavesWhatDoesNotFit()
        {
            TestHelper.Initialize();
            var stone = Global.ReferenceItems[(int)Items.Stone];
            var player = new Player();
            player.ActionBar[2] = new InventoryItem(stone, 5);
            var container = new Container();
            for (int i = 0; i < 40; i++) container.Items[i] = new InventoryItem(stone, stone.StackSize);
            container.Items[39].Quantity -= 2;

            container.Store(player.ActionBar, 2);

            Assert.Equal(40, container.Items.Count);
            Assert.Equal(stone.StackSize, container.Items[39].Quantity);
            Assert.Equal(3, player.ActionBar[2].Quantity);
        }
    }
}
