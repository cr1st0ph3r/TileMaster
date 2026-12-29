using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class PlayerSlopeTests
    {
        private const int SpriteWidth = 32;
        private const int PlayerWidth = 18; // hitbox, narrower than the sprite
        private const int PlayerHeight = 42; // hitbox, shorter than the sprite
        private const int GroundRow = 12;

        // Physics only needs the texture size, so skip the constructor that requires a graphics device
        private static Texture2D FakeTexture(int width, int height)
        {
            var texture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
            GC.SuppressFinalize(texture);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(Texture2D).GetField("width", flags).SetValue(texture, width);
            typeof(Texture2D).GetField("height", flags).SetValue(texture, height);
            return texture;
        }

        private class TestPlayer : Player
        {
            public TestPlayer(Vector2 start)
            {
                Texture = FakeTexture(SpriteWidth, PlayerHeight);
                var animations = new Dictionary<string, Animation>();
                foreach (var name in new[] { "Idle", "Walk", "Jump", "Fall" })
                    animations.Add(name, new Animation(Texture, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
                SetPosition(start);
            }
        }

        private static void SetGround(Map.Map map, int x, int y, int slopeRotation = -1)
        {
            var tile = map.GetTileAt(x, y);
            tile.TileId = (int)TileType.Dirt;
            tile.IsOccupied = true;
            tile.IsSolid = true;
            tile.IsSlope = slopeRotation >= 0;
            tile.SlopeRotation = Math.Max(slopeRotation, 0);
        }

        /// <summary>From treading water with the head out, a jump has to reach a shore one tile above the surface.</summary>
        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(144)]
        public void JumpingAtTheSurface_GetsThePlayerOutOfTheWater(int framesPerSecond)
        {
            const int Surface = 20;
            var map = TestHelper.CreateTestMap(2, 2);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = Surface; y < 30; y++) map.GetTileAt(x, y).Water = WaterManager.Full;

            var player = new TestPlayer(new Vector2(200, Surface * Global.TileSize - 5)) { InterruptInput = true };
            player.velocity.Y = -player.JumpVelocity;
            float highestFeet = float.MaxValue;
            for (int frame = 0; frame < framesPerSecond; frame++)
            {
                player.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / framesPerSecond)), map);
                highestFeet = Math.Min(highestFeet, player.GetPosition().Y + PlayerHeight);
            }

            Assert.True(highestFeet < (Surface - 1) * Global.TileSize, $"feet only got to {highestFeet}");
            Assert.True(player.IsInWater, "should have fallen back in");
        }

        /// <summary>The snap to the ground must not cancel a hit that throws the player up, however short the frames are.</summary>
        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(240)]
        public void Hit_ThrowsThePlayerOffTheGround(int framesPerSecond)
        {
            var map = TestHelper.CreateTestMap(2, 2);
            for (int x = 0; x < map.TilesWide; x++) SetGround(map, x, GroundRow);
            float standingY = GroundRow * Global.TileSize - PlayerHeight;
            var player = new TestPlayer(new Vector2(200, standingY)) { InterruptInput = true };
            var frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / framesPerSecond));
            for (int i = 0; i < 5; i++) player.Update(frame, map);

            player.TakeDamage(10, new Vector2(250f, -200f));
            float highest = standingY;
            for (int i = 0; i < framesPerSecond; i++)
            {
                player.Update(frame, map);
                highest = Math.Min(highest, player.GetPosition().Y);
            }

            Assert.True(standingY - highest > 10f, $"rose only {standingY - highest} px");
            Assert.True(player.GetPosition().X > 220f, "should be pushed away");
            Assert.Equal(standingY, player.GetPosition().Y, 1f);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(240)]
        public void Health_ComesBack_OnlyAfterAWhileWithoutHits(int framesPerSecond)
        {
            var map = TestHelper.CreateTestMap(2, 2);
            for (int x = 0; x < map.TilesWide; x++) SetGround(map, x, GroundRow);
            var player = new TestPlayer(new Vector2(200, GroundRow * Global.TileSize - PlayerHeight)) { InterruptInput = true };
            void Run(float seconds)
            {
                var frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / framesPerSecond));
                for (int i = 0; i < seconds * framesPerSecond; i++) player.Update(frame, map);
            }

            player.TakeDamage(20, Vector2.Zero);
            Run(Player.RegenerationDelay - 1f);
            Assert.Equal(80, player.Health);

            // Another hit starts the wait again
            player.TakeDamage(20, Vector2.Zero);
            Run(Player.RegenerationDelay - 1f);
            Assert.Equal(60, player.Health);

            Run(1f + 5f);
            Assert.InRange(player.Health, 60 + 5 * Player.RegenerationRate - 1, 60 + 5 * Player.RegenerationRate + 1);

            Run(40f);
            Assert.Equal(player.MaxHealth, player.Health);
        }

        // Flat ground with a two-tile-high hill: / at columns 10-11, flat top at 12, \ at 13-14
        private static Map.Map CreateHill()
        {
            var map = TestHelper.CreateTestMap(2, 2);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = GroundRow; y < GroundRow + 3; y++)
                    SetGround(map, x, y);
            SetGround(map, 10, GroundRow - 1, 0);
            for (int x = 11; x <= 13; x++) SetGround(map, x, GroundRow - 1);
            SetGround(map, 14, GroundRow - 1, 1);
            SetGround(map, 11, GroundRow - 2, 0);
            SetGround(map, 12, GroundRow - 2);
            SetGround(map, 13, GroundRow - 2, 1);
            return map;
        }

        [Theory]
        [InlineData(0)] // /
        [InlineData(1)] // \
        public void PlayerStandingOnSlope_StaysStill(int slopeRotation)
        {
            var map = CreateHill();
            var failures = new List<string>();

            // Foot touching the slope, from its bottom to its top, including fractional positions
            for (float offset = 0.3f; offset < 32f; offset += 0.7f)
            {
                float x = slopeRotation == 0
                    ? 10 * Global.TileSize + offset - PlayerWidth
                    : 15 * Global.TileSize - offset;
                foreach (float fps in new[] { 60f, 240f, 1000f })
                {
                    var player = new TestPlayer(new Vector2(x, (GroundRow - 7) * Global.TileSize));
                    var time = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / fps));
                    for (int i = 0; i < fps * 2; i++) player.Update(time, map);

                    float min = float.MaxValue, max = float.MinValue;
                    int airborne = 0;
                    for (int i = 0; i < 200; i++)
                    {
                        player.Update(time, map);
                        min = Math.Min(min, player.GetPosition().Y);
                        max = Math.Max(max, player.GetPosition().Y);
                        if (!player.IsOnSolidBlock) airborne++;
                    }

                    // Within 4px: near a tile top the player snaps up to it (snapTolerance in Player.Update)
                    float expected = GroundRow * Global.TileSize - offset - PlayerHeight;
                    if (max - min > 0.01f || airborne > 0 || Math.Abs(max - expected) > 4f)
                        failures.Add($"offset {offset:0.0} fps {fps}: shake {max - min:0.00}px, airborne {airborne}/200, Y {max:0.00} expected {expected:0.00}");
                }
            }

            Assert.True(failures.Count == 0, $"{failures.Count} unstable positions:\n{string.Join("\n", failures)}");
        }

        /// <summary>However little of the feet is on the block, it must hold the player, not let it sink and push it back.</summary>
        [Theory]
        [InlineData(30f)]
        [InlineData(60f)]
        [InlineData(144f)]
        [InlineData(1000f)]
        public void PlayerStandingAtTheEdgeOfABlock_StaysStill(float fps)
        {
            const int Column = 12;
            var map = TestHelper.CreateTestMap(2, 2);
            SetGround(map, Column, GroundRow);
            float standingY = GroundRow * Global.TileSize - PlayerHeight;
            var time = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / fps));
            var failures = new List<string>();

            for (float overlap = 1f; overlap <= 4f; overlap += 0.25f)
            {
                foreach (float x in new[] { Column * Global.TileSize - PlayerWidth + overlap, (Column + 1) * Global.TileSize - overlap })
                {
                    var player = new TestPlayer(new Vector2(x, standingY));
                    float min = float.MaxValue, max = float.MinValue;
                    int airborne = 0;
                    for (int i = 0; i < 200; i++)
                    {
                        player.Update(time, map, new KeyboardState());
                        min = Math.Min(min, player.GetPosition().Y);
                        max = Math.Max(max, player.GetPosition().Y);
                        if (!player.IsOnSolidBlock) airborne++;
                    }
                    if (min != standingY || max != standingY || airborne > 0)
                        failures.Add($"X {x:0.00} overlap {overlap:0.00}: Y {min:0.00} to {max:0.00}, airborne {airborne}/200");
                }
            }

            Assert.True(failures.Count == 0, $"{failures.Count} unstable positions:\n{string.Join("\n", failures)}");
        }

        /// <summary>On the bottom of a lake the player must rest on the ground like on land, not sink and snap back.</summary>
        [Theory]
        [InlineData(30f)]
        [InlineData(60f)]
        [InlineData(144f)]
        [InlineData(1000f)]
        public void PlayerStandingUnderwater_StaysStill(float fps)
        {
            var map = CreateHill();
            for (int x = 0; x < map.TilesWide; x++)
            {
                for (int y = 0; y < GroundRow; y++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (!tile.IsSolid || tile.IsSlope) tile.Water = WaterManager.Full;
                }
            }

            var failures = new List<string>();
            var time = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / fps));
            // Flat ground, both slopes and the top of the hill
            for (float x = 5 * Global.TileSize; x < 18 * Global.TileSize; x += 2.7f)
            {
                var player = new TestPlayer(new Vector2(x, (GroundRow - 7) * Global.TileSize)) { InterruptInput = true };
                for (int i = 0; i < fps * 4; i++) player.Update(time, map);
                Assert.True(player.IsInWater);

                float min = float.MaxValue, max = float.MinValue;
                int airborne = 0;
                for (int i = 0; i < 200; i++)
                {
                    player.Update(time, map);
                    min = Math.Min(min, player.GetPosition().Y);
                    max = Math.Max(max, player.GetPosition().Y);
                    if (!player.IsOnSolidBlock) airborne++;
                }
                if (max - min > 0.01f || airborne > 0)
                    failures.Add($"X {x:0.0}: shake {max - min:0.00}px, airborne {airborne}/200, Y {max:0.00}");
            }

            Assert.True(failures.Count == 0, $"{failures.Count} unstable positions:\n{string.Join("\n", failures)}");
        }

        // Presses a movement key for the given time, the way Player.Input does
        private static void Walk(TestPlayer player, Map.Map map, Keys key, float seconds, float fps)
        {
            var keys = new KeyboardState(key);
            var time = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / fps));
            for (int i = 0; i < fps * seconds; i++)
            {
                if (InputHelper.HandleMovingRight(player, map, keys)) player.velocity.X = player.MoveSpeed;
                else if (InputHelper.HandleMovingLeft(player, map, keys)) player.velocity.X = -player.MoveSpeed;
                player.Update(time, map);
            }
        }

        [Theory]
        [InlineData(Keys.D, 25f)]
        [InlineData(Keys.A, 25f)]
        [InlineData(Keys.D, 60f)]
        [InlineData(Keys.D, 240f)]
        [InlineData(Keys.D, 1000f)]
        [InlineData(Keys.A, 60f)]
        [InlineData(Keys.A, 240f)]
        [InlineData(Keys.A, 1000f)]
        public void PlayerWalking_CrossesHill(Keys key, float fps)
        {
            var map = CreateHill();
            float startX = (key == Keys.D ? 6 : 19) * Global.TileSize;
            var player = new TestPlayer(new Vector2(startX, GroundRow * Global.TileSize - PlayerHeight));

            Walk(player, map, key, 1f, fps); // about 220px, the hill is 80px wide

            float x = player.GetPosition().X;
            if (key == Keys.D) Assert.True(x > 15 * Global.TileSize, $"Stuck at X {x}");
            else Assert.True(x + PlayerWidth < 10 * Global.TileSize, $"Stuck at X {x}");
        }

        /// <summary>Walking up a slope must not push the head into the ceiling, however narrow the cave is.</summary>
        [Fact]
        public void PlayerWalking_OverTheSlopesOfCaves_NeverEndsInsideABlock()
        {
            var world = WorldGenerator.Generate(
                new WorldGenContext(4321, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
                WorldGenerator.CreateDefaultPasses());
            var map = WaterTests.CreateMap(world);
            WorldDecorator.AddCaveSlopes(map, new Random(1));
            foreach (var tile in map.Chunks.SelectMany(chunk => chunk.Tiles)) tile.Water = 0;
            int walks = 0;
            var failures = new List<string>();
            foreach (var slope in map.Chunks.SelectMany(chunk => chunk.Tiles).Where(tile => tile.IsSlope && tile.SlopeRotation < 2))
            {
                // Up the slope from its foot
                var key = slope.SlopeRotation == 0 ? Keys.D : Keys.A;
                int x = key == Keys.D ? slope.X * Global.TileSize - PlayerWidth : (slope.X + 1) * Global.TileSize;
                var player = new TestPlayer(new Vector2(x, (slope.Y + 1) * Global.TileSize - PlayerHeight));
                if (IsInsideABlock(player, map)) continue; // no room to stand there

                walks++;
                for (int step = 0; step < 12; step++)
                {
                    Walk(player, map, key, 1 / 60f, 60f);
                    if (!IsInsideABlock(player, map)) continue;
                    failures.Add($"slope {slope.X}, {slope.Y}: {player.GetPosition()}");
                    break;
                }
            }

            Assert.True(walks > 100, $"only {walks} slopes");
            Assert.True(failures.Count == 0, $"{failures.Count} of {walks}:\n{string.Join("\n", failures.Take(20))}");
        }

        /// <summary>A long slope with a ceiling one block thick over it, so there is room to stand on top of the ceiling.</summary>
        [Theory]
        [InlineData(Keys.A, false)]
        [InlineData(Keys.D, false)]
        [InlineData(Keys.A, true)]
        [InlineData(Keys.D, true)]
        public void ClimbingASlope_IntoACeiling_StopsBelowIt(Keys key, bool jumping)
        {
            const int Foot = 30, Steps = 10;
            bool left = key == Keys.A;
            var failures = new List<string>();
            for (int room = 1; room <= 4; room++)
            for (int width = 1; width <= 4; width += 3)
            for (float offset = 0f; offset < Global.TileSize; offset += 1.3f)
            {
                var map = TestHelper.CreateTestMap(3, 3);
                int Column(int step) => left ? 30 - step : 10 + step;
                for (int x = 0; x < map.TilesWide; x++)
                {
                    int step = Math.Clamp(left ? 30 - x : x - 10, 0, Steps);
                    for (int y = Foot - step; y < map.TilesHigh; y++)
                        SetGround(map, x, y, y == Foot - step && step is > 0 and < Steps ? (left ? 1 : 0) : -1);
                }
                // Over the fifth step, with this many free tiles between them
                int ceiling = Foot - 5 - room - 1;
                for (int i = 0; i < width; i++) SetGround(map, Column(5 + i), ceiling);

                float startX = Column(-3) * Global.TileSize + (left ? offset : -offset);
                var player = new TestPlayer(new Vector2(startX, Foot * Global.TileSize - PlayerHeight));
                string scenario = $"room {room}, width {width}, offset {offset:0.0}";
                var keys = jumping ? new KeyboardState(key, Keys.Space) : new KeyboardState(key);
                var time = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));
                for (int step = 0; step < 120; step++)
                {
                    var before = player.GetPosition();
                    // Lets go of the jump key now and then, or there is only one jump
                    player.Update(time, map, jumping && step % 20 == 19 ? new KeyboardState(key) : keys);
                    var moved = player.GetPosition() - before;
                    // A jump rises 5 px at once, and then its speed
                    if (moved.Y > -13f && Math.Abs(moved.X) < 6f && !IsInsideABlock(player, map)) continue;
                    failures.Add($"{scenario}: {before} -> {player.GetPosition()} at step {step}");
                    break;
                }
                if (failures.Count > 0 && failures[^1].StartsWith(scenario)) continue;

                float stopped = player.GetPosition().X;
                for (int step = 0; step < 60; step++) player.Update(time, map, new KeyboardState(left ? Keys.D : Keys.A));
                if (Math.Abs(player.GetPosition().X - stopped) < 30f) failures.Add($"{scenario}: stuck at {player.GetPosition()}");
            }
            Assert.True(failures.Count == 0, $"{failures.Count}:\n{string.Join("\n", failures.Take(12))}");
        }

        private static bool IsInsideABlock(Player player, Map.Map map)
        {
            var bounds = player.GetRectangle();
            for (int x = bounds.Left / Global.TileSize; x <= (bounds.Right - 1) / Global.TileSize; x++)
            {
                for (int y = bounds.Top / Global.TileSize; y <= (bounds.Bottom - 1) / Global.TileSize; y++)
                {
                    if (map.GetTileAt(x, y) is { IsSolid: true, IsSlope: false }) return true;
                }
            }
            return false;
        }

        [Theory]
        [InlineData(Keys.D, 60f)]
        [InlineData(Keys.D, 1000f)]
        [InlineData(Keys.A, 60f)]
        [InlineData(Keys.A, 1000f)]
        public void PlayerWalkingIntoWall_StopsTouchingIt(Keys key, float fps)
        {
            var map = TestHelper.CreateTestMap(2, 2);
            for (int x = 0; x < map.TilesWide; x++) SetGround(map, x, GroundRow);
            for (int y = GroundRow - 5; y < GroundRow; y++)
            {
                SetGround(map, 5, y);
                SetGround(map, 15, y);
            }
            var player = new TestPlayer(new Vector2(10 * Global.TileSize, GroundRow * Global.TileSize - PlayerHeight));

            Walk(player, map, key, 1f, fps);

            float expected = key == Keys.D ? 15 * Global.TileSize - PlayerWidth : 6 * Global.TileSize;
            Assert.Equal(expected, player.GetPosition().X, 0.01f);
            Assert.Equal(0f, player.velocity.X);
        }
    }
}
