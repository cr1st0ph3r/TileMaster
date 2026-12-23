using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>A long frame must not push the player into the ground or through walls.</summary>
    public class PlayerLagSpikeTests
    {
        private const int PlayerWidth = 18;
        private const int PlayerHeight = 42; // hitbox, shorter than the sprite
        private const int GroundRow = 14;
        private const double LongestFrame = 0.04; // Game.MaxElapsedTime

        private class TestPlayer : Player
        {
            public TestPlayer(Vector2 start)
            {
                // Physics only needs the texture size, so skip the constructor that requires a graphics device
                Texture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
                GC.SuppressFinalize(Texture);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(Texture2D).GetField("width", flags).SetValue(Texture, 32);
                typeof(Texture2D).GetField("height", flags).SetValue(Texture, PlayerHeight);
                var animations = new Dictionary<string, Animation>();
                foreach (var name in new[] { "Idle", "Walk", "Jump", "Fall" })
                    animations.Add(name, new Animation(Texture, 1));
                typeof(Player).GetField("_animations", flags).SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
                InterruptInput = true;
                SetPosition(start);
            }

            public void Jump()
            {
                // Like Player.Input
                position.Y -= 5f;
                velocity.Y = -JumpVelocity;
                IsOnSolidBlock = false;
            }
        }

        /// <summary>
        /// Ground whose surface goes up to the left (or right, when mirrored) by the given steps, from column 20.
        /// 's' is a slope, 'f' a flat tile, and a digit a wall of that many tiles.
        /// </summary>
        private static Map.Map CreateTerrain(string steps, bool mirrored)
        {
            var map = TestHelper.CreateTestMap(2, 2);
            int row = GroundRow;
            for (int i = 0; i < Global.MapWidth; i++)
            {
                int step = i - (Global.MapWidth - 20);
                bool slope = false;
                if (step >= 0 && step < steps.Length)
                {
                    if (steps[step] == 's') { row--; slope = true; }
                    else if (char.IsDigit(steps[step])) row -= steps[step] - '0';
                }
                int x = mirrored ? i : Global.MapWidth - 1 - i;
                for (int y = row; y < Global.MapHeight; y++)
                {
                    var tile = map.GetTileAt(x, y);
                    tile.TileId = (int)TileType.Dirt;
                    tile.IsOccupied = true;
                    tile.IsSolid = true;
                    tile.IsSlope = slope && y == row;
                    tile.SlopeRotation = tile.IsSlope && !mirrored ? 1 : 0;
                }
            }
            return map;
        }

        /// <summary>How many pixels the player is inside full blocks, along the shortest way out of each.</summary>
        private static int GetDepthInBlocks(Player player, Map.Map map)
        {
            var bounds = player.GetRectangle();
            int deepest = 0;
            for (int y = bounds.Top / Global.TileSize; y <= (bounds.Bottom - 1) / Global.TileSize; y++)
            {
                for (int x = bounds.Left / Global.TileSize; x <= (bounds.Right - 1) / Global.TileSize; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (tile == null || !tile.IsOccupied || tile.IsSlope) continue;
                    var overlap = Rectangle.Intersect(bounds, new Rectangle(x * Global.TileSize, y * Global.TileSize, Global.TileSize, Global.TileSize));
                    deepest = Math.Max(deepest, Math.Min(overlap.Width, overlap.Height));
                }
            }
            return deepest;
        }

        [Theory]
        [InlineData("1")]
        [InlineData("3")]
        [InlineData("s")]
        [InlineData("s1")]
        [InlineData("s3")]
        [InlineData("ss")]
        [InlineData("ss1")]
        [InlineData("sf1")]
        [InlineData("1s")]
        [InlineData("1s2")]
        public void LongFrame_WhileWalkingAndJumping_KeepsThePlayerOutOfTheGround(string steps)
        {
            var failures = new List<string>();
            int runs = 0;
            foreach (bool mirrored in new[] { false, true })
            {
                var map = CreateTerrain(steps, mirrored);
                int wall = mirrored ? (Global.MapWidth - 20) * Global.TileSize : 20 * Global.TileSize;
                var key = new KeyboardState(mirrored ? Keys.D : Keys.A);
                foreach (double spike in new[] { 1 / 60.0, 0.025, LongestFrame })
                for (int offset = 0; offset < 6; offset++)
                for (int spikeFrame = 5; spikeFrame < 45; spikeFrame += 2)
                for (int jumpFrame = 4; jumpFrame < 46; jumpFrame += 3)
                {
                    runs++;
                    float x = mirrored ? wall - 70 - PlayerWidth - offset * 0.9f : wall + 70 + offset * 0.9f;
                    var player = new TestPlayer(new Vector2(x, GroundRow * Global.TileSize - PlayerHeight));
                    for (int frame = 0; frame < 60; frame++)
                    {
                        if (InputHelper.HandleMovingRight(player, map, key)) player.velocity.X = player.MoveSpeed;
                        else if (InputHelper.HandleMovingLeft(player, map, key)) player.velocity.X = -player.MoveSpeed;
                        if (frame == jumpFrame && player.IsOnSolidBlock) player.Jump();

                        var before = player.GetPosition();
                        double seconds = frame >= spikeFrame && frame < spikeFrame + 2 ? spike : 1 / 144.0;
                        player.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds)), map);

                        int depth = GetDepthInBlocks(player, map);
                        if (depth <= 2) continue;
                        failures.Add($"mirrored {mirrored}, spike {spike * 1000:0} ms at frame {spikeFrame}, jump at {jumpFrame}, offset {offset}: {depth} px deep at frame {frame}, {before} -> {player.GetPosition()}");
                        break;
                    }
                }
            }

            Assert.True(failures.Count == 0, $"{failures.Count} of {runs} runs:\n{string.Join("\n", failures.GetRange(0, Math.Min(8, failures.Count)))}");
        }
    }
}
