using System;
using System.Collections.Generic;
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
    /// <summary>The longer the jump key is held, the higher the jump.</summary>
    public class JumpHeightTests
    {
        private const int Tile = 16;
        private const int PlayerHeight = 42;
        private const int GroundRow = 50;

        private readonly Map.Map _map = TestHelper.CreateTestMap(2, 2);

        public JumpHeightTests()
        {
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, GroundRow), (int)TileType.Stone);
        }

        private class TestPlayer : Player
        {
            public TestPlayer()
            {
                var animations = new Dictionary<string, Animation>();
                foreach (var name in new[] { "Idle", "Walk", "Jump", "Fall" })
                    animations.Add(name, new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
                SetPosition(new Vector2(30 * Tile, GroundRow * Tile - PlayerHeight));
            }

            protected override bool HasHitbox => true;
        }

        private void Update(Player player, int fps, params Keys[] keys) =>
            player.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / fps)), _map, new KeyboardState(keys));

        /// <param name="held">How long the jump key is held, in seconds. At least one frame.</param>
        /// <returns>How high the player gets, in pixels.</returns>
        private float JumpHeight(int fps, float held, bool frozen = false)
        {
            var player = new TestPlayer();
            if (frozen) player.AddEffect(StatusEffect.Frozen, 10f);
            for (int i = 0; i < fps / 10; i++) Update(player, fps);

            float start = player.GetPosition().Y, highest = start;
            int heldFrames = Math.Max(1, (int)MathF.Round(held * fps));
            for (int i = 0; i < fps * 0.6f; i++)
            {
                if (i < heldFrames) Update(player, fps, Keys.Space);
                else Update(player, fps);
                highest = Math.Min(highest, player.GetPosition().Y);
            }
            return start - highest;
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(144)]
        [InlineData(240)]
        public void HoldingLonger_JumpsHigher(int fps)
        {
            float tap = JumpHeight(fps, 0f), quick = JumpHeight(fps, 0.07f), medium = JumpHeight(fps, 0.13f), full = JumpHeight(fps, 0.5f);

            Assert.True(tap > Tile, $"a tap should reach a block, but got {tap} px");
            Assert.True(tap < quick && quick < medium && medium < full, $"{tap}, {quick}, {medium}, {full}");
            Assert.InRange(quick, 2 * Tile, 3 * Tile);
            Assert.True(full > 3.7f * Tile, $"{full} px");
        }

        /// <summary>By then the player is slower than the limit, so letting go must not change anything.</summary>
        [Theory]
        [InlineData(60)]
        [InlineData(144)]
        public void ReleasingLate_KeepsTheFullHeight(int fps)
        {
            Assert.Equal(JumpHeight(fps, 0.5f), JumpHeight(fps, 0.22f), 0.01f);
        }

        [Fact]
        public void Frozen_QuickPress_IsLowerButStillReachesABlock()
        {
            float quick = JumpHeight(60, 0.07f, frozen: true);
            Assert.True(quick > Tile, $"{quick} px");
            Assert.True(quick < JumpHeight(60, 0.5f, frozen: true));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ReleasingTheKey_DoesNotWeakenKnockback(bool jumping)
        {
            var player = new TestPlayer();
            for (int i = 0; i < 6; i++) Update(player, 60);
            if (jumping) Update(player, 60, Keys.Space);

            player.ApplyKnockback(new Vector2(0f, -300f));
            Update(player, 60);

            Assert.True(player.velocity.Y < -270f, $"slowed down to {player.velocity.Y}");
        }
    }
}
