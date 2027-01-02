using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Boots with Cloudstep let the player jump once more in the air.</summary>
    public class DoubleJumpTests
    {
        private const int Tile = 16;
        private const int PlayerHeight = 42;
        private const int GroundRow = 50;

        private readonly Map.Map _map = TestHelper.CreateTestMap(2, 2);
        private readonly TestPlayer _player = new TestPlayer();
        private int _airJumps;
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

        public DoubleJumpTests()
        {
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, GroundRow), (int)TileType.Stone);
            _player.Teleport(new Vector2(30 * Tile, GroundRow * Tile - PlayerHeight));
            _player.JumpedInAir += () => _airJumps++;
            _player.Fell += () => _falls++;
            Run(0.1f);
        }

        private void WearBoots(Enchantment enchantment = Enchantment.Cloudstep) =>
            _player.Equipment[3] = new InventoryItem(Global.ReferenceItems[(int)Items.IronBoots], 1) { Enchantment = enchantment };

        /// <returns>The highest the player got, in tiles above the ground.</returns>
        private float Run(float seconds, params Keys[] keys)
        {
            float highest = float.MaxValue;
            for (int i = 0; i < MathF.Round(seconds * 60); i++)
            {
                _player.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)), _map, new KeyboardState(keys));
                highest = MathF.Min(highest, _player.GetPosition().Y);
            }
            return (GroundRow * Tile - PlayerHeight - highest) / Tile;
        }

        /// <summary>Jumps at the top of a full jump.</summary>
        private float JumpTwice()
        {
            Run(0.3f, Keys.Space);
            Run(1 / 60f);
            return MathF.Max(Run(0.4f, Keys.Space), Run(1.2f));
        }

        [Fact]
        public void SecondJump_NeedsTheEnchantment()
        {
            Assert.InRange(JumpTwice(), 3f, 5f);
            WearBoots(Enchantment.Swiftness);
            Assert.InRange(JumpTwice(), 3f, 5f);
            Assert.Equal(0, _airJumps);

            WearBoots();
            Assert.InRange(JumpTwice(), 7f, 8.5f);
            Assert.Equal(1, _airJumps);
        }

        [Fact]
        public void OnlyOnce_UntilThePlayerLands()
        {
            WearBoots();
            for (int i = 0; i < 4; i++)
            {
                Run(0.1f, Keys.Space);
                Run(1 / 60f);
            }
            Assert.Equal(1, _airJumps);

            Run(1.5f);
            Assert.True(_player.IsOnSolidBlock);
            JumpTwice();
            Assert.Equal(2, _airJumps);
        }

        [Fact]
        public void HoldingTheKey_DoesNotJumpInTheAir()
        {
            WearBoots();
            Run(0.5f, Keys.Space);
            Assert.Equal(0, _airJumps);
        }

        [Fact]
        public void WorksWhileFalling_WithoutAJumpBefore()
        {
            WearBoots();
            _player.Teleport(new Vector2(30 * Tile, 20 * Tile));
            Run(0.3f);
            Assert.True(_player.velocity.Y > 0);
            Run(1 / 60f, Keys.Space);
            Assert.True(_player.velocity.Y < -250f, $"{_player.velocity.Y}");
        }

        [Fact]
        public void TheWayDown_DoesNotHurt()
        {
            WearBoots();
            JumpTwice();
            Assert.True(_player.IsOnSolidBlock);
            Assert.Equal((0, _player.MaxHealth), (_falls, _player.Health));
        }

        [Fact]
        public void HighFalls_StillHurt_UnlessTheJumpComesJustBeforeTheGround()
        {
            WearBoots();
            void Drop(bool jumps)
            {
                // Stands on a high floor first, because appearing in the air is no fall
                _map.SetTile(_map.GetTileAt(30, 20), (int)TileType.Stone);
                _map.SetTile(_map.GetTileAt(31, 20), (int)TileType.Stone);
                _player.Teleport(new Vector2(30 * Tile, 20 * Tile - PlayerHeight));
                Run(0.2f);
                _map.SetTile(_map.GetTileAt(30, 20), (int)TileType.Air);
                _map.SetTile(_map.GetTileAt(31, 20), (int)TileType.Air);
                while (_player.GetRectangle().Bottom < (GroundRow - 5) * Tile) Run(1 / 60f);
                if (jumps) Run(0.3f, Keys.Space);
                Run(1.5f);
                Assert.True(_player.IsOnSolidBlock);
            }

            Drop(jumps: true);
            Assert.Equal(0, _falls);
            Drop(jumps: false);
            Assert.Equal(1, _falls);
        }

        [Fact]
        public void LettingGoOfARope_IsNotAJump()
        {
            WearBoots();
            // Hangs from a block, high enough to not reach the ground
            _map.SetTile(_map.GetTileAt(30, 20), (int)TileType.Stone);
            for (int y = 21; y < 35; y++) _map.SetTile(_map.GetTileAt(30, y), (int)TileType.Rope);
            _player.Teleport(new Vector2(30 * Tile, 25 * Tile));
            Run(0.1f, Keys.S);
            Assert.True(_player.IsClimbing);
            Run(0.1f, Keys.S, Keys.Space);
            Assert.False(_player.IsClimbing);
            Assert.Equal(0, _airJumps);

            Run(1 / 60f);
            Run(1 / 60f, Keys.Space);
            Assert.Equal(1, _airJumps);
        }
    }
}
