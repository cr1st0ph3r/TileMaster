using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>What the player does with the mouse. The floor is at row 20 and the player stands on it, around column 20.</summary>
    public class PlayerActionsTests
    {
        private const int Floor = 20;

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new Player();
        private readonly MobManager _mobs;
        private readonly ProjectileManager _projectiles;
        private readonly PlayerActions _actions;
        private readonly List<string> _messages = new();

        public PlayerActionsTests()
        {
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _projectiles = new ProjectileManager(_map, _player, _mobs.Mobs);
            _actions = new PlayerActions(_map, _player, _projectiles, new BombManager(_map, _player, _mobs.Mobs));
            _map.Notified += (message, _, _) => _messages.Add(message);
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, Floor), (int)TileType.Stone);
            _player.Teleport(new Vector2(20, Floor - 3) * Global.TileSize);
            _player.UpdateGridPosition(_map);
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private MapCursor At(int x, int y) => new MapCursor(_map, new Vector2(x + 0.5f, y + 0.5f) * Global.TileSize);

        private void Select(Items item, int quantity = 1) => _player.ActionBar[0] = new InventoryItem(Get(item), quantity);

        private bool Use(int x, int y, bool onBackground = false, bool isClick = true)
        {
            _player.UseCooldown = 0;
            return _actions.UseItem(At(x, y), 0, onBackground, isClick);
        }

        private int CountOnGround(Item item) => _map.pickups.GetItems().Where(i => i.Stack.ItemId == item.Id).Sum(i => i.Stack.Quantity);

        [Theory]
        [InlineData(0, 0)]
        [InlineData(33, 5)]
        [InlineData(5, 33)]
        [InlineData(63, 63)]
        public void Cursor_FindsTheTile(int x, int y)
        {
            var tile = _map.GetTileAt(x, y);
            var cursor = At(x, y);

            Assert.Equal((x, y, tile.GlobalId, tile.ChunkId), (cursor.GridX, cursor.GridY, cursor.TileId, cursor.ChunkId));
            Assert.Equal(cursor.Position, cursor.TileCenter);
        }

        [Fact]
        public void Block_IsPlacedAndUsedUp()
        {
            Select(Items.Stone, 2);

            Assert.False(Use(23, Floor - 1));

            Assert.Equal((int)TileType.Stone, _map.GetTileAt(23, Floor - 1).TileId);
            Assert.Equal(1, _player.ActionBar[0].Quantity);
            Assert.True(_player.UseCooldown > 0);
        }

        [Fact]
        public void Block_ThatDoesNotFit_IsKept()
        {
            Select(Items.Stone, 2);

            Use(23, Floor);

            Assert.Equal(2, _player.ActionBar[0].Quantity);
        }

        /// <summary>Like the game does when a world is loaded.</summary>
        private void WatchForBodies(params Rectangle[] bodies) => _map.falling.IsAreaInUse = area => bodies.Any(area.Intersects);

        [Fact]
        public void SolidBlock_IsNotPlacedOnSomeone()
        {
            WatchForBodies(new Rectangle(22 * Global.TileSize + 10, (Floor - 2) * Global.TileSize, 18, 2 * Global.TileSize));
            Select(Items.Stone, 5);
            _map.SetTile(_map.GetTileAt(24, Floor - 2), (int)TileType.Stone); // to hold the second one

            // The body covers part of both columns
            Use(22, Floor - 1);
            Use(23, Floor - 2);

            Assert.Equal((int)TileType.Air, _map.GetTileAt(22, Floor - 1).TileId);
            Assert.Equal((int)TileType.Air, _map.GetTileAt(23, Floor - 2).TileId);
            Assert.Equal(5, _player.ActionBar[0].Quantity);
            Assert.Contains("Someone is in the way.", _messages);
        }

        [Fact]
        public void SolidBlock_CanTouchSomeone()
        {
            WatchForBodies(new Rectangle(22 * Global.TileSize, (Floor - 2) * Global.TileSize, Global.TileSize, 2 * Global.TileSize));
            Select(Items.Stone, 6);

            Use(23, Floor - 1);
            for (int y = Floor - 1; y >= Floor - 3; y--) Use(21, y);
            Use(22, Floor - 3);

            Assert.Equal(1, _player.ActionBar[0].Quantity);
            Assert.DoesNotContain("Someone is in the way.", _messages);
        }

        [Fact]
        public void Hammer_LeavesTheSlopeSomeoneIsIn()
        {
            var tile = _map.GetTileAt(22, Floor);
            Select(Items.Hammer);
            // Standing on the full block is not in the way
            WatchForBodies(new Rectangle(22 * Global.TileSize, (Floor - 2) * Global.TileSize, Global.TileSize, 2 * Global.TileSize));
            Use(22, Floor);
            Assert.True(tile.IsSlope);
            Assert.DoesNotContain("Someone is in the way.", _messages);

            WatchForBodies(new Rectangle(22 * Global.TileSize, (Floor - 2) * Global.TileSize, 8, 2 * Global.TileSize + 8));
            for (int i = 0; i < 4; i++) Use(22, Floor);
            Assert.True(tile.IsSlope);
            Assert.Equal(0, tile.SlopeRotation);
            Assert.Contains("Someone is in the way.", _messages);

            WatchForBodies();
            for (int i = 0; i < 4; i++) Use(22, Floor);
            Assert.False(tile.IsSlope);
        }

        [Fact]
        public void OtherBlocks_CanBePlacedOnSomeone()
        {
            WatchForBodies(new Rectangle(22 * Global.TileSize, (Floor - 2) * Global.TileSize, Global.TileSize, 2 * Global.TileSize));

            Select(Items.WoodenPlatform, 2);
            Use(22, Floor - 1);
            Assert.Equal((int)TileType.WoodenPlatform, _map.GetTileAt(22, Floor - 1).TileId);

            Select(Items.Stone, 2);
            Use(22, Floor - 2, onBackground: true);
            Assert.Equal((int)TileType.Stone, _map.GetBackgroundTileAt(22, Floor - 2).TileId);
        }

        private const string MidAir = "Blocks can't be placed in mid-air.";

        [Theory]
        [InlineData(Items.Stone, false)]
        [InlineData(Items.Stone, true)]
        [InlineData(Items.WoodenPlatform, false)]
        public void Block_IsNotPlacedInMidAir(Items item, bool onBackground)
        {
            _map.SetTile(_map.GetTileAt(22, Floor - 4), (int)TileType.Stone); // only touches it at a corner
            Select(item, 2);

            Use(23, Floor - 3, onBackground);

            Assert.Equal((int)TileType.Air, _map.GetTileAt(23, Floor - 3).TileId);
            Assert.Equal((int)TileType.Air, _map.GetBackgroundTileAt(23, Floor - 3).TileId);
            Assert.Equal(2, _player.ActionBar[0].Quantity);
            Assert.Contains(MidAir, _messages);
        }

        [Theory]
        [InlineData(0, 1, TileType.Stone)]
        [InlineData(0, -1, TileType.Stone)]
        [InlineData(1, 0, TileType.Stone)]
        [InlineData(-1, 0, TileType.Stone)]
        [InlineData(-1, 0, TileType.WoodenPlatform)]
        [InlineData(1, 0, TileType.TreeTrunk)]
        public void Block_IsHeldFromAnySide(int x, int y, TileType holder)
        {
            foreach (bool onBackground in new[] { true, false })
            {
                _map.SetBackgroundTile(_map.GetBackgroundTileAt(23, Floor - 3), (int)TileType.Air);
                _map.SetTile(_map.GetTileAt(23 + x, Floor - 3 + y), (int)holder);
                Select(Items.Stone, 2);

                Use(23, Floor - 3, onBackground);

                Assert.Equal(1, _player.ActionBar[0].Quantity);
            }
        }

        [Fact]
        public void Background_HoldsBlocks_InFrontAndNextToIt()
        {
            _map.SetBackgroundTile(_map.GetBackgroundTileAt(23, Floor - 3), (int)TileType.Stone);
            Select(Items.Stone, 5);

            Use(24, Floor - 3); // in front, a wall at the side is not enough
            Assert.Equal(5, _player.ActionBar[0].Quantity);
            Use(24, Floor - 3, onBackground: true);
            Use(23, Floor - 3);

            Assert.Equal((int)TileType.Stone, _map.GetBackgroundTileAt(24, Floor - 3).TileId);
            Assert.Equal((int)TileType.Stone, _map.GetTileAt(23, Floor - 3).TileId);
        }

        [Fact]
        public void Wall_CanBeContinuedWithoutItsBottom()
        {
            Select(Items.Stone, 5);
            Use(23, Floor - 1);
            Use(23, Floor - 2);
            _map.SetTileAsAir(_map.GetTileAt(23, Floor - 1));

            Use(23, Floor - 3);

            Assert.Equal((int)TileType.Stone, _map.GetTileAt(23, Floor - 2).TileId);
            Assert.Equal((int)TileType.Stone, _map.GetTileAt(23, Floor - 3).TileId);
        }

        [Fact]
        public void Nothing_IsUsedDuringTheCooldown()
        {
            Select(Items.Stone, 2);
            _player.UseCooldown = 1;

            Assert.False(_actions.UseItem(At(23, Floor - 1), 0, false, true));

            Assert.Equal(2, _player.ActionBar[0].Quantity);
            Assert.Equal((int)TileType.Air, _map.GetTileAt(23, Floor - 1).TileId);
        }

        [Fact]
        public void LastItemAtTheCursor_AsksToReleaseTheButton()
        {
            Select(Items.Pickaxe);
            _player.CursorItem = new InventoryItem(Get(Items.Stone), 2);

            Assert.False(Use(23, Floor - 1));
            Assert.True(Use(24, Floor - 1));

            Assert.Null(_player.CursorItem);
            Assert.Equal((int)TileType.Stone, _map.GetTileAt(24, Floor - 1).TileId);
        }

        [Fact]
        public void BackgroundMode_PlacesTheBlockBehind()
        {
            Select(Items.Stone, 2);

            Use(23, Floor - 1, onBackground: true);

            Assert.Equal((int)TileType.Air, _map.GetTileAt(23, Floor - 1).TileId);
            Assert.Equal(1, _player.ActionBar[0].Quantity);
            // The hammer takes it out again, and it drops
            _player.ActionBar[0] = new InventoryItem(Global.ReferenceItems.First(i => i.ToolAction == ToolAction.TransformBlock), 1);
            Use(23, Floor - 1, onBackground: true);
            Assert.Equal(1, CountOnGround(Get(Items.Stone)));
            Assert.Equal(PlayerActions.BackgroundHammerTime, _player.UseCooldown);
        }

        [Fact]
        public void Bucket_IsFilledAndEmptied_OncePerClick()
        {
            var water = _map.GetTileAt(23, Floor - 1);
            _map.water.SetWater(water, WaterManager.Full);
            Select(Items.IronBucket);

            Use(23, Floor - 1, isClick: false);
            Assert.Equal((int)Items.IronBucket, _player.ActionBar[0].ItemId);

            Use(23, Floor - 1);
            Assert.Equal(((int)Items.WaterBucket, 0), (_player.ActionBar[0].ItemId, water.Water));

            Use(23, Floor - 1);
            Assert.Equal(((int)Items.IronBucket, WaterManager.Full), (_player.ActionBar[0].ItemId, water.Water));
        }

        [Fact]
        public void FilledBucket_WithoutRoomForIt_FallsToTheGround()
        {
            var pickaxe = Get(Items.Pickaxe);
            for (int i = 0; i < Player.ActionBarSlots; i++) _player.ActionBar[i] = new InventoryItem(pickaxe, pickaxe.StackSize);
            for (int i = 0; i < Player.InventorySlots; i++) _player.Inventory[i] = new InventoryItem(pickaxe, pickaxe.StackSize);
            Select(Items.IronBucket, 2);
            _map.water.SetWater(_map.GetTileAt(23, Floor - 1), WaterManager.Full);

            Use(23, Floor - 1);

            Assert.Equal(((int)Items.IronBucket, 1), (_player.ActionBar[0].ItemId, _player.ActionBar[0].Quantity));
            Assert.Equal(1, CountOnGround(Get(Items.WaterBucket)));
        }

        [Fact]
        public void Bucket_OutOfReach_ChangesNothing()
        {
            _map.water.SetWater(_map.GetTileAt(60, Floor - 1), WaterManager.Full);
            Select(Items.IronBucket);

            Use(60, Floor - 1);

            Assert.Equal((int)Items.IronBucket, _player.ActionBar[0].ItemId);
            Assert.Equal("You are too far away!", Assert.Single(_messages));
        }

        [Theory]
        [InlineData(Items.Stone, false)]
        [InlineData(Items.Stone, true)]
        [InlineData(Items.Chest, false)]
        public void Placing_OnlyWorksInReach(Items item, bool onBackground)
        {
            int y = Floor - 2;
            int x = 20;
            while (_player.CanReach(new Point(x + 1, y))) x++;
            _map.SetTile(_map.GetTileAt(x, y - 1), (int)TileType.Stone); // to hold the block
            Select(item, 2);

            Use(x + 1, y, onBackground);
            Assert.Equal(2, _player.ActionBar[0].Quantity);
            Assert.Equal("You are too far away!", Assert.Single(_messages));

            Use(x, y, onBackground);
            Assert.Equal(1, _player.ActionBar[0].Quantity);
            Assert.Single(_messages);
        }

        [Theory]
        [InlineData(ToolAction.MineBlock, false)]
        [InlineData(ToolAction.TransformBlock, false)]
        [InlineData(ToolAction.TransformBlock, true)]
        public void Tool_OutOfReach_ChangesNothing(ToolAction action, bool onBackground)
        {
            var front = _map.GetTileAt(30, Floor);
            var behind = _map.GetTileAt(30, Floor - 1);
            Assert.True(_map.PlaceBackgroundTile(behind.GlobalId, (int)TileType.Stone));
            _player.ActionBar[0] = new InventoryItem(Global.ReferenceItems.First(i => i.ToolAction == action), 1);

            for (int blows = 0; blows < 20; blows++) Use(30, onBackground ? Floor - 1 : Floor, onBackground);

            Assert.Equal((int)TileType.Stone, front.TileId);
            Assert.Empty(_map.pickups.GetItems());
            Assert.All(_messages, message => Assert.Equal("You are too far away!", message));
            Assert.Equal(20, _messages.Count);
        }

        [Fact]
        public void Pickaxe_DropsWhatItMines()
        {
            Select(Items.Pickaxe);

            for (int blows = 0; blows < 100 && _map.GetTileAt(23, Floor).TileId != (int)TileType.Air; blows++) Use(23, Floor);

            Assert.Equal((int)TileType.Air, _map.GetTileAt(23, Floor).TileId);
            Assert.Equal(1, CountOnGround(Get(Items.Stone)));
        }

        [Fact]
        public void Bow_ShootsTowardsTheCursor_AndUsesAnArrow()
        {
            var bow = Global.ReferenceItems.First(i => i.ToolAction == ToolAction.RangedWeapon && i.RequiresAmmo);
            var arrow = Global.ReferenceItems.First(i => i.IsAmmo && i.AmmoType == bow.RequiredAmmoType);
            _player.ActionBar[0] = new InventoryItem(bow, 1);
            _player.Inventory[0] = new InventoryItem(arrow, 2);

            Use(5, Floor - 2);

            var projectile = Assert.Single(_projectiles.Projectiles);
            Assert.True(projectile.velocity.X < 0);
            Assert.Equal(bow.WeaponDamage + arrow.WeaponDamage, projectile.Damage);
            Assert.Equal(1, _player.Inventory[0].Quantity);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Shooting_RedrawsTheSlotOfTheArrows(bool inActionBar)
        {
            var bow = Global.ReferenceItems.First(i => i.ToolAction == ToolAction.RangedWeapon && i.RequiresAmmo);
            var arrow = Global.ReferenceItems.First(i => i.IsAmmo && i.AmmoType == bow.RequiredAmmoType);
            var slots = inActionBar ? _player.ActionBar : _player.Inventory;
            _player.ActionBar[0] = new InventoryItem(bow, 1);
            slots[4] = new InventoryItem(arrow, 2);
            // What the slot has when it is redrawn
            var redrawn = new List<(int Slot, bool InActionBar, int Quantity)>();
            _player.OnInventoryChanged += (slot, isActionBar) => redrawn.Add((slot, isActionBar, slots[slot]?.Quantity ?? 0));

            Use(5, Floor - 2);
            Use(5, Floor - 2);

            Assert.Equal(new[] { (4, inActionBar, 1), (4, inActionBar, 0) }, redrawn);
        }

        [Fact]
        public void Bow_WithoutArrows_SaysSo()
        {
            _player.ActionBar[0] = new InventoryItem(Global.ReferenceItems.First(i => i.ToolAction == ToolAction.RangedWeapon && i.RequiresAmmo), 1);

            Use(5, Floor - 2);

            Assert.Empty(_projectiles.Projectiles);
            Assert.Equal("No ammunition!", Assert.Single(_messages));
        }

        [Fact]
        public void IceBow_ShootsWithoutArrows_AndLeavesThoseOfThePlayer()
        {
            var bow = Global.ReferenceItems.Single(i => i.Id == (int)Items.IceBow);
            var wooden = Global.ReferenceItems.Single(i => i.Id == (int)Items.WoodenBow);
            _player.ActionBar[0] = new InventoryItem(bow, 1);
            _player.Inventory[0] = new InventoryItem(Global.ReferenceItems.Single(i => i.Id == (int)Items.WoodenArrow), 2);

            Use(5, Floor - 2);

            var arrow = Assert.Single(_projectiles.Projectiles);
            Assert.Equal(1.5 * wooden.WeaponDamage, arrow.Damage);
            Assert.Equal((float)bow.WeaponKnockback, arrow.Knockback);
            Assert.Equal(2, _player.Inventory[0].Quantity);
            Assert.Equal(1, _player.ActionBar[0].Quantity);
            Assert.Empty(_messages);

            // It breaks on the wall: if it stayed there, the player could pick up another bow
            for (int i = 0; i < 300; i++) _projectiles.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)));
            Assert.Empty(_projectiles.Projectiles);
            Assert.Equal(0, CountOnGround(bow));
        }

        [Fact]
        public void Projectile_ThatHits_IsRemoved()
        {
            var bow = Global.ReferenceItems.First(i => i.ToolAction == ToolAction.RangedWeapon && i.RequiresAmmo);
            var mob = _mobs.Spawn(DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.Zombie], new Vector2(26, Floor - 3) * Global.TileSize);
            int health = mob.Health;
            _projectiles.Shoot(bow, Global.ReferenceItems.First(i => i.IsAmmo), mob.GetRectangle().Center.ToVector2());

            for (int i = 0; i < 60 && _projectiles.Projectiles.Count > 0; i++) _projectiles.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)));

            Assert.Empty(_projectiles.Projectiles);
            Assert.True(mob.Health < health);
        }

        [Fact]
        public void Chest_OpensFromAnyOfItsTiles_WhenInReach()
        {
            Select(Items.Chest);
            Use(23, Floor - 2);
            var parts = _map.Chunks.SelectMany(c => c.Tiles).Where(t => t.PlacedItem != null || t.MultiTileOffset != Point.Zero).ToList();
            Assert.Equal(4, parts.Count);

            foreach (var part in parts)
            {
                var opened = _actions.Interact(At(part.X, part.Y));
                Assert.NotNull(_map.containers.GetContainer(opened.ContainerId.Value));
            }

            _player.Teleport(new Vector2(55, Floor - 3) * Global.TileSize);
            _player.UpdateGridPosition(_map);
            Assert.Null(_actions.Interact(At(parts[0].X, parts[0].Y)));
            Assert.Equal("You are too far away!", Assert.Single(_messages));
        }

        [Fact]
        public void Door_OpensAndHasNoWindow()
        {
            var door = Global.ReferenceItems.First(i => i.IsDoor);
            _player.ActionBar[0] = new InventoryItem(door, 1);
            Use(23, Floor - 1);
            var master = _map.Chunks.SelectMany(c => c.Tiles).First(t => t.PlacedItem != null);
            bool wasClosed = master.IsOccupied;

            Assert.Null(_actions.Interact(At(23, Floor - 1)));

            Assert.NotEqual(wasClosed, master.IsOccupied);
            Assert.Empty(_messages);
        }

        [Fact]
        public void Interact_WithNothing_DoesNothing()
        {
            Assert.Null(_actions.Interact(At(23, Floor)));
            Assert.Null(_actions.Interact(At(23, Floor - 1)));
            Assert.Empty(_messages);
        }

        [Fact]
        public void CursorItem_GoesBackToTheInventory_AndTheRestToTheGround()
        {
            var stone = Get(Items.Stone);
            var pickaxe = Get(Items.Pickaxe);
            for (int i = 0; i < Player.ActionBarSlots; i++) _player.ActionBar[i] = new InventoryItem(pickaxe, pickaxe.StackSize);
            for (int i = 0; i < Player.InventorySlots; i++) _player.Inventory[i] = new InventoryItem(pickaxe, pickaxe.StackSize);
            _player.Inventory[3] = new InventoryItem(stone, stone.StackSize - 2);
            _player.CursorItem = new InventoryItem(stone, 5);

            _actions.ReturnCursorItem();
            _actions.ReturnCursorItem(); // nothing left to return

            Assert.Null(_player.CursorItem);
            Assert.Equal(stone.StackSize, _player.Inventory[3].Quantity);
            Assert.Equal(3, CountOnGround(stone));
        }
    }
}
