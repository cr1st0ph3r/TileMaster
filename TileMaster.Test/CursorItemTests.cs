using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using Xunit;

namespace TileMaster.Test
{
    public class CursorItemTests
    {
        private readonly Player _player;

        public CursorItemTests()
        {
            TestHelper.Initialize();
            _player = new Player();
            _player.ActionBar[2] = new InventoryItem(Get(Items.Pickaxe), 1);
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        [Fact]
        public void ItemAtTheCursor_IsUsedInsteadOfTheSelectedOne()
        {
            Assert.Equal((int)Items.Pickaxe, _player.GetItemInSlot(_player.GetSlotInUse(2)).ItemId);
            Assert.Null(_player.GetItemInSlot(_player.GetSlotInUse(5)));

            _player.CursorItem = new InventoryItem(Get(Items.Dirt), 2);
            Assert.Same(_player.CursorItem, _player.GetItemInSlot(_player.GetSlotInUse(2)));
        }

        [Fact]
        public void UsingTheItemAtTheCursor_TakesItFromThere_UntilNoneIsLeft()
        {
            _player.CursorItem = new InventoryItem(Get(Items.Dirt), 2);

            Assert.Equal(1, _player.RemoveItemFromSlot(Player.CursorSlot, 1));
            Assert.Equal(1, _player.CursorItem.Quantity);
            Assert.Equal(0, _player.RemoveItemFromSlot(Player.CursorSlot, 1));

            Assert.Null(_player.CursorItem);
            Assert.Equal(1, _player.ActionBar[2].Quantity);
        }

        [Fact]
        public void BucketAtTheCursor_StaysThere()
        {
            _player.CursorItem = new InventoryItem(Get(Items.IronBucket), 1);

            Assert.True(_player.ReplaceItemInSlot(Player.CursorSlot, Get(Items.WaterBucket)));

            Assert.Equal(((int)Items.WaterBucket, 1), (_player.CursorItem.ItemId, _player.CursorItem.Quantity));
            Assert.Single(_player.ActionBar.Values, slot => slot != null);
        }
    }
}
