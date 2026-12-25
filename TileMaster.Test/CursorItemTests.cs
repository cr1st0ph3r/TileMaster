using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using Xunit;

namespace TileMaster.Test
{
    public class CursorItemTests : IDisposable
    {
        private readonly Player _player;

        public CursorItemTests()
        {
            TestHelper.Initialize();
            Global.HeldItem = null;
            _player = new Player();
            _player.ActionBar[2] = new InventoryItem(Get(Items.Pickaxe), 1);
        }

        public void Dispose() => Global.HeldItem = null;

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        [Fact]
        public void ItemAtTheCursor_IsUsedInsteadOfTheSelectedOne()
        {
            Assert.Equal((int)Items.Pickaxe, _player.GetItemInSlot(Player.GetSlotInUse(2)).ItemId);
            Assert.Null(_player.GetItemInSlot(Player.GetSlotInUse(5)));

            Global.HeldItem = new InventoryItem(Get(Items.Dirt), 2);
            Assert.Same(Global.HeldItem, _player.GetItemInSlot(Player.GetSlotInUse(2)));
        }

        [Fact]
        public void UsingTheItemAtTheCursor_TakesItFromThere_UntilNoneIsLeft()
        {
            Global.HeldItem = new InventoryItem(Get(Items.Dirt), 2);

            Assert.Equal(1, _player.RemoveItemFromSlot(Player.CursorSlot, 1));
            Assert.Equal(1, Global.HeldItem.Quantity);
            Assert.Equal(0, _player.RemoveItemFromSlot(Player.CursorSlot, 1));

            Assert.Null(Global.HeldItem);
            Assert.Equal(1, _player.ActionBar[2].Quantity);
        }

        [Fact]
        public void BucketAtTheCursor_StaysThere()
        {
            Global.HeldItem = new InventoryItem(Get(Items.IronBucket), 1);

            Assert.True(_player.ReplaceItemInSlot(Player.CursorSlot, Get(Items.WaterBucket)));

            Assert.Equal(((int)Items.WaterBucket, 1), (Global.HeldItem.ItemId, Global.HeldItem.Quantity));
            Assert.Single(_player.ActionBar.Values, slot => slot != null);
        }
    }
}
