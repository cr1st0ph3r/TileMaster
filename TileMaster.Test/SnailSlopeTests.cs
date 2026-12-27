using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.MobMovement;
using TileMaster.Helper;
using Xunit;

namespace TileMaster.Test
{
    public class SnailSlopeTests
    {
        private const int Tile = 16;
        private const float Speed = 50f;

        private class TestSnail : Mob
        {
            public TestSnail(Vector2 position)
            {
                Movement = new Snail();
                MoveSpeed = Speed * 2;
                Place(position);
            }

            public Vector2 Center => position + new Vector2(8, 8);
            public int Degrees => ((int)MathF.Round(MathHelper.ToDegrees(Rotation)) + 720) % 360;

            // Without a texture there is no hitbox, so it has to follow
            public void Place(Vector2 newPosition)
            {
                position = newPosition;
                rectangle = new Rectangle((int)newPosition.X, (int)newPosition.Y, Tile, Tile);
            }

            protected override bool HasHitbox => true;
            protected override int HitboxWidth => Tile;
            protected override int HitboxHeight => Tile;

            public void Step(Map.Map map) => Movement.Move(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f)), this, map);
        }

        /// <summary>'#' is a block, and the digits are slopes with that rotation: 0 and 2 look like /, 1 and 3 like \.</summary>
        private static Map.Map CreateMap(params string[] rows)
        {
            var map = TestHelper.CreateTestMap(2, 2);
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    if (rows[y][x] == '.') continue;
                    var tile = map.GetTileAt(x, y);
                    tile.TileId = (int)TileType.Dirt;
                    tile.IsOccupied = tile.IsSolid = true;
                    if (rows[y][x] == '#') continue;
                    tile.IsSlope = true;
                    tile.SlopeRotation = rows[y][x] - '0';
                }
            return map;
        }

        private static bool TouchesBlock(Rectangle area, Map.Map map)
        {
            for (int y = area.Top / Tile; y <= (area.Bottom - 1) / Tile; y++)
                for (int x = area.Left / Tile; x <= (area.Right - 1) / Tile; x++)
                    if (map.GetTileAt(x, y)?.IsOccupied == true) return true;
            return false;
        }

        /// <summary>How far a point is from the filled part of the nearest tile.</summary>
        private static float DistanceToGround(Vector2 point, Map.Map map)
        {
            float nearest = float.MaxValue;
            for (int y = (int)point.Y / Tile - 2; y <= (int)point.Y / Tile + 2; y++)
                for (int x = (int)point.X / Tile - 2; x <= (int)point.X / Tile + 2; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (tile == null || !tile.IsOccupied) continue;

                    Vector2 topLeft = new Vector2(x, y) * Tile;
                    var corners = new List<Vector2> { topLeft, topLeft + new Vector2(Tile, 0), topLeft + new Vector2(Tile, Tile), topLeft + new Vector2(0, Tile) };
                    if (tile.IsSlope)
                    {
                        Point filled = SlopeCollisionHelper.GetFilledCorner(tile.SlopeRotation);
                        corners.Remove(topLeft + new Vector2(filled.X > 0 ? 0 : Tile, filled.Y > 0 ? 0 : Tile));
                    }

                    bool isInside = true;
                    for (int i = 0; i < corners.Count; i++)
                    {
                        Vector2 a = corners[i], side = corners[(i + 1) % corners.Count] - a, toPoint = point - a;
                        isInside &= side.X * toPoint.Y - side.Y * toPoint.X >= 0;
                        float along = MathHelper.Clamp(Vector2.Dot(toPoint, side) / side.LengthSquared(), 0, 1);
                        nearest = Math.Min(nearest, Vector2.Distance(toPoint, side * along));
                    }
                    if (isInside) return 0f;
                }
            return nearest;
        }

        [Fact]
        public void ClimbsASlope_AlongTheDiagonal()
        {
            var map = CreateMap(
                "..........",
                "..........",
                "....0#####",
                "##########");
            var snail = new TestSnail(new Vector2(1 * Tile, 2 * Tile));

            int onDiagonal = 0;
            for (int i = 0; i < 120; i++)
            {
                snail.Step(map);
                Assert.True(snail.Degrees is 0 or >= 315, $"{snail.Degrees} degrees");
                if (snail.Degrees != 315) continue;
                onDiagonal++;
                // The line through (4, 3) and (5, 2)
                Assert.Equal(8f, (7 * Tile - snail.Center.X - snail.Center.Y) / MathF.Sqrt(2f), 0.01f);
            }

            Assert.InRange(onDiagonal, 15, 35);
            Assert.Equal(0, snail.Degrees);
            Assert.Equal(1 * Tile, snail.GetPosition().Y, 0.01f);
        }

        [Fact]
        public void GoesDownASlope_AlongTheDiagonal()
        {
            var map = CreateMap(
                "..........",
                "..........",
                "####1.....",
                "##########");
            var snail = new TestSnail(new Vector2(1 * Tile, 1 * Tile));

            int onDiagonal = 0;
            for (int i = 0; i < 120; i++)
            {
                snail.Step(map);
                Assert.InRange(snail.Degrees, 0, 45);
                // It swings around the corner first
                if (snail.Degrees != 45 || snail.Center.X < 4 * Tile + 6) continue;
                onDiagonal++;
                // The line through (4, 2) and (5, 3)
                Assert.Equal(8f, (snail.Center.X - snail.Center.Y - 2 * Tile) / MathF.Sqrt(2f), 0.01f);
            }

            Assert.InRange(onDiagonal, 15, 35);
            Assert.Equal(0, snail.Degrees);
            Assert.Equal(2 * Tile, snail.GetPosition().Y, 0.01f);
        }

        public static readonly TheoryData<string, string[]> Islands = new()
        {
            { "octagon", new[] { "....0##1", "....####", "....####", "....3##2" } },
            { "hills and valleys", new[] { "......01........", "....0####10#1...", "....#########...", "....3##23###2..." } },
            { "stairs", new[] { "......0#1", ".....0###1", "....0#####1", "....3#####2", ".....3###2", "......3#2" } },
            { "diamond", new[] { ".....01", ".....32" } },
            { "sharp tips", new[] { "....0####1", "....######" } },
            { "lone slope 0", new[] { ".....0" } },
            { "lone slope 1", new[] { ".....1" } },
            { "lone slope 2", new[] { ".....2" } },
            { "lone slope 3", new[] { ".....3" } },
            { "slope against a wall", new[] { ".......##", "....##1##", "....#####" } },
            { "wedge", new[] { "........3###", "....########", "....########" } },
        };

        // Room for the snail to be knocked to both sides
        private const int Left = 15;

        private static Map.Map CreateIsland(string[] rows) =>
            CreateMap(Enumerable.Repeat("", 6).Concat(rows.Select(row => new string('.', Left) + row)).ToArray());

        [Theory]
        [MemberData(nameof(Islands))]
        public void CrawlsAllAround_TouchingTheGround(string name, string[] rows)
        {
            var map = CreateIsland(rows);
            // Falls on the island first
            var snail = new TestSnail(new Vector2((Left + 5) * Tile, 3 * Tile));
            for (int i = 0; i < 60; i++) snail.Step(map);

            Vector2 begin = snail.Center;
            Vector2 last = begin;
            bool isAway = false, isBack = false;
            for (int i = 0; i < 60 * 30; i++)
            {
                snail.Step(map);
                string when = $"{name}, frame {i}, at {snail.Center}, {snail.Degrees} degrees";
                // It may squeeze into a wedge
                Assert.True(DistanceToGround(snail.Center, map) is > 5f and < 8.1f, $"{DistanceToGround(snail.Center, map)} from the ground: {when}");
                Assert.True(Vector2.Distance(last, snail.Center) < 2f, $"jumped {Vector2.Distance(last, snail.Center)}: {when}");
                last = snail.Center;
                isAway |= Vector2.Distance(begin, snail.Center) > 1.5f * Tile;
                isBack |= isAway && Vector2.Distance(begin, snail.Center) < 2f;
            }
            Assert.True(isBack, name);
        }

        [Theory]
        [MemberData(nameof(Islands))]
        public void HoldsOnAgain_AfterBeingHit(string name, string[] rows)
        {
            var random = new Random(3);
            for (int run = 0; run < 150; run++)
            {
                var map = CreateIsland(rows);
                for (int x = 0; x < map.TilesWide; x++)
                {
                    var tile = map.GetTileAt(x, 20);
                    tile.TileId = (int)TileType.Dirt;
                    tile.IsOccupied = tile.IsSolid = true;
                }
                var snail = new TestSnail(new Vector2((Left + 5) * Tile, 3 * Tile));
                int crawl = 60 + random.Next(60 * 10);
                for (int i = 0; i < crawl; i++) snail.Step(map);

                float strength = random.Next(1, 6) * 100f;
                Vector2 from = snail.Center;
                snail.velocity += Vector2.Normalize(new Vector2(random.Next(2) * 2 - 1, -0.4f)) * strength;
                for (int i = 0; i < 60 * 3; i++) snail.Step(map);

                string when = $"{name}, run {run}, hit with {strength} at {from}, now at {snail.Center}, {snail.Degrees} degrees";
                Assert.InRange(snail.velocity.Length(), 0f, Speed + 1f);
                Assert.True(DistanceToGround(snail.Center, map) is > 5f and < 8.1f, $"{DistanceToGround(snail.Center, map)} from the ground: {when}");
            }
        }

        [Fact]
        public void SwingsAroundABlock_WithItsFootOnTheCorner()
        {
            var map = CreateMap("", "", "", "", ".....#");
            var snail = new TestSnail(new Vector2(5 * Tile, 3 * Tile));
            var corner = new Vector2(6, 4) * Tile;

            int last = 0, turning = 0;
            for (int i = 0; i < 60 && last < 90; i++)
            {
                snail.Step(map);
                // Never a sudden turn, and nothing before the middle of its foot is on the corner
                Assert.InRange(snail.Degrees - last, 0, 11);
                last = snail.Degrees;
                if (last == 0)
                {
                    Assert.True(snail.Center.X <= corner.X + 1f, $"late: {snail.Center}");
                    continue;
                }
                turning++;
                Assert.Equal(8f, Vector2.Distance(snail.Center, corner), 0.01f);
            }

            Assert.Equal(90, last);
            // A quarter of a circle takes as long as the same way along a flat side
            Assert.InRange(turning, 14, 17);
        }

        [Theory]
        [InlineData("open", "", "", "", "", "...###", "...###", "...###", "", "")]
        [InlineData("gap", "", "", "", "", "...###.###", "...###.###", "...###.###", "...#######", "")]
        public void IsNotStuck_WhenItIsHitWhileTurning(string name, params string[] rows)
        {
            for (int hitAt = 0; hitAt < 40; hitAt++)
                foreach (float strength in new[] { 60f, 150f, 400f, 900f })
                    foreach (int side in new[] { -1, 1 })
                    {
                        var map = CreateMap(rows.Select(row => new string('.', Left) + row).Append(new string('#', 60)).ToArray());
                        var snail = new TestSnail(new Vector2((Left + 4) * Tile + 10, 3 * Tile));
                        for (int i = 0; i < hitAt; i++) snail.Step(map);

                        snail.velocity += Vector2.Normalize(new Vector2(side, -0.4f)) * strength;
                        string when = $"{name}, hit at frame {hitAt} with {side * strength}";
                        for (int i = 0; i < 90; i++)
                        {
                            snail.Step(map);
                            // Only the corner of its hitbox, and only while it turns
                            var body = snail.GetRectangle();
                            if (MathF.Abs(MathF.Sin(2 * snail.Rotation)) > 0.0001f) body.Inflate(-3, -3);
                            Assert.False(TouchesBlock(body, map), $"inside a block at {snail.GetPosition()}, {snail.Degrees} degrees, frame {i}: {when}");
                        }
                        Assert.True(DistanceToGround(snail.Center, map) is > 5f and < 8.1f, $"in the air at {snail.Center}: {when}");
                    }
        }

        [Fact]
        public void Falls_WhenItsCornerIsMined()
        {
            var map = CreateMap("", "", "", "", ".....#", "", "", "", "", "##########");
            var snail = new TestSnail(new Vector2(5 * Tile, 3 * Tile));
            for (int i = 0; i < 60 && snail.Degrees < 40; i++) snail.Step(map);
            Assert.InRange(snail.Degrees, 40, 50);

            map.GetTileAt(5, 4).IsOccupied = false;
            for (int i = 0; i < 60; i++) snail.Step(map);

            Assert.Equal(0, snail.Degrees);
            Assert.Equal(8 * Tile, snail.GetPosition().Y, 0.01f);
        }

        [Fact]
        public void Falls_WhenItsSlopeIsMined()
        {
            var map = CreateMap("", "", "", "", ".....0", "", "", "", "", "##########");
            var snail = new TestSnail(new Vector2(5 * Tile, 2 * Tile));
            for (int i = 0; i < 60 && snail.Degrees != 315; i++) snail.Step(map);
            Assert.Equal(315, snail.Degrees);

            map.GetTileAt(5, 4).IsOccupied = false;
            for (int i = 0; i < 60; i++) snail.Step(map);

            Assert.Equal(0, snail.Degrees);
            Assert.Equal(8 * Tile, snail.GetPosition().Y, 0.01f);
        }
    }
}
