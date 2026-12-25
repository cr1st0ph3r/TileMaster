using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Uses the save file, so it must not run at the same time as other tests that do.</summary>
    public class PlayerSaveTests
    {
        [Fact]
        public void SlotsEmptiedByMovingItems_CanBeLoaded()
        {
            TestHelper.Initialize();
            var player = new Player();
            player.Inventory[2] = new InventoryItem(Global.ReferenceItems[(int)Items.TreeSeed], 3);
            player.ActionBar[9] = new InventoryItem(Global.ReferenceItems[(int)Items.StoneBrick], 10);
            player.ActionBar[4] = null;

            // Swap both, which leaves the slot of the seeds empty
            new ItemSlot(player, player.Inventory, 2).MoveStack();
            new ItemSlot(player, player.ActionBar, 9).MoveStack();
            new ItemSlot(player, player.Inventory, 5).MoveStack();
            Assert.Null(player.CursorItem);
            Assert.Null(player.Inventory[2]);

            SaveDataManager.SavePlayerData(player, new List<GroundItem> { new GroundItem { X = 5, Y = 7, Stack = new InventoryItem(Global.ReferenceItems[(int)Items.Wood], 4) } });
            var loaded = SaveDataManager.LoadPlayerData();

            Assert.Null(loaded.Inventory[2]);
            Assert.Null(loaded.ActionBar[4]);
            Assert.Equal("Stone Brick", loaded.Inventory[5].Item.Name);
            Assert.Equal("Tree Seed", loaded.ActionBar[9].Item.Name);
            Assert.Equal(3, loaded.ActionBar[9].Quantity);
            var onGround = Assert.Single(loaded.GroundItems);
            Assert.Equal((5f, 7f, "Wood", 4), (onGround.X, onGround.Y, onGround.Stack.Item.Name, onGround.Stack.Quantity));
        }
    }
}
