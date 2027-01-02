using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The grappling hook. There is a floor at row 50 and a ceiling at row 38, in a map 64 tiles wide.</summary>
    public class GrapplingHookTests
    {
        private const int Size = 16;
        private const int PlayerHeight = 42;
        private const int Floor = 50;
        private const int Ceiling = 38;
        private const int Column = 30;

        private readonly Map.Map _map = TestHelper.CreateTestMap(2, 2);
        private readonly TestPlayer _player = new TestPlayer();
        private readonly PlayerActions _actions;
        private int _falls;

        private class TestPlayer : Player
        {
            public TestPlayer()
            {
                var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
            }

            protected override bool HasHitbox => true;
        }

        public GrapplingHookTests()
        {
            var mobs = new List<Mob>();
            _actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, mobs), new BombManager(_map, _player, mobs));
            _player.Fell += () => _falls++;
            for (int x = 0; x < _map.TilesWide; x++)
            {
                Set(x, Floor, TileType.Stone);
                Set(x, Ceiling, TileType.Stone);
            }
            Give(Items.CopperGrapplingHook);
            Stand(Column);
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private void Give(Items item) => _player.Inventory[0] = new InventoryItem(Get(item), 1);

        private void Set(int x, int y, TileType type) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private void Stand(int column, int row = Floor)
        {
            _player.Teleport(new Vector2(column * Size, row * Size - PlayerHeight));
            Run(0.1f);
        }

        private float Feet => _player.GetPosition().Y + PlayerHeight;

        private static KeyboardState Press(params Keys[] keys) => new KeyboardState(keys);

        private void Step(KeyboardState keys) => _player.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)), _map, keys);

        private void Run(float seconds, params Keys[] keys)
        {
            for (int i = 0; i < MathF.Round(seconds * 60); i++) Step(Press(keys));
        }

        private bool RunUntil(Func<bool> done, float seconds, params Keys[] keys)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                if (done()) return true;
                Step(Press(keys));
            }
            return done();
        }

        /// <summary>Presses the key of the hook with the cursor at the middle of a tile.</summary>
        private void PressKey(float x, float y) => _actions.UseHookKey(new MapCursor(_map, new Vector2(x + 0.5f, y + 0.5f) * Size));

        private void Attach(float x, float y)
        {
            PressKey(x, y);
            Assert.True(RunUntil(() => _player.Hook.IsHolding, 1f));
        }

        [Fact]
        public void Reach_GrowsWithTheMetal()
        {
            var reaches = new[] { Items.CopperGrapplingHook, Items.BronzeGrapplingHook, Items.IronGrapplingHook, Items.VoidGrapplingHook }.Select(item => Get(item).HookReach).ToList();

            Assert.Equal(15, reaches[0]);
            Assert.Equal(reaches.Distinct().OrderBy(reach => reach), reaches);
            Assert.Contains("Reach: 15 blocks", ItemDetails.For(Get(Items.CopperGrapplingHook), Global.ReferenceItems, new CraftingManager().Recipes).Stats);
        }

        [Theory]
        [InlineData(14, true)]
        [InlineData(17, false)]
        public void TheHook_OnlyHoldsWithinItsReach(int tiles, bool holds)
        {
            Set(Column + tiles, Floor - 2, TileType.Stone);
            PressKey(Column + tiles, _player.BodyCenter.Y / Size - 0.5f);

            Assert.Equal(holds, RunUntil(() => _player.Hook.IsHolding, 1f));
            Assert.Equal(holds, _player.Hook.IsOut);
        }

        [Fact]
        public void TheLongestHook_IsUsed()
        {
            _player.Inventory[1] = new InventoryItem(Get(Items.IronGrapplingHook), 1);
            _player.Inventory[2] = new InventoryItem(Get(Items.BronzeGrapplingHook), 1);

            PressKey(Column, Ceiling);

            Assert.Equal(Get(Items.IronGrapplingHook), _player.Hook.Item);
        }

        [Fact]
        public void WithoutAHook_NothingHappens()
        {
            _player.Inventory.Clear();

            PressKey(Column, Ceiling);

            Assert.False(_player.Hook.IsOut);
        }

        [Fact]
        public void TheKey_PutsBackTheItemAtTheCursorFirst()
        {
            _player.CursorItem = new InventoryItem(Get(Items.Stone), 5);

            PressKey(Column, Ceiling);
            Assert.Null(_player.CursorItem);
            Assert.False(_player.Hook.IsOut);

            PressKey(Column, Ceiling);
            Assert.True(_player.Hook.IsOut);
        }

        [Fact]
        public void TheKey_LetsGoBeforeItPutsBackAnItem()
        {
            Attach(Column, Ceiling);
            _player.CursorItem = new InventoryItem(Get(Items.Stone), 5);

            PressKey(Column, Ceiling);

            Assert.False(_player.Hook.IsHolding);
            Assert.NotNull(_player.CursorItem);
        }

        [Fact]
        public void Up_PullsThePlayerToTheHook()
        {
            Attach(Column + 0.1f, Ceiling);

            Run(1.5f, Keys.W);
            Assert.True(_player.Hook.HasArrived);
            Assert.InRange(_player.GetPosition().Y, (Ceiling + 1) * Size - 1, (Ceiling + 1) * Size + 3);

            // And stays there without the key
            Run(1f);
            Assert.InRange(_player.GetPosition().Y, (Ceiling + 1) * Size - 1, (Ceiling + 1) * Size + 6);
        }

        [Fact]
        public void HangingStill_KeepsTheHeight()
        {
            Attach(Column + 0.1f, Ceiling);
            Run(0.3f, Keys.W);
            Run(0.5f);
            float feet = Feet;
            Assert.True(feet < (Floor - 2) * Size);

            Run(3f);

            Assert.InRange(Feet, feet - 2f, feet + 2f);
        }

        [Theory]
        [InlineData(9)]
        [InlineData(8)]
        [InlineData(7)]
        public void JumpingOffTheHook_GetsOntoTheLedge(int height)
        {
            // A wall of 9 tiles on the right, hooked up to two tiles under its top
            for (int x = Column + 4; x < _map.TilesWide; x++)
                for (int y = Floor - 9; y < Floor; y++) Set(x, y, TileType.Stone);
            for (int x = 0; x < _map.TilesWide; x++) Set(x, Ceiling, TileType.Air);

            Attach(Column + 4, Floor - height);
            Assert.True(RunUntil(() => _player.Hook.HasArrived, 2f, Keys.W));
            Run(0.3f, Keys.W);
            var place = _player.GetPosition();
            Run(0.3f, Keys.W);
            Run(0.3f);
            // Without shaking
            Assert.Equal(place, _player.GetPosition());

            Run(0.5f, Keys.D, Keys.Space);
            Run(1f, Keys.D);

            Assert.False(_player.Hook.IsHolding);
            Assert.True(_player.IsOnSolidBlock);
            Assert.Equal((Floor - 9) * Size, Feet);
        }

        [Fact]
        public void TheJumpKey_LetsGoOnTheWay_WithoutAJump()
        {
            Attach(Column + 0.1f, Ceiling);
            Run(0.3f, Keys.W);
            Run(0.2f);
            float feet = Feet;

            Step(Press(Keys.Space));
            Assert.False(_player.Hook.IsHolding);

            Run(0.2f, Keys.Space);
            Assert.True(Feet > feet);
        }

        [Fact]
        public void AJumpOffTheGround_LetsGo()
        {
            Attach(Column, Ceiling);

            Run(0.1f, Keys.Space);

            Assert.False(_player.Hook.IsHolding);
            Assert.True(Feet < Floor * Size);
        }

        [Fact]
        public void AHookShotBeforeTheJump_StillHoldsOn()
        {
            PressKey(Column, Ceiling);
            Assert.True(_player.Hook.IsFlying);

            Assert.True(RunUntil(() => _player.Hook.IsHolding, 0.5f, Keys.Space));
            Run(0.1f, Keys.Space);

            Assert.True(_player.Hook.IsHolding);
            Assert.False(_player.IsOnSolidBlock);
        }

        /// <summary>A pit from column 24 to 39 without a floor, and the player runs and jumps from its left edge with the hook over its middle.</summary>
        private void SwingOverPit()
        {
            for (int x = 24; x < 40; x++) Set(x, Floor, TileType.Air);
            Stand(14);
            Assert.True(RunUntil(() => _player.BodyCenter.X > 22.5f * Size, 3f, Keys.D));
            Run(0.15f, Keys.D, Keys.Space);
            PressKey(32, Ceiling);
            Assert.True(RunUntil(() => _player.Hook.IsHolding, 0.5f, Keys.D, Keys.Space));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void LettingGoInTime_CrossesThePit(bool withTheJumpKey)
        {
            SwingOverPit();
            Assert.True(RunUntil(() => _player.BodyCenter.X > 36f * Size, 3f, Keys.D));
            if (withTheJumpKey) Step(Press(Keys.D, Keys.Space));
            else PressKey(0, 0);
            Assert.False(_player.Hook.IsHolding);
            Assert.True(RunUntil(() => _player.IsOnSolidBlock, 2f, Keys.D));

            Assert.True(_player.BodyCenter.X > 39 * Size);
            Assert.Equal(Floor * Size, Feet);
        }

        [Fact]
        public void HoldingOnTooLong_SwingsBack()
        {
            SwingOverPit();
            float middle = _player.Hook.Position.X;
            Assert.True(RunUntil(() => _player.BodyCenter.X > middle + 2 * Size, 3f));

            Assert.True(RunUntil(() => _player.BodyCenter.X < middle - 2 * Size, 4f));
            Assert.True(_player.Hook.IsHolding);
        }

        [Fact]
        public void WithoutTheHook_ThePitIsTooWide()
        {
            for (int x = 24; x < 40; x++) Set(x, Floor, TileType.Air);
            Stand(14);
            RunUntil(() => _player.BodyCenter.X > 22.5f * Size, 3f, Keys.D);
            Run(1.5f, Keys.D, Keys.Space);

            Assert.True(Feet > (Floor + 1) * Size);
        }

        [Fact]
        public void TheChain_NeverGetsLongerWhileSwinging()
        {
            SwingOverPit();
            float length = _player.Hook.Length;

            for (int i = 0; i < 300; i++)
            {
                Step(Press());
                Assert.True(Vector2.Distance(_player.BodyCenter, _player.Hook.Position) < length + 2f);
            }
        }

        [Fact]
        public void OnTheGround_TheChainStopsThePlayerAtItsReach()
        {
            Attach(Column, Ceiling);

            Run(3f, Keys.D);

            Assert.True(_player.IsOnSolidBlock);
            Assert.True(_player.Hook.IsHolding);
            Assert.InRange(Vector2.Distance(_player.BodyCenter, _player.Hook.Position), 14 * Size, 15 * Size + 5);
        }

        [Fact]
        public void MiningTheBlock_LetsThePlayerFall()
        {
            Attach(Column + 0.1f, Ceiling);
            Run(1f, Keys.W);
            var tile = _player.Hook.Position / Size;

            Set((int)tile.X, (int)tile.Y, TileType.Air);
            Run(1.5f);

            Assert.False(_player.Hook.IsOut);
            Assert.Equal(Floor * Size, Feet);
        }

        [Fact]
        public void TheChain_BreaksAFall()
        {
            for (int x = 0; x < _map.TilesWide; x++) Set(x, Ceiling, TileType.Air);
            Set(Column, 20, TileType.Stone);
            Give(Items.VoidGrapplingHook);
            _player.Teleport(new Vector2(Column * Size, 22 * Size));
            _map.SetTile(_map.GetTileAt(Column, 25), (int)TileType.Stone);
            Run(0.5f);
            _map.SetTile(_map.GetTileAt(Column, 25), (int)TileType.Air);
            Attach(Column, 20);
            Run(0.1f);
            Assert.True(RunUntil(() => _player.IsOnSolidBlock, 1f) == false);
            Assert.Equal(0, _falls);
        }

        [Fact]
        public void Platforms_HoldTheHook()
        {
            Set(Column, Floor - 7, TileType.WoodenPlatform);

            Attach(Column, Floor - 7);

            Assert.InRange(_player.Hook.Position.Y, (Floor - 7) * Size, (Floor - 6) * Size);
        }

        [Fact]
        public void ATeleport_TakesTheHookAway()
        {
            Attach(Column, Ceiling);

            _player.Teleport(new Vector2(10 * Size, 45 * Size));

            Assert.False(_player.Hook.IsOut);
        }
    }
}
