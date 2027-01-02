using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class SlimeTests : IDisposable
    {
        private const int GroundRow = 60;
        private const int Tile = 16;

        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
        private static readonly Rectangle Persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);
        private static readonly Color Night = new Color(64, 76, 122);
        private static readonly Mobs[] Slimes = { Mobs.Slime, Mobs.GreenSlime, Mobs.RedSlime, Mobs.PurpleSlime };
        private static readonly Mobs[] AllSlimes = Slimes.Append(Mobs.SandSlime).Append(Mobs.IceSlime).ToArray();

        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;

        public SlimeTests()
        {
            Global.ReferenceMobs = DataLoader.LoadMobs(DataLoader.LoadItems(null));
        }

        public void Dispose()
        {
            Global.ReferenceMobs = _previousMobs;
        }

        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private static StillPlayer PlayerAt(int column)
        {
            var player = new StillPlayer { IsOnSolidBlock = true };
            player.SetPosition(new Vector2(column * Tile, GroundRow * Tile - 42));
            return player;
        }

        private static ReferenceMob Reference(Mobs mob) => Global.ReferenceMobs[(int)mob];

        private static Map.Map CreateMap(Color light, int groundLevel = GroundRow)
        {
            var map = TestHelper.CreateTestMap(6, 4, groundLevel);
            for (int y = 0; y < map.TilesHigh; y++)
                for (int x = 0; x < map.TilesWide; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (y >= GroundRow)
                    {
                        tile.TileId = (int)TileType.Dirt;
                        tile.IsOccupied = tile.IsSolid = true;
                    }
                    tile.SetColor(light.R, light.G, light.B);
                }
            return map;
        }

        private static GameTime Frame(float seconds) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

        [Fact]
        public void MobIds_MatchTheirPlaceInTheFile()
        {
            foreach (Mobs mob in Enum.GetValues<Mobs>())
            {
                Assert.Equal((int)mob, Reference(mob).Id);
                Assert.Equal(mob.ToString(), Reference(mob).Name.Replace(" ", ""));
            }
        }

        [Fact]
        public void EverySlime_CanAppearOnTheSurface_DayAndNight()
        {
            foreach (Color light in new[] { Color.White, Night })
                foreach (Mobs slime in Slimes)
                {
                    var mobs = new MobManager(CreateMap(light), null, null, new Random(1));
                    Assert.True(Reference(slime).Spawn.Chance > 0);
                    Assert.True(mobs.TryFindSpawnPosition(Reference(slime), Screen, Persistence, out _), $"{slime} in {light}");
                }
        }

        [Fact]
        public void OnlyBlueAndGreenSlimes_AppearBelowLevel3_ExceptInTheVoid()
        {
            var early = new[] { "Slime", "Green Slime", "Void Slime" };
            var slimes = Global.ReferenceMobs.Where(mob => mob.Name.EndsWith("Slime") && mob.Spawn != null).ToList();
            Assert.All(slimes, slime => Assert.Equal(early.Contains(slime.Name) ? 0 : 3, slime.Spawn.MinPlayerLevel));
        }

        [Fact]
        public void TougherSlimes_Appear_OnceThePlayerReachesLevel3()
        {
            var player = PlayerAt(96);
            var mobs = new MobManager(CreateMap(Color.White), player, null, new Random(1));
            bool Appears(Mobs slime) => mobs.TryFindSpawnPosition(Reference(slime), Screen, Persistence, out _);

            for (int level = 1; level <= 3; level++)
            {
                Assert.Equal(level, player.Level);
                Assert.True(Appears(Mobs.Slime));
                Assert.True(Appears(Mobs.GreenSlime));
                Assert.Equal(level == 3, Appears(Mobs.RedSlime));
                Assert.Equal(level == 3, Appears(Mobs.PurpleSlime));
                player.AddExperience(LevelRules.GetExperienceToNext(level));
            }
        }

        [Fact]
        public void Slimes_DontAppearBelowTheSurface()
        {
            // Puts the ground in the caverns
            var mobs = new MobManager(CreateMap(Night, GroundRow - 60), null, null, new Random(1));

            Assert.All(Slimes, slime => Assert.False(mobs.TryFindSpawnPosition(Reference(slime), Screen, Persistence, out _)));
            Assert.True(mobs.TryFindSpawnPosition(Reference(Mobs.Zombie), Screen, Persistence, out _));
        }

        [Fact]
        public void Slimes_LeaveRoomForZombies()
        {
            var everywhere = new Rectangle(-100000, -100000, 200000, 200000);
            var map = CreateMap(Color.White);
            var mobs = new MobManager(map, PlayerAt(96), null, new Random(1));

            // Mobs come and go, so this looks at the most there were at once
            int most = 0;
            for (int i = 0; i < 300; i++)
            {
                mobs.Update(Frame(1f), Screen, everywhere);
                var enemies = mobs.Mobs.Where(mob => mob.MobType == MobType.Enemy).ToList();
                most = Math.Max(most, enemies.Count);
                Assert.All(enemies, mob => Assert.EndsWith("Slime", mob.Name));
            }
            Assert.Equal(Reference(Mobs.Slime).Spawn.MaxEnemies, most);
            Assert.True(most < MobManager.MaxEnemies);

            for (int y = 0; y < GroundRow; y++)
                for (int x = 0; x < map.TilesWide; x++) map.GetTileAt(x, y).SetColor(Night.R, Night.G, Night.B);
            most = 0;
            bool zombies = false;
            for (int i = 0; i < 300; i++)
            {
                mobs.Update(Frame(1f), Screen, everywhere);
                most = Math.Max(most, mobs.Mobs.Count(mob => mob.MobType == MobType.Enemy));
                zombies |= mobs.Mobs.Any(mob => mob.Name == "Zombie");
            }
            Assert.Equal(MobManager.MaxEnemies, most);
            Assert.True(zombies);
        }

        [Fact]
        public void EachSlime_IsRarerAndTougherThanTheLast()
        {
            foreach (var (weaker, stronger) in Slimes.Select(Reference).Zip(Slimes.Skip(1).Select(Reference)))
            {
                Assert.True(stronger.Spawn.Chance < weaker.Spawn.Chance);
                Assert.True(stronger.Health > weaker.Health);
                Assert.True(stronger.AttackPower > weaker.AttackPower);
                Assert.True(stronger.Defense > weaker.Defense);
            }
        }

        [Theory]
        [InlineData(Mobs.Slime, 1.4f)]
        [InlineData(Mobs.GreenSlime, 1.1f)]
        [InlineData(Mobs.RedSlime, 0.8f)]
        [InlineData(Mobs.PurpleSlime, 1.6f)]
        [InlineData(Mobs.SandSlime, 1.5f)]
        [InlineData(Mobs.IceSlime, 1.5f)]
        [InlineData(Mobs.QuartzSlime, 1.2f)]
        public void EachSlime_HopsAtItsOwnPace_AndRestsInBetween(Mobs slime, float interval)
        {
            foreach (int fps in new[] { 30, 60, 240 })
            {
                var map = CreateMap(Color.White);
                var reference = Reference(slime);
                var mob = new MobManager(map, null, null).Spawn(reference, new Vector2(30 * Tile, GroundRow * Tile - reference.HitboxHeight));
                mob.Target = PlayerAt(180);

                var hops = new List<float>();
                bool rested = false;
                for (int i = 0; i < 8 * fps; i++)
                {
                    float before = mob.velocity.Y;
                    mob.Update(Frame(1f / fps), map);
                    if (mob.velocity.Y < -100f && before >= 0f) hops.Add((float)i / fps);
                    rested |= hops.Count > 0 && mob.IsOnSolidBlock && mob.velocity.X == 0f;
                }

                Assert.True(hops.Count >= 4, $"{hops.Count} hops");
                float pace = (hops[^1] - hops[0]) / (hops.Count - 1);
                Assert.InRange(pace, interval - 0.02f, interval + 0.1f); // a frame or two late at 30 fps
                if (slime != Mobs.RedSlime) Assert.Equal(interval - 2 * reference.JumpVelocity / 1000f > 0.5f, rested);
            }
        }

        [Fact]
        public void EverySlime_GetsOverWalls_FromBothSides()
        {
            foreach (Mobs slime in AllSlimes)
                foreach (int height in new[] { 1, 2, 3 })
                    foreach (var (from, to) in new[] { (64, 78), (78, 64) })
                    {
                        var map = CreateMap(Color.White);
                        for (int i = 1; i <= height; i++)
                        {
                            var tile = map.GetTileAt(71, GroundRow - i);
                            tile.TileId = (int)TileType.Dirt;
                            tile.IsOccupied = tile.IsSolid = true;
                        }
                        var player = PlayerAt(to);
                        var reference = Reference(slime);
                        var mob = new MobManager(map, null, null).Spawn(reference, new Vector2(from * Tile, GroundRow * Tile - reference.HitboxHeight));
                        mob.Target = player;

                        bool reached = false;
                        for (int i = 0; i < 60 * 20 && !reached; i++)
                        {
                            mob.Update(Frame(1 / 60f), map);
                            reached = mob.GetRectangle().Intersects(player.GetRectangle());
                        }
                        Assert.True(reached, $"{slime}, {height} high, from {from}: stuck at {mob.GetPosition()}");
                    }
        }

        /// <summary>A lake 20 tiles wide and 5 deep, with its surface 4 pixels under the ground around it.</summary>
        private static Map.Map CreateLake()
        {
            var map = CreateMap(Color.White);
            for (int y = GroundRow; y < GroundRow + 5; y++)
                for (int x = 70; x < 90; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    tile.TileId = (int)TileType.Air;
                    tile.IsOccupied = tile.IsSolid = false;
                    tile.Water = (ushort)(y == GroundRow ? WaterManager.Full * 3 / 4 : WaterManager.Full);
                }
            return map;
        }

        [Fact]
        public void EverySlime_HopsAcrossWater_WithoutGoingUnder()
        {
            foreach (Mobs slime in AllSlimes)
                foreach (int fps in new[] { 20, 60, 240 })
                    foreach (var (from, to) in new[] { (64, 94), (94, 64) })
                    {
                        var map = CreateLake();
                        var reference = Reference(slime);
                        var player = PlayerAt(to);
                        var mob = new MobManager(map, null, null).Spawn(reference, new Vector2(from * Tile, GroundRow * Tile - reference.HitboxHeight));
                        mob.Target = player;

                        bool reached = false, stood = false;
                        for (int i = 0; i < fps * 40 && !reached; i++)
                        {
                            mob.Update(Frame(1f / fps), map);
                            Assert.False(map.IsTouchingWater(mob.GetRectangle(), out _), $"{slime} at {fps} fps went under at {mob.GetPosition()}");
                            stood |= mob.IsOnSolidBlock && mob.GetRectangle().Bottom == GroundRow * Tile + 4;
                            reached = mob.GetRectangle().Intersects(player.GetRectangle());
                        }
                        Assert.True(stood, $"{slime} at {fps} fps never stood on the water");
                        Assert.True(reached, $"{slime} at {fps} fps, from {from}: stuck at {mob.GetPosition()}");
                    }
        }

        [Fact]
        public void Slime_LandsOnWater_FromAnyHeight()
        {
            foreach (int fps in new[] { 20, 60 })
                for (int height = 1; height < 40; height++)
                {
                    var map = CreateLake();
                    var mob = new MobManager(map, null, null).Spawn(Reference(Mobs.Slime), new Vector2(80 * Tile, (GroundRow - height) * Tile - Reference(Mobs.Slime).HitboxHeight));
                    for (int i = 0; i < fps * 4; i++) mob.Update(Frame(1f / fps), map);

                    Assert.Equal(GroundRow * Tile + 4, mob.GetRectangle().Bottom);
                    Assert.True(mob.IsOnSolidBlock);
                }
        }

        [Fact]
        public void Slime_CoveredByWater_FloatsUp()
        {
            var map = CreateLake();
            var mob = new MobManager(map, null, null).Spawn(Reference(Mobs.Slime), new Vector2(80 * Tile, (GroundRow + 5) * Tile - Reference(Mobs.Slime).HitboxHeight));
            for (int i = 0; i < 60 * 2; i++) mob.Update(Frame(1 / 60f), map);

            Assert.Equal(GroundRow * Tile + 4, mob.GetRectangle().Bottom);
            Assert.True(mob.IsOnSolidBlock);
        }

        [Fact]
        public void Slime_FallsWithTheWater_WhenItIsGone()
        {
            var map = CreateLake();
            var mob = new MobManager(map, null, null).Spawn(Reference(Mobs.Slime), new Vector2(80 * Tile, GroundRow * Tile + 4 - Reference(Mobs.Slime).HitboxHeight));
            for (int i = 0; i < 30; i++) mob.Update(Frame(1 / 60f), map);
            Assert.Equal(GroundRow * Tile + 4, mob.GetRectangle().Bottom);

            for (int y = GroundRow; y < GroundRow + 5; y++)
                for (int x = 70; x < 90; x++) map.GetTileAt(x, y).Water = 0;
            for (int i = 0; i < 60 * 2; i++) mob.Update(Frame(1 / 60f), map);
            Assert.Equal((GroundRow + 5) * Tile, mob.GetRectangle().Bottom);
        }

        [Fact]
        public void EverySlime_HopsToThePlayer_AndHurtsThem()
        {
            foreach (Mobs slime in AllSlimes)
            {
                var reference = Reference(slime);
                var player = PlayerAt(96);
                var mobs = new MobManager(CreateMap(Color.White), player, null, new Random(1));
                mobs.Spawn(reference, new Vector2(90 * Tile, GroundRow * Tile - reference.HitboxHeight));

                float highest = 0f;
                // Less than the time without spawns, so there is only this one
                for (int i = 0; i < 60 * 4.5f && player.Health == player.MaxHealth; i++)
                {
                    mobs.Update(Frame(1 / 60f), Screen, Persistence);
                    highest = Math.Max(highest, GroundRow * Tile - mobs.Mobs[0].GetRectangle().Bottom);
                }
                Assert.True(highest > Tile, $"{slime} rose {highest} px");
                Assert.Equal(player.MaxHealth - reference.AttackPower, player.Health);
            }
        }
    }
}
