using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class PlatformTests : IDisposable
    {
        private const int Tile = 16;
        private const int PlayerHeight = 42;
        private const int GroundRow = 50;
        /// <summary>Three tiles above the ground, as high as a jump gets.</summary>
        private const int PlatformRow = GroundRow - 3;
        private const int Column = 30;

        private readonly GameState _previousState = Game._state;
        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;
        private readonly Map.Map _map = TestHelper.CreateTestMap(2, 2);

        public PlatformTests()
        {
            Game._state = GameState.Running; // mobs only move then
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            for (int x = 0; x < Global.MapWidth; x++) Set(x, GroundRow, TileType.Stone);
        }

        public void Dispose()
        {
            Game._state = _previousState;
            Global.ReferenceMobs = _previousMobs;
        }

        private class TestPlayer : Player
        {
            public TestPlayer(int column, int floorRow)
            {
                var animations = new Dictionary<string, Animation>();
                foreach (var name in new[] { "Idle", "Walk", "Jump", "Fall" })
                    animations.Add(name, new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
                SetPosition(new Vector2(column * Tile, floorRow * Tile - PlayerHeight));
            }

            protected override bool HasHitbox => true;
        }

        private void Set(int x, int y, TileType type) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private void SetPlatform(int row, int from = Column - 5, int to = Column + 5)
        {
            for (int x = from; x <= to; x++) Set(x, row, TileType.WoodenPlatform);
        }

        private static GameTime Frame(int fps) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / fps));

        /// <returns>The highest the feet got, in world pixels.</returns>
        private float Run(Player player, int fps, float seconds, params Keys[] keys)
        {
            float highest = float.MaxValue;
            for (int i = 0; i < Math.Max(1, seconds * fps); i++)
            {
                player.Update(Frame(fps), _map, new KeyboardState(keys));
                highest = Math.Min(highest, player.GetPosition().Y + PlayerHeight);
            }
            return highest;
        }

        private static void AssertStandsOn(int row, Entity.Entity entity)
        {
            Assert.Equal(row * Tile, entity.GetRectangle().Bottom);
            Assert.True(entity.IsOnSolidBlock);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(144)]
        [InlineData(240)]
        public void Jump_GoesUpThroughThePlatform_AndLandsOnIt(int fps)
        {
            for (int height = 1; height <= 3; height++)
            {
                SetPlatform(GroundRow - height);
                var player = new TestPlayer(Column, GroundRow);
                Run(player, fps, 0.1f);
                Run(player, fps, 0f, Keys.Space);
                Run(player, fps, 1.5f);
                AssertStandsOn(GroundRow - height, player);
                for (int x = 0; x < Global.MapWidth; x++) _map.SetTileAsAir(_map.GetTileAt(x, GroundRow - height));
            }
        }

        [Theory]
        [InlineData(5)]  // stutters: the player falls several tiles in a frame
        [InlineData(20)]
        [InlineData(60)]
        [InlineData(240)]
        public void Fall_StopsAtThePlatform(int fps)
        {
            SetPlatform(PlatformRow);
            for (int start = 0; start < 40; start += 3)
            {
                var player = new TestPlayer(Column, PlatformRow - 20);
                player.SetPosition(player.GetPosition() + new Vector2(0, start + 0.3f));
                Run(player, fps, 2f);
                AssertStandsOn(PlatformRow, player);
            }
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(240)]
        public void DownAndJump_DropsOnePlatformForEachPress(int fps)
        {
            SetPlatform(PlatformRow);
            SetPlatform(PlatformRow - 6);
            var player = new TestPlayer(Column, PlatformRow - 6);
            Run(player, fps, 0.2f);
            AssertStandsOn(PlatformRow - 6, player);

            // Held down all the way
            float highest = Run(player, fps, 1.5f, Keys.S, Keys.Space);
            AssertStandsOn(PlatformRow, player);
            Assert.True(highest >= (PlatformRow - 6) * Tile, "should not jump");

            // Letting go of the down key alone doesn't turn it into a jump
            highest = Run(player, fps, 0.5f, Keys.Space);
            Assert.Equal(PlatformRow * Tile, highest);

            Run(player, fps, 0.1f);
            Run(player, fps, 0f, Keys.S, Keys.Space);
            Run(player, fps, 1f);
            AssertStandsOn(GroundRow, player);
        }

        [Fact]
        public void Down_WithoutJumping_StaysOnThePlatform()
        {
            SetPlatform(PlatformRow);
            var player = new TestPlayer(Column, PlatformRow);
            Run(player, 60, 1f, Keys.S);
            AssertStandsOn(PlatformRow, player);
        }

        /// <summary>On blocks the down key changes nothing, also with one foot on a platform.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DownAndJump_OnABlock_Jumps(bool besidePlatform)
        {
            Set(Column, PlatformRow, TileType.Stone);
            Set(Column + 1, PlatformRow, besidePlatform ? TileType.WoodenPlatform : TileType.Stone);
            var player = new TestPlayer(Column, PlatformRow); // wider than a tile
            Run(player, 60, 0.2f);

            Assert.True(Run(player, 60, 0.3f, Keys.S, Keys.Space) < (PlatformRow - 2) * Tile);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(144)]
        public void Jump_IsAsHighFromAPlatformAsFromABlock(int fps)
        {
            var heights = new[] { TileType.Stone, TileType.WoodenPlatform }.Select(type =>
            {
                for (int x = Column - 2; x <= Column + 2; x++) Set(x, PlatformRow, type);
                var player = new TestPlayer(Column, PlatformRow);
                Run(player, fps, 0.2f);
                return Run(player, fps, 0.5f, Keys.Space);
            }).ToList();

            Assert.Equal(heights[0], heights[1], 0.01f);
        }

        [Theory]
        [InlineData(Keys.A)]
        [InlineData(Keys.D)]
        public void Platforms_DoNotBlockTheWay_AndCanBeWalkedOver(Keys key)
        {
            SetPlatform(GroundRow - 1);
            SetPlatform(GroundRow - 2);
            SetPlatform(PlatformRow - 10, 0, Global.MapWidth - 1);
            int start = key == Keys.D ? Column - 8 : Column + 8;
            foreach (int floor in new[] { GroundRow, PlatformRow - 10 })
            {
                var player = new TestPlayer(start, floor);
                Run(player, 60, 0.1f);
                for (int i = 0; i < 60; i++)
                {
                    Run(player, 60, 0f, key);
                    AssertStandsOn(floor, player);
                }
                Assert.True(Math.Abs(player.GetPosition().X - start * Tile) > 16 * Tile, $"stopped at {player.GetPosition()}");
            }
        }

        /// <summary>Up a slope and onto the platform at its top, and back.</summary>
        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(144)]
        public void SlopeNextToAPlatform_LeadsOntoIt(int fps)
        {
            Set(Column, GroundRow - 1, TileType.Dirt);
            Assert.True(Map.Map.SetSlope(_map.GetTileAt(Column, GroundRow - 1), 0));
            SetPlatform(GroundRow - 1, Column + 1, Column + 20);

            var player = new TestPlayer(Column - 4, GroundRow);
            Run(player, fps, 0.1f);
            Run(player, fps, 0.6f, Keys.D);
            AssertStandsOn(GroundRow - 1, player);
            Run(player, fps, 0.8f, Keys.A);
            Run(player, fps, 0.5f);
            AssertStandsOn(GroundRow, player);
        }

        [Fact]
        public void RemovingThePlatform_MakesThePlayerFall()
        {
            SetPlatform(PlatformRow, Column, Column + 1);
            var player = new TestPlayer(Column, PlatformRow);
            Run(player, 60, 0.5f);
            for (int x = Column; x <= Column + 1; x++)
                _map.PerformActionOnTile(1, _map.GetTileAt(x, PlatformRow).GlobalId, ToolAction.MineBlock);
            Run(player, 60, 1f);
            AssertStandsOn(GroundRow, player);
        }

        [Theory]
        [InlineData(Mobs.Zombie)]
        [InlineData(Mobs.Slime)]
        public void Mob_StandsOnPlatforms_AndDropsToAPlayerBelow(Mobs type)
        {
            const int High = GroundRow - 12;
            SetPlatform(High);
            SetPlatform(High + 5);
            var player = new TestPlayer(Column, High - 1);
            var mob = new MobManager(_map, player, null).Spawn(Global.ReferenceMobs[(int)type], new Vector2(Column * Tile, (High - 6) * Tile));
            mob.Target = null;

            void RunMob(int frames)
            {
                for (int i = 0; i < frames; i++) mob.Update(Frame(60), _map);
            }

            RunMob(120);
            AssertStandsOn(High, mob);

            // It stops at the platform of the player instead of going further down
            mob.Target = player;
            player.IsOnSolidBlock = true;
            player.SetPosition(new Vector2(mob.GetPosition().X, (High + 5) * Tile - PlayerHeight));
            RunMob(120);
            AssertStandsOn(High + 5, mob);
        }

        [Fact]
        public void Items_LieOnPlatforms()
        {
            SetPlatform(PlatformRow);
            var player = new Player(); // far away
            player.SetPosition(Vector2.Zero);
            var pickups = new PickupManager(null!);
            var stone = Global.ReferenceItems[(int)Items.Stone];
            for (int i = 0; i < Player.ActionBarSlots; i++) player.ActionBar[i] = new InventoryItem(stone, stone.StackSize);
            for (int i = 0; i < Player.InventorySlots; i++) player.Inventory[i] = new InventoryItem(stone, stone.StackSize);
            pickups.Spawn(new Vector2((Column + 0.5f) * Tile, (PlatformRow - 5) * Tile), Global.ReferenceItems[(int)Items.Wood], 1, player);
            for (int i = 0; i < 300; i++) pickups.Update(Frame(60), _map);

            Assert.Equal(PlatformRow * Tile - 8, Assert.Single(pickups.GetItems()).Y);
        }

        [Fact]
        public void Torch_StandsOnAPlatform_AndFallsWithIt()
        {
            SetPlatform(PlatformRow, Column, Column);
            var torch = Global.ReferenceItems[(int)Items.Torch];
            int Id(int x, int y) => _map.GetTileAt(x, y).GlobalId;

            Assert.False(_map.PlaceItem(1, Id(Column, PlatformRow), torch)); // not in place of it
            Assert.False(_map.PlaceItem(1, Id(Column, PlatformRow + 1), torch)); // nor under it
            Assert.False(_map.PlaceItem(1, Id(Column + 1, PlatformRow), torch)); // nor at its side
            Assert.True(_map.PlaceItem(1, Id(Column, PlatformRow - 1), torch));
            Assert.Equal(AttachedPose.Upright, _map.GetAttachedPose(_map.GetTileAt(Column, PlatformRow - 1)));
            Assert.Empty(_map.UpdateModifiedTiles());

            _map.PerformActionOnTile(1, Id(Column, PlatformRow), ToolAction.MineBlock);
            Assert.Equal("Torch", Assert.Single(_map.UpdateModifiedTiles()).Item.Name);
        }

        [Fact]
        public void Stations_StandOnPlatforms_ButDoNotReplaceThem()
        {
            SetPlatform(PlatformRow);
            var chest = Global.ReferenceItems[(int)Items.Chest]; // 2 x 2
            Assert.False(_map.PlaceItem(1, _map.GetTileAt(Column, PlatformRow - 1).GlobalId, chest));
            Assert.True(_map.PlaceItem(1, _map.GetTileAt(Column, PlatformRow - 2).GlobalId, chest));
        }

        [Fact]
        public void WoodenPlatform_IsPlacedMinedAndMadeByHandFromWood()
        {
            var item = Global.ReferenceItems[(int)Items.WoodenPlatform];
            var tile = _map.GetTileAt(Column, PlatformRow);
            Assert.True(_map.PlaceTile(1, tile.GlobalId, item.TileId));
            Assert.True(PlatformHelper.IsPlatform(tile));
            Assert.False(_map.PlaceTile(1, tile.GlobalId, (int)TileType.Stone));
            Assert.Same(item, Assert.Single(_map.PerformActionOnTile(1, tile.GlobalId, ToolAction.MineBlock, Global.ReferenceItems[(int)Items.Pickaxe])));
            Assert.False(PlatformHelper.IsPlatform(tile));

            var recipe = new CraftingManager().Recipes.Single(r => r.OutputItemId == item.Id);
            Assert.Null(recipe.RequiredStation);
            Assert.Equal(2, recipe.OutputQuantity);
            Assert.Equal((int)Items.Wood, Assert.Single(recipe.Ingredients).ItemId);
            Assert.Equal("Platform", ItemDetails.For(item, Global.ReferenceItems, new List<Recipe>()).Kind);
        }

        [Fact]
        public void Platform_IsTheSameAfterReloading()
        {
            Set(10, 10, TileType.WoodenPlatform);
            var before = _map.GetTileAt(10, 10);
            SaveDataManager.SaveGame(new WorldData { WorldWidth = 2, WorldHeight = 2 }, new Dictionary<int, Chunk> { { 1, _map.Chunks[0] } });

            var after = SaveDataManager.LoadChunk(1).Tiles[10 * Global.ChunkSize + 10];

            Assert.True(PlatformHelper.IsPlatform(after));
            Assert.False(after.IsSolid || after.IsOccupied);
            Assert.Equal(before.SourceRectangle, after.SourceRectangle);
        }
    }
}
