using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class BucketTests
    {
        private const int Full = WaterManager.Full;
        private const int Floor = 25;

        /// <summary>A map with a stone floor and walls around columns 5 to 4 + width.</summary>
        private static Map.Map CreatePit(int width)
        {
            var map = TestHelper.CreateTestMap();
            for (int x = 0; x < Global.MapWidth; x++) Put(map, x, Floor, TileType.Stone);
            for (int y = Floor - 5; y < Floor; y++)
            {
                Put(map, 4, y, TileType.Stone);
                Put(map, 5 + width, y, TileType.Stone);
            }
            return map;
        }

        private static void Put(Map.Map map, int x, int y, TileType type) => map.SetTile(map.GetTileAt(x, y), (int)type);

        private static int GetTotal(Map.Map map) => map.Chunks.Sum(chunk => chunk.Tiles.Sum(tile => tile.Water));

        private static void Settle(Map.Map map)
        {
            for (int i = 0; i < 20000 && map.water.AwakeCount > 0; i++) map.water.Step();
            Assert.Equal(0, map.water.AwakeCount);
        }

        [Theory]
        [InlineData(TileType.Water, LiquidType.Water)]
        [InlineData(TileType.Lava, LiquidType.Lava)]
        public void Bucket_MovesALiquidToAnotherPlace(TileType type, LiquidType expected)
        {
            var map = CreatePit(6);
            for (int x = 5; x <= 10; x++) Put(map, x, Floor - 1, type);

            Assert.True(map.water.TryFillBucket(map.GetTileAt(7, Floor - 1), out var liquid));
            Assert.Equal(expected, liquid);
            Assert.Equal(5 * Full, GetTotal(map));

            Assert.True(map.water.TryEmptyBucket(map.GetTileAt(20, Floor - 1), liquid));
            Assert.Equal(6 * Full, GetTotal(map));
            Assert.Equal((Full, type == TileType.Lava), (map.GetTileAt(20, Floor - 1).Water, map.GetTileAt(20, Floor - 1).IsLava));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(4)]
        public void PouredLiquid_CanBeCollectedAgain(int width)
        {
            var map = CreatePit(width);
            Assert.True(map.water.TryEmptyBucket(map.GetTileAt(5, Floor - 4), LiquidType.Water));
            Settle(map);

            Assert.True(map.water.TryFillBucket(map.GetTileAt(5, Floor - 1), out _));
            Assert.Equal(0, GetTotal(map));
        }

        [Fact]
        public void Fill_ChangesNothing_WhenThereIsNotEnough()
        {
            var map = CreatePit(3);
            map.water.SetWater(map.GetTileAt(5, Floor - 1), Full / 2);
            // On the other side of the wall
            Put(map, 3, Floor - 1, TileType.Water);

            Assert.False(map.water.TryFillBucket(map.GetTileAt(5, Floor - 1), out _));
            Assert.False(map.water.TryFillBucket(map.GetTileAt(6, Floor - 1), out _));
            Assert.Equal(Full + Full / 2, GetTotal(map));
        }

        [Fact]
        public void Empty_IntoAPartlyFullTile_LosesNothing()
        {
            var map = CreatePit(1);
            map.water.SetWater(map.GetTileAt(5, Floor - 1), Full / 2);

            Assert.True(map.water.TryEmptyBucket(map.GetTileAt(5, Floor - 1), LiquidType.Water));

            Assert.Equal(Full + Full / 2, GetTotal(map));
        }

        [Fact]
        public void Empty_NeedsRoomAndTheSameLiquid()
        {
            var map = CreatePit(1);
            Put(map, 5, Floor - 1, TileType.Lava);
            Assert.False(map.water.TryEmptyBucket(map.GetTileAt(5, Floor - 1), LiquidType.Water)); // another liquid
            Assert.False(map.water.TryEmptyBucket(map.GetTileAt(4, Floor - 1), LiquidType.Water)); // a wall

            Put(map, 5, Floor - 2, TileType.Stone);
            Assert.False(map.water.TryEmptyBucket(map.GetTileAt(5, Floor - 1), LiquidType.Lava)); // full and closed
            Assert.Equal(Full, GetTotal(map));
        }

        [Fact]
        public void WaterPouredOverLava_TurnsItToStone()
        {
            var map = CreatePit(1);
            Put(map, 5, Floor - 1, TileType.Lava);

            Assert.True(map.water.TryEmptyBucket(map.GetTileAt(5, Floor - 2), LiquidType.Water));
            Settle(map);

            Assert.Equal((int)TileType.Stone, map.GetTileAt(5, Floor - 1).TileId);
            Assert.Equal(Full, map.GetTileAt(5, Floor - 2).Water);
        }

        [Fact]
        public void EveryLiquid_HasOneBucket()
        {
            TestHelper.Initialize();
            var buckets = Global.ReferenceItems.Where(i => i.ToolAction == ToolAction.Bucket);

            Assert.Equal(Enum.GetValues<LiquidType>(), buckets.Select(i => i.BucketLiquid).Order());
            Assert.Equal(new[] { (int)Items.IronBucket, (int)Items.WaterBucket, (int)Items.LavaBucket }, buckets.Select(i => i.Id));
        }

        [Fact]
        public void ReplaceItemInSlot_KeepsTheSlot()
        {
            TestHelper.Initialize();
            var player = new Player();
            player.ActionBar[3] = new InventoryItem(Global.ReferenceItems[(int)Items.IronBucket], 1);

            Assert.True(player.ReplaceItemInSlot(3, Global.ReferenceItems[(int)Items.WaterBucket]));

            Assert.Equal(((int)Items.WaterBucket, 1), (player.ActionBar[3].ItemId, player.ActionBar[3].Quantity));
            Assert.Single(player.ActionBar.Values, slot => slot != null);
        }

        [Fact]
        public void ReplaceItemInSlot_WithSeveral_ReplacesOnlyOne()
        {
            TestHelper.Initialize();
            var player = new Player();
            player.ActionBar[0] = new InventoryItem(Global.ReferenceItems[(int)Items.IronBucket], 2);

            Assert.True(player.ReplaceItemInSlot(0, Global.ReferenceItems[(int)Items.WaterBucket]));

            Assert.Equal(((int)Items.IronBucket, 1), (player.ActionBar[0].ItemId, player.ActionBar[0].Quantity));
            Assert.Equal((int)Items.WaterBucket, player.ActionBar[1].ItemId);
        }
    }
}
