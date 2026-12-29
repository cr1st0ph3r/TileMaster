using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The mode of the Alt key. The player is in a hole of its size: columns 20 and 21, rows 17 to 19, with stone all around.</summary>
    public class BlockSelectionTests
    {
        private const int Left = 20, Right = 21, Top = 17, Feet = 19;

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new TestPlayer();
        private readonly PlayerActions _actions;

        private class TestPlayer : Player
        {
            // Otherwise it has none without a texture
            protected override bool HasHitbox => true;
        }

        public BlockSelectionTests()
        {
            var mobs = new MobManager(_map, _player, null, new Random(1));
            _actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, mobs.Mobs), new BombManager(_map, _player, mobs.Mobs));
            _actions.ToggleAutoSelect();
            Fill(TileType.Stone, 0, 0, _map.TilesWide - 1, _map.TilesHigh - 1);
            Fill(TileType.Air, Left, Top, Right, Feet);
            _player.Teleport(new Vector2(Left * Global.TileSize + 5, (Feet + 1) * Global.TileSize - 42));
            Select(Items.CopperPickaxe);
        }

        private void Fill(TileType type, int left, int top, int right, int bottom)
        {
            for (int y = top; y <= bottom; y++)
                for (int x = left; x <= right; x++) _map.SetTile(_map.GetTileAt(x, y), (int)type);
        }

        private void Select(Items item) => _player.ActionBar[0] = new InventoryItem(Global.ReferenceItems[(int)item], 1);

        private MapCursor At(int x, int y) => new MapCursor(_map, new Vector2(x + 0.5f, y + 0.5f) * Global.TileSize);

        private Point? Find(int x, int y) => _actions.GetAutoSelected(At(x, y), 0)?.Grid;

        private void Use(int x, int y)
        {
            _player.UseCooldown = 0;
            _actions.UseItem(At(x, y), 0, false, true);
        }

        private bool IsAir(int x, int y) => _map.GetTileAt(x, y).TileId == (int)TileType.Air;

        [Theory]
        [InlineData(2, 18, Left - 1, 18)]
        [InlineData(50, 18, Right + 1, 18)]
        [InlineData(20, 1, Left, Top - 1)]
        [InlineData(21, 50, Right, Feet + 1)]
        // In the corners, by the side it is further away from
        [InlineData(2, 10, Left - 1, Top)]
        [InlineData(50, 30, Right + 1, Feet)]
        [InlineData(15, 1, Left, Top - 1)]
        [InlineData(28, 50, Right, Feet + 1)]
        public void Cursor_OnlyTellsTheDirection(int cursorX, int cursorY, int x, int y)
        {
            Assert.Equal(new Point(x, y), Find(cursorX, cursorY));
        }

        [Fact]
        public void Mining_OpensATunnel_AsHighAsThePlayer_UpToTheReach()
        {
            for (int i = 0; i < 100; i++) Use(50, 18);

            Assert.True(IsAir(Right + 3, 18));
            for (int x = Right + 1; x <= Right + 3; x++)
            {
                Assert.True(IsAir(x, Top) && IsAir(x, 18) && IsAir(x, Feet), $"column {x}");
                Assert.False(IsAir(x, Top - 1) || IsAir(x, Feet + 1), $"column {x}");
            }
            Assert.False(IsAir(Right + 6, 18));
            Assert.Null(Find(50, 18));
        }

        [Fact]
        public void Mining_OpensAShaft_AsWideAsThePlayer()
        {
            for (int i = 0; i < 100; i++) Use(20, 50);

            Assert.True(IsAir(Left, Feet + 1) && IsAir(Right, Feet + 1));
            Assert.False(IsAir(Left - 1, Feet + 1) || IsAir(Right + 1, Feet + 1));
        }

        [Fact]
        public void SlopeInTheWay_IsSelected()
        {
            var slope = _map.GetTileAt(Right + 1, Top);
            Fill(TileType.Air, Right + 1, Top, Right + 1, Feet);
            _map.SetTile(slope, (int)TileType.Stone);
            _map.PerformActionOnTile(slope.ChunkId, slope.GlobalId, ToolAction.TransformBlock);

            Assert.True(_map.GetTileAt(Right + 1, Top).IsSlope);
            Assert.Equal(new Point(Right + 1, Top), Find(50, 18));
        }

        [Fact]
        public void WhatIsNotInTheWay_OrTooHard_IsSkipped()
        {
            Fill(TileType.TreeTrunk, Right + 1, Top, Right + 1, Feet);
            Fill(TileType.VoidOre, Right + 2, Top, Right + 2, Feet);

            Assert.Equal(new Point(Right + 3, 18), Find(50, 18));
        }

        [Fact]
        public void NothingInTheWay_UsesTheTileUnderTheCursor()
        {
            Fill(TileType.Air, Right + 1, 0, _map.TilesWide - 1, _map.TilesHigh - 1);
            Fill(TileType.TreeLeaf, Right + 2, Top, Right + 2, Top);

            Assert.Null(Find(Right + 2, Top));
            Use(Right + 2, Top);

            Assert.True(IsAir(Right + 2, Top));
        }

        [Fact]
        public void OtherItems_AndTheModeOff_UseTheCursor()
        {
            Select(Items.Hammer);
            Assert.Null(Find(50, 18));
            Select(Items.Stone);
            Assert.Null(Find(50, 18));

            Select(Items.CopperPickaxe);
            Assert.NotNull(Find(50, 18));
            _actions.ToggleAutoSelect();
            Assert.Null(Find(50, 18));
        }

        [Fact]
        public void EdgeOfTheMap_HasNothingToSelect()
        {
            _player.Teleport(Vector2.Zero);
            Fill(TileType.Air, 0, 0, 10, 10);

            Assert.Null(_actions.GetAutoSelected(new MapCursor(_map, new Vector2(-50, 10)), 0));
            Assert.Null(_actions.GetAutoSelected(new MapCursor(_map, new Vector2(5, -50)), 0));
        }

        [Theory]
        [InlineData(Keys.LeftAlt)]
        [InlineData(Keys.RightAlt)]
        public void Alt_CountsOnce_WhenReleased(Keys alt)
        {
            var tap = new AltTap();

            Assert.False(tap.Update(new KeyboardState(Keys.D), true));
            Assert.False(tap.Update(new KeyboardState(Keys.D, alt), true));
            Assert.False(tap.Update(new KeyboardState(Keys.D, alt), true));
            Assert.True(tap.Update(new KeyboardState(Keys.D), true));
            Assert.False(tap.Update(new KeyboardState(Keys.D), true));
        }

        [Fact]
        public void Alt_InAShortcutOfTheSystem_DoesNotCount()
        {
            var tap = new AltTap();
            tap.Update(new KeyboardState(Keys.LeftAlt), true);
            tap.Update(new KeyboardState(Keys.LeftAlt, Keys.Tab), true);
            Assert.False(tap.Update(new KeyboardState(), true));

            // The window lost the focus before the game saw the other key
            tap.Update(new KeyboardState(Keys.LeftAlt), true);
            Assert.False(tap.Update(new KeyboardState(), false));

            tap.Update(new KeyboardState(Keys.LeftAlt), true);
            Assert.True(tap.Update(new KeyboardState(), true));
        }
    }
}
