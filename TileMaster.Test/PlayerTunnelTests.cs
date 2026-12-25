using System;
using System.Collections.Generic;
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
    /// <summary>The player has to fit in a tunnel three tiles high, also when entering it from the air.</summary>
    public class PlayerTunnelTests
    {
        private const int PlayerWidth = 18;
        private const int PlayerHeight = 42;
        private const int ShaftLeft = 20;
        private const int ShaftRight = 22;
        private const int TunnelFloor = 20;

        private class TestPlayer : Player
        {
            public TestPlayer(Vector2 start)
            {
                var animations = new Dictionary<string, Animation>();
                foreach (var name in new[] { "Idle", "Walk", "Jump", "Fall" })
                    animations.Add(name, new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
                InterruptInput = true; // the tests give the keys themselves
                SetPosition(start);
            }

            protected override bool HasHitbox => true;
        }

        /// <summary>Solid ground with a shaft three tiles wide, and a tunnel three tiles high on both sides of it.</summary>
        private static Map.Map CreateShaft(int shaftFloor)
        {
            var map = TestHelper.CreateTestMap(2, 2);
            for (int x = 0; x < Global.MapWidth; x++)
            {
                for (int y = 0; y < Global.MapHeight; y++)
                {
                    bool shaft = x >= ShaftLeft && x <= ShaftRight && y < shaftFloor;
                    bool tunnel = x >= 5 && x <= 37 && y >= TunnelFloor - 3 && y < TunnelFloor;
                    if (shaft || tunnel) continue;
                    var tile = map.GetTileAt(x, y);
                    tile.TileId = (int)TileType.Dirt;
                    tile.IsOccupied = true;
                    tile.IsSolid = true;
                }
            }
            return map;
        }

        private static void Run(TestPlayer player, Map.Map map, int framesPerSecond, float seconds, params Keys[] keys)
        {
            var time = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / framesPerSecond));
            for (int frame = 0; frame < seconds * framesPerSecond; frame++)
            {
                player.Input(time, player, map, new KeyboardState(keys));
                player.Update(time, map);
            }
        }

        private static void AssertInTunnel(TestPlayer player, Keys key, string scenario)
        {
            var bounds = player.GetRectangle();
            bool entered = key == Keys.D ? bounds.Left > (ShaftRight + 1) * Global.TileSize : bounds.Right < ShaftLeft * Global.TileSize;
            Assert.True(entered && bounds.Bottom == TunnelFloor * Global.TileSize, $"{scenario}: ended at {bounds}");
        }

        [Theory]
        [InlineData(Keys.A, 60)]
        [InlineData(Keys.D, 60)]
        [InlineData(Keys.A, 144)]
        [InlineData(Keys.D, 144)]
        public void FallingPastTheTunnel_WhilePushingTowardsIt_EntersIt(Keys key, int framesPerSecond)
        {
            var map = CreateShaft(TunnelFloor + 20);
            // Up to 4 tiles above the tunnel, in steps that end at different heights inside a frame
            for (float drop = 1f; drop < 4 * Global.TileSize; drop += 1.3f)
            {
                float x = key == Keys.D ? (ShaftRight + 1) * Global.TileSize - PlayerWidth : ShaftLeft * Global.TileSize;
                var player = new TestPlayer(new Vector2(x, (TunnelFloor - 3) * Global.TileSize - drop));
                Run(player, map, framesPerSecond, 1f, key);
                AssertInTunnel(player, key, $"drop {drop}");
            }
        }

        [Theory]
        [InlineData(Keys.A, 60)]
        [InlineData(Keys.D, 60)]
        [InlineData(Keys.A, 144)]
        [InlineData(Keys.D, 144)]
        public void JumpingFromBelow_EntersTheTunnel(Keys key, int framesPerSecond)
        {
            // The floor of the shaft is one to three tiles below the one of the tunnel
            for (int depth = 1; depth <= 3; depth++)
            {
                var map = CreateShaft(TunnelFloor + depth);
                for (float offset = 0f; offset < 30f; offset += 3.7f)
                {
                    var player = new TestPlayer(new Vector2(ShaftLeft * Global.TileSize + offset, (TunnelFloor + depth) * Global.TileSize - PlayerHeight));
                    Run(player, map, framesPerSecond, 0.1f);
                    Run(player, map, framesPerSecond, 1.4f, key, Keys.Space);
                    Run(player, map, framesPerSecond, 0.3f, key);
                    AssertInTunnel(player, key, $"depth {depth}, offset {offset}");
                }
            }
        }

        /// <summary>One jump is enough, with the key held on the way up, and the way in is smooth: no push into the floor or back to the shaft.</summary>
        [Theory]
        [InlineData(Keys.A, 60)]
        [InlineData(Keys.D, 60)]
        [InlineData(Keys.A, 144)]
        [InlineData(Keys.D, 144)]
        public void JumpingOnce_EntersTheTunnelSmoothly(Keys key, int framesPerSecond)
        {
            for (int depth = 1; depth <= 4; depth++)
            {
                var map = CreateShaft(TunnelFloor + depth);
                for (float offset = 0f; offset < 30f; offset += 3.7f)
                {
                    var player = new TestPlayer(new Vector2(ShaftLeft * Global.TileSize + offset, (TunnelFloor + depth) * Global.TileSize - PlayerHeight));
                    Run(player, map, framesPerSecond, 0.1f);
                    Run(player, map, framesPerSecond, 1f / framesPerSecond, key, Keys.Space);
                    for (int frame = 0; frame < framesPerSecond; frame++)
                    {
                        float before = player.GetPosition().X;
                        var keys = player.velocity.Y < 0 ? new[] { key, Keys.Space } : new[] { key };
                        Run(player, map, framesPerSecond, 1f / framesPerSecond, keys);
                        float moved = player.GetPosition().X - before;
                        Assert.True(key == Keys.D ? moved > -1f : moved < 1f, $"depth {depth}, offset {offset}: pushed back {moved} px, ended at {player.GetRectangle()}");
                    }
                    AssertInTunnel(player, key, $"depth {depth}, offset {offset}");
                }
            }
        }

        [Theory]
        [InlineData(60)]
        [InlineData(144)]
        public void JumpingInsideTheTunnel_KeepsThePlayerBetweenFloorAndCeiling(int framesPerSecond)
        {
            var map = CreateShaft(TunnelFloor);
            var player = new TestPlayer(new Vector2(30 * Global.TileSize, TunnelFloor * Global.TileSize - PlayerHeight));
            for (int frame = 0; frame < framesPerSecond; frame++)
            {
                Run(player, map, framesPerSecond, 1f / framesPerSecond, Keys.Space);
                var bounds = player.GetRectangle();
                Assert.InRange(bounds.Top, (TunnelFloor - 3) * Global.TileSize, bounds.Bottom);
                Assert.InRange(bounds.Bottom, bounds.Top, TunnelFloor * Global.TileSize);
            }
        }
    }
}
