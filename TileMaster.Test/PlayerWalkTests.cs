using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The player gains speed little by little, so short presses give small steps.</summary>
    public class PlayerWalkTests
    {
        private const int GroundY = 24;
        private const int PlayerHeight = 42;
        private static readonly GameTime Step = new(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));

        private readonly Map.Map _map;
        private readonly TestPlayer _player;

        private class TestPlayer : Player
        {
            public TestPlayer(Vector2 start)
            {
                var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
                SetPosition(start);
            }

            protected override bool HasHitbox => true;
        }

        public PlayerWalkTests()
        {
            TestHelper.Initialize();
            _map = TestHelper.CreateTestMap(6, 2);
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, GroundY), (int)TileType.Stone);
            _player = new TestPlayer(new Vector2(_map.Width / 2, GroundY * Global.TileSize - PlayerHeight));
            Run(5);
        }

        private void Run(int steps, params Keys[] keys)
        {
            for (int i = 0; i < steps; i++) _player.Update(Step, _map, new KeyboardState(keys));
        }

        [Theory]
        [InlineData(Keys.A)]
        [InlineData(Keys.D)]
        public void ShortPress_MovesLessThanATile(Keys key)
        {
            float start = _player.GetPosition().X;
            Run(6, key); // 0.1 s
            Run(60);
            Assert.InRange(Math.Abs(_player.GetPosition().X - start), 1f, Global.TileSize - 1f);
            Assert.Equal(0f, _player.velocity.X);
        }

        [Theory]
        [InlineData(Keys.A, -1)]
        [InlineData(Keys.D, 1)]
        public void Walking_GainsSpeedEachStep_UntilFullSpeed(Keys key, int direction)
        {
            var speeds = new List<float>();
            for (int i = 0; i < 60; i++)
            {
                Run(1, key);
                speeds.Add(_player.velocity.X * direction);
            }
            int rampSteps = (int)(Player.SecondsToFullSpeed * 60);
            for (int i = 1; i < rampSteps; i++) Assert.True(speeds[i] > speeds[i - 1], $"step {i}: {speeds[i - 1]} -> {speeds[i]}");
            Assert.True(speeds[rampSteps / 2] < Player.WalkSpeed * 0.6f);
            Assert.All(speeds.Skip(rampSteps + 1), speed => Assert.Equal(Player.WalkSpeed, speed, 0.01f));
        }

        [Fact]
        public void TurningAround_IsFasterThanStoppingFirst_ButNotInstant()
        {
            Run(60, Keys.D);
            Run(1, Keys.A);
            Assert.InRange(_player.velocity.X, 1f, Player.WalkSpeed - 1f);

            Run(11, Keys.A);
            float turned = _player.velocity.X;
            _player.velocity.X = Player.WalkSpeed;
            Run(12);
            Assert.True(turned < _player.velocity.X, $"{turned} is not below {_player.velocity.X}");
        }

        [Fact]
        public void Water_OnlySlowsWalkingALittle()
        {
            for (int x = 0; x < _map.TilesWide; x++)
                for (int y = GroundY - 8; y < GroundY; y++) _map.water.SetWater(_map.GetTileAt(x, y), WaterManager.Full);
            Run(60, Keys.D);
            Assert.True(_player.IsInWater);
            Assert.InRange(_player.velocity.X / Player.WalkSpeed, 0.85f, 0.95f);
        }

        [Theory]
        [InlineData(TileType.Stone)]
        [InlineData(TileType.WoodenPlatform)]
        public void TopOfASlope_DoesNotLeaveThePlayerHovering(TileType top)
        {
            int slopeX = _player.GridX + 6;
            _map.SetTile(_map.GetTileAt(slopeX, GroundY - 1), (int)TileType.Dirt);
            Assert.True(Map.Map.SetSlope(_map.GetTileAt(slopeX, GroundY - 1), 0));
            for (int x = slopeX + 1; x < slopeX + 20; x++) _map.SetTile(_map.GetTileAt(x, GroundY - 1), (int)top);

            for (int i = 0; i < 80; i++)
            {
                Run(1, Keys.D);
                if (_player.GetRectangle().Left < (slopeX + 1) * Global.TileSize) continue;
                Assert.Equal((GroundY - 1) * Global.TileSize, _player.GetRectangle().Bottom);
            }
            Assert.True(_player.GridX > slopeX + 5, $"only got to {_player.GetPosition()}");
        }

        [Fact]
        public void HitAwayFromAWall_IsNotCancelledByPushingAgainstIt()
        {
            int wallX = _player.GridX + 3;
            for (int y = GroundY - 12; y < GroundY; y++) _map.SetTile(_map.GetTileAt(wallX, y), (int)TileType.Stone);
            Run(60, Keys.D);
            Run(5, Keys.D, Keys.Space);
            _player.ApplyKnockback(new Vector2(-300f, -100f));
            Run(3, Keys.D);
            Assert.True(_player.velocity.X < 0f, $"{_player.velocity.X}");
        }

        [Fact]
        public void Knockback_IsNotCancelledByWalkingAgainstIt()
        {
            _player.ApplyKnockback(new Vector2(-300f, 0f));
            Run(3, Keys.D);
            Assert.True(_player.velocity.X < 0f, $"{_player.velocity.X}");
        }
    }
}
