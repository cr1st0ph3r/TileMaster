using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class ZombieTests : IDisposable
    {
        private const int GroundRow = 60;
        private const int ZombieHeight = 48;
        private const int Tile = 16;

        // In the middle of a 6x4 chunk map (192x128 tiles)
        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
        private static readonly Rectangle Persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);
        private static readonly Color Night = new Color(64, 76, 122);

        private readonly GameState _previousState = Game._state;
        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;
        private readonly int _previousGroundLevel = Global.GroundLevel;

        public ZombieTests()
        {
            Game._state = GameState.Running;
            Global.ReferenceMobs = DataLoader.LoadMobs(DataLoader.LoadItems(null));
            // Only zombies appear on their own here. See SlimeTests for the others
            foreach (var mob in Global.ReferenceMobs) if (mob != Zombie) mob.Spawn = null;
        }

        public void Dispose()
        {
            Game._state = _previousState;
            Global.ReferenceMobs = _previousMobs;
            Global.GroundLevel = _previousGroundLevel;
        }

        private static ReferenceMob Zombie => Global.ReferenceMobs[(int)Mobs.Zombie];

        /// <summary>Player with a hitbox but no sprite. Its position is only changed by the tests.</summary>
        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private static StillPlayer PlayerAt(int column, int feetRow)
        {
            var player = new StillPlayer { IsOnSolidBlock = true };
            player.SetPosition(new Vector2(column * Tile, (feetRow + 1) * Tile - 42));
            return player;
        }

        private static Map.Map CreateMap(Color light)
        {
            var map = TestHelper.CreateTestMap(6, 4);
            for (int y = 0; y < Global.MapHeight; y++)
                for (int x = 0; x < Global.MapWidth; x++)
                {
                    if (y >= GroundRow) SetGround(map, x, y);
                    map.GetTileAt(x, y).SetColor(light.R, light.G, light.B);
                }
            return map;
        }

        private static void SetGround(Map.Map map, int x, int y, int slopeRotation = -1)
        {
            CollisionTile tile = map.GetTileAt(x, y);
            tile.TileId = (int)TileType.Dirt;
            tile.IsOccupied = tile.IsSolid = true;
            tile.IsSlope = slopeRotation >= 0;
            tile.SlopeRotation = Math.Max(slopeRotation, 0);
        }

        private static GameTime Frame(float seconds) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

        private static Mob SpawnZombie(MobManager mobs, int column, int feetRow)
            => mobs.Spawn(Zombie, new Vector2(column * Tile, (feetRow + 1) * Tile - ZombieHeight));

        /// <summary>Runs one zombie until it is at the player's column. Returns the highest its feet got above the ground.</summary>
        private static float ChaseUntilReached(Map.Map map, Player player, int startColumn, int framesPerSecond, float maxSeconds = 15f)
        {
            var zombie = SpawnZombie(new MobManager(map, player, null), startColumn, GroundRow - 1);
            zombie.Target = player;
            float highest = 0f;
            for (int i = 0; i < maxSeconds * framesPerSecond; i++)
            {
                zombie.Update(Frame(1f / framesPerSecond), map);
                highest = Math.Max(highest, GroundRow * Tile - (zombie.GetPosition().Y + ZombieHeight));
                if (zombie.GetRectangle().Intersects(player.GetRectangle())) return highest;
            }
            Assert.Fail($"Zombie stuck at {zombie.GetPosition()}, player at {player.GetPosition()}");
            return 0f;
        }

        [Theory]
        [InlineData(60, 100, 30)]
        [InlineData(60, 100, 60)]
        [InlineData(60, 100, 240)]
        [InlineData(100, 60, 60)]
        public void Zombie_WalksToThePlayer_WithoutJumpingOnFlatGround(int from, int to, int fps)
        {
            float highest = ChaseUntilReached(CreateMap(Color.Black), PlayerAt(to, GroundRow - 1), from, fps);
            Assert.True(highest < 1f, $"rose {highest} px");
        }

        /// <summary>Jumping from a slope against a wall, in frames of any length, must not leave the zombie inside the wall or the ground.</summary>
        [Theory]
        [InlineData(60, 80)]
        [InlineData(80, 60)]
        public void Zombie_JumpingFromASlopeNextToAWall_StaysOutOfTheGround(int from, int to)
        {
            var map = CreateMap(Color.Black);
            bool right = to > from;
            SetGround(map, right ? 69 : 71, GroundRow - 1, right ? 0 : 1);
            for (int i = 1; i <= 8; i++) SetGround(map, 70, GroundRow - i);
            var player = PlayerAt(to, GroundRow - 1);

            for (int seed = 0; seed < 40; seed++)
            {
                var random = new Random(seed);
                var zombie = SpawnZombie(new MobManager(map, player, null), right ? 66 : 74, GroundRow - 1);
                zombie.Target = player;
                for (int i = 0; i < 1000; i++)
                {
                    var before = zombie.GetPosition();
                    zombie.Update(Frame(random.Next(4) == 0 ? 0.04f : 1f / 144f), map);
                    var bounds = zombie.GetRectangle();
                    bool outside = right ? bounds.Right <= 70 * Tile + 1 : bounds.Left >= 71 * Tile - 1;
                    Assert.True(outside && bounds.Bottom <= GroundRow * Tile + 1, $"seed {seed}, frame {i}: {before} -> {zombie.GetPosition()}");
                }
            }
        }

        [Theory]
        [InlineData(1, 60, 80)]
        [InlineData(2, 80, 60)]
        [InlineData(3, 60, 80)]
        [InlineData(3, 80, 60)]
        public void Zombie_JumpsOverWalls(int wallHeight, int from, int to)
        {
            foreach (int fps in new[] { 30, 60, 240 })
            {
                var map = CreateMap(Color.Black);
                for (int i = 1; i <= wallHeight; i++) SetGround(map, 70, GroundRow - i);
                ChaseUntilReached(map, PlayerAt(to, GroundRow - 1), from, fps);
            }
        }

        [Theory]
        [InlineData(60, 80)]
        [InlineData(80, 60)]
        public void Zombie_WalksOverSlopes_WithoutJumping(int from, int to)
        {
            foreach (int fps in new[] { 30, 60, 240 })
            {
                // Two tiles high: / at 68-69, flat top at 70, \ at 71-72
                var map = CreateMap(Color.Black);
                SetGround(map, 68, GroundRow - 1, 0);
                for (int x = 69; x <= 71; x++) SetGround(map, x, GroundRow - 1);
                SetGround(map, 72, GroundRow - 1, 1);
                SetGround(map, 69, GroundRow - 2, 0);
                SetGround(map, 70, GroundRow - 2);
                SetGround(map, 71, GroundRow - 2, 1);

                float highest = ChaseUntilReached(map, PlayerAt(to, GroundRow - 1), from, fps);
                Assert.InRange(highest, 2 * Tile - 1, 2 * Tile + 1);
            }
        }

        [Fact]
        public void Zombie_JumpsUpAtAPlayerStandingAbove()
        {
            var map = CreateMap(Color.Black);
            SetGround(map, 70, GroundRow - 4); // floating block, two tiles wide, with the player on top
            SetGround(map, 71, GroundRow - 4);
            var zombie = SpawnZombie(new MobManager(map, null, null), 68, GroundRow - 1);
            zombie.Target = PlayerAt(70, GroundRow - 5);

            bool jumped = false;
            for (int i = 0; i < 120; i++)
            {
                zombie.Update(Frame(1 / 60f), map);
                jumped |= zombie.velocity.Y < -100f;
            }
            Assert.True(jumped);
        }

        [Fact]
        public void Zombie_HurtsThePlayer_OncePerImmunityWindow()
        {
            var map = CreateMap(Color.White);
            var player = PlayerAt(70, GroundRow - 1);
            var mobs = new MobManager(map, player, null);
            SpawnZombie(mobs, 70, GroundRow - 1);

            for (int i = 0; i < 10; i++) mobs.Update(Frame(1 / 60f), Screen, Persistence);

            Assert.Equal(player.MaxHealth - Zombie.AttackPower, player.Health);
            Assert.True(player.velocity.Y < 0, "should be thrown up");
        }

        [Fact]
        public void MobsWithoutAttack_DontHurtThePlayer()
        {
            var player = PlayerAt(70, GroundRow - 1);
            var mobs = new MobManager(CreateMap(Color.White), player, null);
            var harmless = new ReferenceMob { Name = "Harmless", Movement = "Walk", HitboxWidth = 16, HitboxHeight = 16, Health = 5, MobType = MobType.Enemy };
            mobs.Spawn(harmless, player.GetPosition());

            mobs.Update(Frame(1 / 60f), Screen, Persistence);

            Assert.Equal(player.MaxHealth, player.Health);
        }

        [Fact]
        public void Hurt_IsRaisedOncePerHitThatLands()
        {
            var player = PlayerAt(70, GroundRow - 1);
            int count = 0;
            player.Hurt += () => count++;

            player.TakeDamage(10, Vector2.Zero);
            Assert.Equal(1, count);
            player.TakeDamage(10, Vector2.Zero); // still immune
            Assert.Equal(1, count);

            player.Respawn();
            player.TakeDamage(1000, Vector2.Zero); // the last hit is heard too
            Assert.Equal(2, count);
        }

        [Fact]
        public void Respawn_RestoresHealthAndPosition()
        {
            var player = PlayerAt(70, GroundRow - 1);
            player.TakeDamage(1000, Vector2.Zero);
            Assert.Equal(0, player.Health);

            player.Respawn();

            Assert.Equal(player.MaxHealth, player.Health);
            Assert.Equal(Entity.Entity.SpawnPoint, player.GetPosition());
            Assert.False(player.IsImmune);
        }

        [Fact]
        public void Enemies_AppearInTheDark_UpToTheLimit()
        {
            // The player is out of reach, so the zombies are not removed or slowed by anything
            var mobs = new MobManager(CreateMap(Night), PlayerAt(96, GroundRow - 1), null, new Random(1));
            for (int i = 0; i < 300; i++) mobs.Update(Frame(1f), Screen, new Rectangle(-100000, -100000, 200000, 200000));

            Assert.Equal(MobManager.MaxEnemies, mobs.Mobs.Count);
            Assert.All(mobs.Mobs, mob => Assert.Equal("Zombie", mob.Name));
        }

        [Fact]
        public void Enemies_DontAppearInDaylight()
        {
            var mobs = new MobManager(CreateMap(Color.White), PlayerAt(96, GroundRow - 1), null, new Random(1));
            for (int i = 0; i < 300; i++) mobs.Update(Frame(1f), Screen, Persistence);

            Assert.Empty(mobs.Mobs);
        }

        /// <summary>The spawn rule has to match the real colors of the sky, not just the ones used in these tests.</summary>
        [Theory]
        [InlineData("night", true)]
        [InlineData("midnight", true)]
        [InlineData("dawn", false)]
        [InlineData("noon", false)]
        [InlineData("dusk", false)]
        public void Zombies_AppearOnTheSurfaceOnlyAtNight(string time, bool expected)
        {
            DayNightCycle.TryParseTime(time, out float timeOfDay);
            var clock = new DayNightCycle { TimeOfDay = timeOfDay };
            var mobs = new MobManager(CreateMap(clock.Sunlight), null, null, new Random(1));

            Assert.Equal(expected, mobs.TryFindSpawnPosition(Zombie, Screen, Persistence, out _));
        }

        [Fact]
        public void SpawnPositions_AreOffScreen_InsideThePersistenceArea_AndOnTheGround()
        {
            var mobs = new MobManager(CreateMap(Night), null, null, new Random(1));
            for (int i = 0; i < 200; i++)
            {
                if (!mobs.TryFindSpawnPosition(Zombie, Screen, Persistence, out Vector2 position)) continue;

                var bounds = new Rectangle((int)position.X, (int)position.Y, Zombie.HitboxWidth, Zombie.HitboxHeight);
                Assert.False(bounds.Intersects(Screen));
                Assert.True(Persistence.Contains(bounds));
                Assert.Equal(GroundRow * Tile, bounds.Bottom);
            }
        }

        [Fact]
        public void CanSpawnAt_NeedsRoomDarknessGroundAndNoWater()
        {
            var bounds = new Rectangle(70 * Tile, GroundRow * Tile - ZombieHeight, 18, ZombieHeight);
            bool CanSpawn(Action<Map.Map> change, Rectangle where)
            {
                var map = CreateMap(Night);
                change(map);
                return new MobManager(map, null, null).CanSpawnAt(where, Zombie.Spawn.MaxLight);
            }

            Assert.True(CanSpawn(_ => { }, bounds));
            Assert.False(CanSpawn(_ => { }, new Rectangle(bounds.X, bounds.Y - Tile, 18, ZombieHeight)), "in the air");
            Assert.False(CanSpawn(map => SetGround(map, 70, GroundRow - 3), bounds), "low ceiling");
            Assert.False(CanSpawn(map => SetGround(map, 71, GroundRow - 1), bounds), "too narrow");
            Assert.False(CanSpawn(map => map.GetTileAt(70, GroundRow - 1).Water = 1, bounds), "in water");
            Assert.False(CanSpawn(map => map.GetTileAt(70, GroundRow - 2).SetColor(255, 180, 90), bounds), "lit by a torch");
            Assert.False(CanSpawn(map => map.Chunks[map.GetTileAt(70, GroundRow - 1).ChunkId - 1] = null, bounds), "chunk not loaded");
        }

        /// <summary>Runs until just after sunrise, with a zombie on each side of the player and one already off-screen.</summary>
        private static (Map.Map Map, MobManager Mobs, Mob Left, Mob Right) StartSunrise(int groundLevel)
        {
            Global.GroundLevel = groundLevel;
            var map = CreateMap(Color.White);
            map.dayNight.TimeOfDay = DayNightCycle.Sunrise - 0.01f;
            var mobs = new MobManager(map, PlayerAt(96, GroundRow - 1), null);
            var left = SpawnZombie(mobs, 88, GroundRow - 1);
            var right = SpawnZombie(mobs, 104, GroundRow - 1);
            SpawnZombie(mobs, 70, GroundRow - 1);

            mobs.Update(Frame(1 / 60f), Screen, Persistence);
            Assert.Equal(3, mobs.Mobs.Count);
            Assert.True(left.velocity.X > 0 && right.velocity.X < 0, "should chase the player before sunrise");

            map.dayNight.TimeOfDay = DayNightCycle.Sunrise;
            mobs.Update(Frame(1 / 60f), Screen, Persistence);
            return (map, mobs, left, right);
        }

        [Fact]
        public void AtSunrise_SurfaceZombiesLeaveTheScreen_AndDisappear()
        {
            var (_, mobs, left, right) = StartSunrise(GroundRow);
            Assert.Equal(2, mobs.Mobs.Count); // the one off-screen is gone at once

            for (int i = 0; i < 30; i++) mobs.Update(Frame(1 / 60f), Screen, Persistence);
            Assert.True(left.velocity.X < 0 && right.velocity.X > 0, "should walk to the closest side");

            for (int i = 0; i < 60 * 5 && mobs.Mobs.Count > 0; i++)
            {
                Assert.All(mobs.Mobs, mob => Assert.True(mob.OffScreenTime == 0f, "should be removed as soon as it is out of sight"));
                mobs.Update(Frame(1 / 60f), Screen, Persistence);
            }
            Assert.Empty(mobs.Mobs);
        }

        [Fact]
        public void AtSunrise_ZombiesBelowTheSurfaceLayer_KeepChasing()
        {
            var (_, mobs, left, right) = StartSunrise(GroundRow - 60); // puts the zombies in the caverns

            Assert.Equal(3, mobs.Mobs.Count);
            Assert.False(left.IsRetreating || right.IsRetreating);
        }

        [Fact]
        public void AtSunset_ZombiesThatCouldNotLeave_ChaseAgain()
        {
            var (map, mobs, left, _) = StartSunrise(GroundRow);
            Assert.True(left.IsRetreating);

            map.dayNight.TimeOfDay = DayNightCycle.Sunset;
            for (int i = 0; i < 30; i++) mobs.Update(Frame(1 / 60f), Screen, Persistence);

            Assert.False(left.IsRetreating);
            Assert.True(left.velocity.X > 0);
        }

        /// <summary>Otherwise zombies stuck in caves around the screen would use up the limit.</summary>
        [Fact]
        public void EnemiesThatNeverReachTheScreen_AreRemoved()
        {
            var map = CreateMap(Color.White);
            for (int i = 1; i <= 8; i++) SetGround(map, 70, GroundRow - i); // a wall too high to jump over
            var mobs = new MobManager(map, PlayerAt(96, GroundRow - 1), null);
            SpawnZombie(mobs, 60, GroundRow - 1); // stuck behind it
            var reaching = SpawnZombie(mobs, 72, GroundRow - 1);

            for (int i = 0; i < 60 * (MobManager.MaxOffScreenTime + 1); i++) mobs.Update(Frame(1 / 60f), Screen, Persistence);

            Assert.Same(reaching, Assert.Single(mobs.Mobs));
        }

        [Fact]
        public void OneInTwentyZombies_CarriesATorch()
        {
            var mobs = new MobManager(CreateMap(Night), null, null, new Random(1));
            for (int i = 0; i < 10000; i++) SpawnZombie(mobs, 70, GroundRow - 1);

            var carriers = mobs.Mobs.Where(mob => mob.HeldItem != null).ToList();
            Assert.InRange(carriers.Count, 400, 600);
            Assert.All(carriers, mob => Assert.Equal("Torch", mob.HeldItem.Name));
            Assert.Equal(carriers.Count, mobs.GetLights().Count);
        }

        [Fact]
        public void CarriedTorch_LightsTheWay_AndLeavesTheDarkBehind()
        {
            var map = CreateMap(Color.Black);
            var mobs = new MobManager(map, null, null);
            var zombie = mobs.Spawn(Zombie, new Vector2(60 * Tile, GroundRow * Tile - ZombieHeight), holdsItem: true);
            zombie.Target = PlayerAt(110, GroundRow - 1);
            int LightAt(int column) => map.GetTileAt(column, GroundRow - 2).GetLight().R;
            void ComputeLight() => map.tileShadeMgr.ComputeLighting(
                new Rectangle(0, 0, Global.MapWidth, Global.MapHeight), Layer.Caverns, 0, Color.Black, mobs.GetLights());

            ComputeLight();
            Assert.True(LightAt(60) > 200, "lit where it starts");
            Assert.Equal(0, LightAt(100));

            for (int i = 0; i < 60 * 15 && zombie.GetPosition().X < 100 * Tile; i++) zombie.Update(Frame(1 / 60f), map);
            ComputeLight();
            Assert.True(LightAt(100) > 200, "lit where it went");
            Assert.Equal(0, LightAt(60));
        }

        [Fact]
        public void CarriedTorch_DoesNotShineThroughTheWallItIsPressedAgainst()
        {
            var map = CreateMap(Color.Black);
            for (int y = 0; y < GroundRow; y++) SetGround(map, 70, y);
            var mobs = new MobManager(map, null, null);
            var zombie = mobs.Spawn(Zombie, new Vector2(70 * Tile - Zombie.HitboxWidth, GroundRow * Tile - ZombieHeight), holdsItem: true);

            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, Global.MapWidth, Global.MapHeight), Layer.Caverns, 0, Color.Black, mobs.GetLights());

            Assert.True(map.GetTileAt(69, GroundRow - 2).GetLight().R > 200);
            Assert.Equal(0, map.GetTileAt(71, GroundRow - 2).GetLight().R);
        }

        [Fact]
        public void DeadMobs_AreRemoved()
        {
            var mobs = new MobManager(CreateMap(Color.White), PlayerAt(96, GroundRow - 1), null);
            var zombie = SpawnZombie(mobs, 70, GroundRow - 1);
            zombie.TakeDamage(1000, Vector2.Zero);

            mobs.Update(Frame(1 / 60f), Screen, Persistence);

            Assert.Empty(mobs.Mobs);
        }
    }
}
