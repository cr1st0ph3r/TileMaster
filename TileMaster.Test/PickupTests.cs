using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class PickupTests
    {
        private const int FloorY = 20;
        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new Player();
        private readonly PickupManager _pickups = new PickupManager();
        private static Item Wood => Global.ReferenceItems[(int)Items.Wood];
        private static Item Stone => Global.ReferenceItems[(int)Items.Stone];

        public PickupTests()
        {
            for (int x = 0; x < _map.TilesWide; x++) SetStone(x, FloorY);
            _player.SetPosition(new Vector2(10 * Global.TileSize, 18 * Global.TileSize));
            for (int i = 0; i < Player.ActionBarSlots; i++) _player.ActionBar[i] = new InventoryItem(Stone, Stone.StackSize);
            for (int i = 0; i < Player.InventorySlots; i++) _player.Inventory[i] = new InventoryItem(Stone, Stone.StackSize);
        }

        private void SetStone(int x, int y)
        {
            var tile = _map.GetTileAt(x, y);
            _map.SetTile(tile.ChunkId, tile.GlobalId, (int)TileType.Stone);
        }

        private void Run(int frames = 300)
        {
            for (int i = 0; i < frames; i++) _pickups.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)), _map);
        }

        private void Spawn(int quantity) =>
            _pickups.Spawn(new Vector2(11.5f * Global.TileSize, 17.5f * Global.TileSize), Wood, quantity, _player);

        [Fact]
        public void WithoutRoom_ItemRestsOnTheFloor_UntilThereIsRoom()
        {
            Spawn(3);
            Run();

            var item = Assert.Single(_pickups.GetItems());
            Assert.Equal(3, item.Stack.Quantity);
            Assert.Equal(FloorY * Global.TileSize - 8, item.Y);

            _player.Inventory[39] = null!;
            Run();

            Assert.Empty(_pickups.GetItems());
            Assert.Equal((Wood.Id, 3), (_player.Inventory[39].ItemId, _player.Inventory[39].Quantity));
        }

        [Fact]
        public void WhatDoesNotFit_StaysOnTheGround()
        {
            _player.Inventory[5] = new InventoryItem(Wood, Wood.StackSize - 2);
            Spawn(5);
            Run();

            Assert.Equal(Wood.StackSize, _player.Inventory[5].Quantity);
            Assert.Equal(3, Assert.Single(_pickups.GetItems()).Stack.Quantity);
        }

        [Fact]
        public void PickedUp_IsRaisedOncePerItemThatIsPickedUp()
        {
            int count = 0;
            _pickups.PickedUp += (_, _, _) => count++;
            Spawn(3);
            Run();
            Assert.Equal(0, count); // no room

            _player.Inventory[0] = null!;
            Run();
            Assert.Equal(1, count);

            Spawn(1);
            Spawn(2);
            Run();
            Assert.Equal(3, count);
        }

        [Fact]
        public void ItemOnTheGround_WaitsForThePlayerToComeNear()
        {
            Spawn(1);
            Run();
            _player.SetPosition(new Vector2(30 * Global.TileSize, 15 * Global.TileSize));
            _player.Inventory[0] = null!;
            Run();
            Assert.Single(_pickups.GetItems());

            _player.SetPosition(new Vector2(12 * Global.TileSize, 18 * Global.TileSize));
            Run();
            Assert.Empty(_pickups.GetItems());
        }

        [Theory]
        [InlineData(1)]  // right after it was dropped, like by the explosion that killed the player
        [InlineData(10)] // inside the block on its way
        public void FlyingItem_DoesNotFollowAPlayerWhoRespawns(int frames)
        {
            _player.Inventory[0] = null!;
            SetStone(12, FloorY - 1);
            _pickups.Spawn(new Vector2(13.1f, FloorY - 0.5f) * Global.TileSize, Wood, 3, _player);
            _pickups.Spawn(new Vector2(13.1f, FloorY - 0.5f) * Global.TileSize, Orb.Heart, _player);
            Run(frames);
            Assert.Single(_pickups.GetItems());

            _pickups.DropFlying(_map);
            _player.Respawn(new Vector2(40, 5) * Global.TileSize);
            Run();

            var item = Assert.Single(_pickups.GetItems());
            Assert.InRange(item.X, 13 * Global.TileSize, 14 * Global.TileSize);
            Assert.Equal(FloorY * Global.TileSize - 8, item.Y);
            Assert.Single(_pickups.GetOrbs());

            // It is still there for who comes back
            _player.SetPosition(new Vector2(13, 18) * Global.TileSize);
            Run();
            Assert.Empty(_pickups.GetItems());
            Assert.Equal(3, _player.Inventory[0].Quantity);
        }

        [Fact]
        public void ItemInsideABlock_IsLeftAtThePlayer()
        {
            SetStone(11, 17);
            Spawn(1);
            Run();

            Assert.InRange(Assert.Single(_pickups.GetItems()).X, 10 * Global.TileSize, 12 * Global.TileSize);
        }

        [Theory]
        [InlineData(TileType.Lava, true)]
        [InlineData(TileType.Water, false)]
        public void ItemThatFallsIntoLava_IsDestroyed(TileType liquid, bool isDestroyed)
        {
            _map.SetTile(_map.GetTileAt(20, FloorY - 1), (int)liquid);
            _pickups.Spawn(new Vector2(20.5f, 15.5f) * Global.TileSize, Wood, 3, _player);
            Run(1);
            Assert.Single(_pickups.GetItems()); // not before it gets there
            Run();

            Assert.Equal(isDestroyed, _pickups.GetItems().Count == 0);
        }

        [Theory]
        [InlineData(WaterManager.MinDepth, false)]
        [InlineData(WaterManager.Full / 2, false)]
        [InlineData(WaterManager.Full / 2 + 10, false)] // not settled exactly at half
        [InlineData(WaterManager.Full * 5 / 8, true)]
        public void OnlyLavaOverHalfOfATile_DestroysItems(int amount, bool isDestroyed)
        {
            _map.water.SetWater(_map.GetTileAt(20, FloorY - 1), amount, lava: true);
            _pickups.Spawn(new Vector2(20.5f, 15.5f) * Global.TileSize, Wood, 3, _player);
            Run();

            Assert.Equal(isDestroyed, _pickups.GetItems().Count == 0);
        }

        [Fact]
        public void BucketOfLavaInAHoleOfTwoTiles_DoesNotDestroyItems()
        {
            SetStone(19, FloorY - 1);
            SetStone(22, FloorY - 1);
            _map.SetTile(_map.GetTileAt(20, FloorY - 1), (int)TileType.Lava);
            for (int i = 0; i < 20000 && _map.water.AwakeCount > 0; i++) _map.water.Step();
            Assert.True(_map.GetTileAt(21, FloorY - 1).IsLava);
            foreach (float x in new[] { 20.5f, 21.5f }) _pickups.Spawn(new Vector2(x, 15.5f) * Global.TileSize, Wood, 3, _player);
            Run();

            Assert.Equal(6, _pickups.GetItems().Sum(item => item.Stack.Quantity));
        }

        [Fact]
        public void ItemNextToLava_IsNotDestroyed()
        {
            _map.SetTile(_map.GetTileAt(20, FloorY - 1), (int)TileType.Lava);
            _pickups.Spawn(new Vector2(21.1f, 15.5f) * Global.TileSize, Wood, 3, _player);
            Run();

            Assert.Single(_pickups.GetItems());
        }

        [Fact]
        public void ItemThatFliesToThePlayer_IsNotDestroyedByLava()
        {
            _player.Inventory[0] = null!;
            _map.SetTile(_map.GetTileAt(11, FloorY - 1), (int)TileType.Lava);
            _pickups.Spawn(new Vector2(11.5f, FloorY - 0.5f) * Global.TileSize, Wood, 3, _player);
            Run();

            Assert.Empty(_pickups.GetItems());
            Assert.Equal(3, _player.Inventory[0].Quantity);
        }

        [Theory]
        [InlineData(12, true)]
        [InlineData(9, true)]
        [InlineData(13, false)] // exactly 2 tiles from its side
        [InlineData(8, false)]
        public void MinedItem_OnlyFliesToANearPlayer(int column, bool isPickedUp)
        {
            _player.Inventory[0] = null!;
            _player.SetPosition(new Vector2(10.5f, 18) * Global.TileSize);
            _pickups.Spawn(new Vector2(column, 18.5f) * Global.TileSize, Wood, 1, _player);
            Run();

            Assert.Equal(isPickedUp, _pickups.GetItems().Count == 0);
            if (isPickedUp) return;

            // It fell where it was mined
            var item = Assert.Single(_pickups.GetItems());
            Assert.Equal((column * Global.TileSize, FloorY * Global.TileSize - 8), (item.X, item.Y));
            _player.SetPosition(new Vector2(column, 18) * Global.TileSize);
            Run();
            Assert.Empty(_pickups.GetItems());
        }

        // The player starts at column 10 and is less than two tiles wide. The inventory is full in all of these
        private void SpawnOrb(Orb orb, float column = 11.5f) =>
            _pickups.Spawn(new Vector2(column, FloorY - 0.5f) * Global.TileSize, orb, _player);

        [Fact]
        public void Orbs_AreUsedAtOnce_WithoutRoomInTheInventory()
        {
            var used = new List<(Orb, int)>();
            _pickups.OrbUsed += (orb, amount) => used.Add((orb, amount));
            _player.TakeDamage(60, Vector2.Zero);
            _player.TrySpendMana(70);
            int health = _player.Health;

            SpawnOrb(Orb.Heart);
            Run();
            Assert.Equal((health + 20, Player.BaseMana - 70), (_player.Health, _player.Mana));

            SpawnOrb(Orb.ManaStar);
            Run();
            Assert.Equal((health + 20, Player.BaseMana - 50), (_player.Health, _player.Mana));
            Assert.Equal(new[] { (Orb.Heart, 20), (Orb.ManaStar, 20) }, used);
            Assert.Empty(_pickups.GetOrbs());
        }

        [Fact]
        public void Orbs_NeverGiveMoreThanWhatIsMissing()
        {
            _player.TrySpendMana(5);
            SpawnOrb(Orb.Heart);
            SpawnOrb(Orb.ManaStar);
            Run();

            Assert.Equal((_player.MaxHealth, _player.MaxMana), (_player.Health, _player.Mana));
            Assert.Empty(_pickups.GetOrbs());
        }

        [Fact]
        public void Orbs_ComeFromTwiceAsFarAsItems_AndWaitBeyondThat()
        {
            _player.Inventory[0] = null!;
            float right = (_player.GetPosition().X + _player.GetRectangle().Width) / Global.TileSize;

            SpawnOrb(Orb.Heart, right + 4f);
            _pickups.Spawn(new Vector2(right + 4f, FloorY - 0.5f) * Global.TileSize, Wood, 1, _player);
            Run();
            Assert.Empty(_pickups.GetOrbs());
            Assert.Single(_pickups.GetItems());

            SpawnOrb(Orb.Heart, right + 5f);
            Run();
            Assert.Single(_pickups.GetOrbs());
        }

        [Fact]
        public void Orbs_AreNotSaved()
        {
            SpawnOrb(Orb.Heart, 20f);

            Assert.Single(_pickups.GetOrbs());
            Assert.Empty(_pickups.GetItems());
        }
    }
}
