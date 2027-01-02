using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.MobMovement;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class CritterTests : IDisposable
    {
        private const int GroundRow = 60;
        private const int Tile = 16;

        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
        private static readonly Rectangle Persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);

        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;

        public CritterTests()
        {
            TestHelper.Initialize();
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
        }

        public void Dispose() => Global.ReferenceMobs = _previousMobs;

        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private static ReferenceMob Reference(Mobs mob) => Global.ReferenceMobs[(int)mob];

        private static GameTime Frame(float seconds) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

        private static void Set(Map.Map map, int x, int y, TileType type)
        {
            var tile = map.GetTileAt(x, y);
            tile.TileId = (int)type;
            tile.IsOccupied = tile.IsSolid = type != TileType.Air;
        }

        private static Map.Map CreateMap(Color light, int groundLevel = GroundRow, TileType ground = TileType.Dirt)
        {
            var map = TestHelper.CreateTestMap(6, 4, groundLevel);
            for (int y = 0; y < map.TilesHigh; y++)
                for (int x = 0; x < map.TilesWide; x++)
                {
                    if (y >= GroundRow) Set(map, x, y, ground);
                    map.GetTileAt(x, y).SetColor(light.R, light.G, light.B);
                }
            return map;
        }

        private static bool CanAppear(Mobs mob, Map.Map map) =>
            new MobManager(map, null, null, new Random(1)).TryFindSpawnPosition(Reference(mob), Screen, Persistence, out _);

        [Fact]
        public void Snail_AppearsOnTheSurfaceOfTheForest()
        {
            Assert.True(CanAppear(Mobs.Snail, CreateMap(Color.White)));
            Assert.True(CanAppear(Mobs.Snail, CreateMap(new Color(64, 76, 122))));
            Assert.False(CanAppear(Mobs.Snail, CreateMap(Color.White, ground: TileType.Sand)));
            Assert.False(CanAppear(Mobs.Snail, CreateMap(Color.White, GroundRow - 60)));
        }

        [Fact]
        public void GlowingSnail_AppearsInDarkCaverns_AndGivesLight()
        {
            Assert.True(CanAppear(Mobs.GlowingSnail, CreateMap(Color.Black, GroundRow - 60, TileType.Stone)));
            Assert.False(CanAppear(Mobs.GlowingSnail, CreateMap(Color.White, GroundRow - 60, TileType.Stone)));
            Assert.False(CanAppear(Mobs.GlowingSnail, CreateMap(Color.Black)));

            var mobs = new MobManager(CreateMap(Color.Black), null, null);
            mobs.Spawn(Reference(Mobs.Snail), new Vector2(200, 200));
            Assert.Empty(mobs.GetLights());
            mobs.Spawn(Reference(Mobs.GlowingSnail), new Vector2(200, 200));
            Assert.Single(mobs.GetLights());
        }

        [Fact]
        public void HunterPotion_MakesEnemiesGlow_ButNotCritters()
        {
            var map = CreateMap(Color.Black, GroundRow - 60);
            var player = new StillPlayer();
            var mobs = new MobManager(map, player, null);
            mobs.Spawn(Reference(Mobs.Snail), new Vector2(200, 200));
            mobs.Spawn(Reference(Mobs.Slime), new Vector2(600, 200));
            Assert.Empty(mobs.GetLights());

            player.AddEffect(StatusEffect.Hunter, 1f);
            var light = Assert.Single(mobs.GetLights());
            Assert.Equal((Mob.EnemyGlow, (600 + Reference(Mobs.Slime).HitboxWidth / 2) / Tile), (light.Item, light.X));

            // Red around the enemy, and still dark further away
            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), Layer.Caverns, 0, Color.Black, mobs.GetLights());
            var glow = map.GetTileAt(light.X, light.Y).GetLight();
            Assert.True(glow.R > 100 && glow.R > 2 * glow.B);
            Assert.Equal(0, map.GetTileAt(light.X + 15, light.Y).GetLight().R);
        }

        private static Map.Map CreateMapAt(float time, Weather weather = Weather.Sunny, TileType ground = TileType.Dirt)
        {
            var map = CreateMap(Color.White, ground: ground);
            map.dayNight.TimeOfDay = time;
            map.weather.Restore(weather, 1000f);
            return map;
        }

        private const float Noon = 0.5f;
        private const float Midnight = 0f;

        [Theory]
        [InlineData(Mobs.Butterfly, true, false, false)]
        [InlineData(Mobs.Grasshopper, true, false, false)]
        [InlineData(Mobs.Firefly, false, true, false)]
        [InlineData(Mobs.Worm, false, false, true)]
        public void CrittersOfTheForest_HaveTheirTime(Mobs critter, bool atNoon, bool atNight, bool inTheRain)
        {
            Assert.Equal(atNoon, CanAppear(critter, CreateMapAt(Noon)));
            Assert.Equal(atNight, CanAppear(critter, CreateMapAt(Midnight)));
            Assert.Equal(inTheRain, CanAppear(critter, CreateMapAt(Noon, Weather.Rainy)));
            Assert.False(CanAppear(critter, CreateMapAt(Noon, ground: TileType.Sand)));
        }

        [Fact]
        public void OtherCritters_AppearInTheirPlace()
        {
            Assert.True(CanAppear(Mobs.Scarab, CreateMapAt(Noon, ground: TileType.Sand)));
            Assert.False(CanAppear(Mobs.Scarab, CreateMapAt(Noon)));
            Assert.True(CanAppear(Mobs.FrostMoth, CreateMapAt(Noon, ground: TileType.Snow)));
            Assert.False(CanAppear(Mobs.FrostMoth, CreateMapAt(Noon)));
            Assert.True(CanAppear(Mobs.VoidMoth, CreateMapAt(Noon, ground: TileType.VoidStone)));
            Assert.False(CanAppear(Mobs.VoidMoth, CreateMapAt(Noon)));
            Assert.True(CanAppear(Mobs.CaveCricket, CreateMap(Color.Black, GroundRow - 60, TileType.Stone)));
            Assert.False(CanAppear(Mobs.CaveCricket, CreateMap(Color.White, GroundRow - 60, TileType.Stone)));
            Assert.False(CanAppear(Mobs.CaveCricket, CreateMap(Color.Black)));
        }

        [Fact]
        public void CrittersOfTheDay_AreGoneAtNight_OnceOffTheScreen()
        {
            var map = CreateMapAt(Noon);
            var mobs = new MobManager(map, new StillPlayer(), null, new Random(1));
            var onScreen = mobs.Spawn(Reference(Mobs.Butterfly), new Vector2(95 * Tile, 58 * Tile));
            var offScreen = mobs.Spawn(Reference(Mobs.Butterfly), new Vector2(60 * Tile, 58 * Tile));
            var snail = mobs.Spawn(Reference(Mobs.Snail), new Vector2(60 * Tile, 59 * Tile));

            mobs.Update(Frame(1 / 60f), Screen, Everywhere);
            Assert.Contains(offScreen, mobs.Mobs);

            map.dayNight.TimeOfDay = Midnight;
            mobs.Update(Frame(1 / 60f), Screen, Everywhere);
            Assert.Equal(new[] { onScreen, snail }, mobs.Mobs);
        }

        [Fact]
        public void Firefly_GivesLight()
        {
            var mobs = new MobManager(CreateMap(Color.Black), null, null);
            mobs.Spawn(Reference(Mobs.Firefly), new Vector2(200, 200));
            Assert.Single(mobs.GetLights());
        }

        /// <summary>The ground between two walls, with a pond.</summary>
        private static Map.Map CreatePen()
        {
            var map = CreateMap(Color.White);
            foreach (int x in new[] { 40, 70 })
                for (int y = GroundRow - 20; y < GroundRow; y++) Set(map, x, y, TileType.Dirt);
            for (int x = 60; x < 65; x++)
            {
                Set(map, x, GroundRow, TileType.Air);
                map.GetTileAt(x, GroundRow).Water = WaterManager.Full;
            }
            return map;
        }

        [Theory]
        [InlineData(Mobs.Worm)]
        [InlineData(Mobs.Grasshopper)]
        [InlineData(Mobs.Butterfly)]
        [InlineData(Mobs.Firefly)]
        [InlineData(Mobs.Scarab)]
        [InlineData(Mobs.FrostMoth)]
        [InlineData(Mobs.CaveCricket)]
        [InlineData(Mobs.FungusBeetle)]
        [InlineData(Mobs.VoidMoth)]
        public void Critters_RoamAround_WithoutLeavingTheGroundFarBelow(Mobs critter)
        {
            var map = CreatePen();
            var mob = new MobManager(map, null, null).Spawn(Reference(critter), new Vector2(45 * Tile, GroundRow * Tile - Reference(critter).HitboxHeight));
            bool wentLeft = false, wentRight = false;
            float highest = GroundRow;
            for (int i = 0; i < 60 * 120; i++)
            {
                mob.Update(Frame(1 / 60f), map);
                wentLeft |= mob.velocity.X < -5;
                wentRight |= mob.velocity.X > 5;
                highest = MathF.Min(highest, mob.GetRectangle().Center.Y / (float)Tile);
                Assert.False(TouchesBlock(mob.GetRectangle(), map), $"inside a block at {mob.GetPosition()}, frame {i}");
            }

            Assert.True(wentLeft && wentRight);
            Assert.InRange(mob.GetPosition().X, 41 * Tile, 70 * Tile);
            // A bit more for the turn
            Assert.InRange(highest, GroundRow - Flutter.MaxHeight - 3, GroundRow);
        }

        [Fact]
        public void Flutter_ComesDown_WhenItIsTooHigh()
        {
            var map = CreatePen();
            var mob = new MobManager(map, null, null).Spawn(Reference(Mobs.Butterfly), new Vector2(50 * Tile, (GroundRow - 18) * Tile));
            for (int i = 0; i < 60 * 10; i++) mob.Update(Frame(1 / 60f), map);
            Assert.InRange(mob.GetPosition().Y / Tile, GroundRow - Flutter.MaxHeight - 3, GroundRow);
        }

        [Theory]
        [InlineData(Difficulty.Peaceful)]
        [InlineData(Difficulty.Hard)]
        public void Critters_HaveTheirOwnLimit_AndTakeNoRoomFromEnemies(Difficulty difficulty)
        {
            var critter = Reference(Mobs.Snail);
            critter.Spawn = new MobSpawnRule { Chance = 1f };
            var enemy = Reference(Mobs.Zombie);
            enemy.Spawn = new MobSpawnRule { Chance = 1f };
            Global.ReferenceMobs = new List<ReferenceMob> { critter, enemy };
            var mobs = new MobManager(CreateMap(Color.White), new Player(), null, new Random(1)) { Difficulty = difficulty };

            for (int i = 0; i < 60; i++)
            {
                mobs.Update(Frame(1f), Screen, Everywhere);
                foreach (var mob in mobs.Mobs.Where(m => m.MobType == MobType.Enemy)) mob.OffScreenTime = 0f;
            }

            Assert.Equal(MobManager.MaxCritters, mobs.Mobs.Count(m => m.MobType == MobType.Critter));
            Assert.Equal(DifficultyRules.Of(difficulty).GetEnemyLimit(MobManager.MaxEnemies), mobs.Mobs.Count(m => m.MobType == MobType.Enemy));
        }

        [Fact]
        public void Enemies_DontHurtCritters_NorCrittersThePlayer()
        {
            // The witch never comes down to what is on the ground
            foreach (var enemy in Global.ReferenceMobs.Where(m => m.MobType == MobType.Enemy && m.Movement != "Broom").ToList())
            {
                var player = new StillPlayer();
                player.SetPosition(new Vector2(150 * Tile, GroundRow * Tile - 42));
                // Those that fly would pass over the snails, but not when the player is among them
                if (enemy.Flies) player.SetPosition(new Vector2(64 * Tile, player.GetPosition().Y));
                var mobs = new MobManager(CreateMap(Color.White), player, null) { Difficulty = Difficulty.Hard };
                var snails = Enumerable.Range(0, 10).Select(i => mobs.Spawn(Reference(Mobs.Snail), new Vector2((60 + i) * Tile, (GroundRow - 1) * Tile))).ToList();
                var hunter = mobs.Spawn(enemy, new Vector2(56 * Tile, GroundRow * Tile - enemy.HitboxHeight));

                bool touched = false;
                for (int i = 0; i < 60 * 8; i++)
                {
                    mobs.Update(Frame(1 / 60f), Everywhere, Everywhere);
                    touched |= snails.Any(s => s.GetRectangle().Intersects(hunter.GetRectangle()));
                }
                Assert.True(touched, enemy.Name);
                Assert.All(snails, s => Assert.Equal(s.MaxHealth, s.Health));
            }

            var victim = new StillPlayer();
            victim.SetPosition(new Vector2(200, 200));
            var critters = new MobManager(CreateMap(Color.White), victim, null) { Difficulty = Difficulty.Hard };
            critters.Spawn(Reference(Mobs.Snail), new Vector2(200, 200));
            critters.Update(Frame(1 / 60f), Everywhere, Everywhere);
            Assert.Equal(victim.MaxHealth, victim.Health);
        }

        [Fact]
        public void Arrows_HurtCritters()
        {
            var mobs = new MobManager(CreateMap(Color.White), null, null);
            var snail = mobs.Spawn(Reference(Mobs.Snail), new Vector2(200, 200));
            var arrow = new Projectile(new Item(), new Vector2(180, 206), new Vector2(600, 0), 1000, 5, 1) { Targets = mobs.Mobs };
            for (int i = 0; i < 10; i++) arrow.Update(Frame(1 / 60f), CreateMap(Color.White));

            Assert.Equal(snail.MaxHealth - 3, snail.Health);
        }

        /// <summary>An island with steps, a pit and an overhang, that a snail can crawl all around.</summary>
        private static Map.Map CreateIsland()
        {
            var map = TestHelper.CreateTestMap(3, 2);
            for (int x = 30; x < 50; x++)
                for (int y = 30; y < 36; y++) Set(map, x, y, TileType.Dirt);
            Set(map, 35, 30, TileType.Air);
            Set(map, 36, 30, TileType.Air);
            Set(map, 40, 29, TileType.Dirt);
            Set(map, 44, 29, TileType.Dirt);
            Set(map, 44, 28, TileType.Dirt);
            Set(map, 45, 28, TileType.Dirt);
            Set(map, 40, 36, TileType.Dirt);
            // Catches those that are knocked off
            for (int x = 0; x < map.TilesWide; x++) Set(map, x, 60, TileType.Dirt);
            return map;
        }

        private static bool TouchesBlock(Rectangle area, Map.Map map)
        {
            for (int y = area.Top / Tile; y <= (area.Bottom - 1) / Tile; y++)
                for (int x = area.Left / Tile; x <= (area.Right - 1) / Tile; x++)
                    if (map.GetTileAt(x, y).IsOccupied) return true;
            return false;
        }

        private static int GetDegrees(Mob mob) => ((int)MathF.Round(MathHelper.ToDegrees(mob.Rotation)) + 720) % 360;

        private static void AssertOutsideBlocks(Mob mob, Map.Map map, string when)
        {
            var body = mob.GetRectangle();
            // The hitbox doesn't turn, so a corner of it is in the block that the snail swings around
            if (MathF.Abs(MathF.Sin(2 * mob.Rotation)) > 0.0001f) body.Inflate(-3, -3);
            Assert.False(TouchesBlock(body, map), $"inside a block at {mob.GetPosition()}, {when}");
        }

        [Fact]
        public void Snail_CrawlsAllAroundAnIsland_WithoutFallingOrEnteringBlocks()
        {
            var map = CreateIsland();
            var reference = Reference(Mobs.Snail);
            reference.MoveSpeed = 100; // to go around in less time
            var snail = new MobManager(map, null, null).Spawn(reference, new Vector2(31 * Tile, 29 * Tile));

            var rotations = new HashSet<int>();
            for (int i = 0; i < 60 * 40; i++)
            {
                snail.Update(Frame(1 / 60f), map);
                AssertOutsideBlocks(snail, map, $"frame {i}");
                Assert.InRange(snail.GetPosition().Y, 26 * Tile, 38 * Tile);
                rotations.Add(GetDegrees(snail));
            }
            Assert.Superset(new HashSet<int> { 0, 90, 180, 270 }, rotations);
        }

        [Fact]
        public void Snail_HoldsOnAgain_AfterBeingHitAnywhere()
        {
            var random = new Random(5);
            for (int run = 0; run < 200; run++)
            {
                var map = CreateIsland();
                var reference = Reference(Mobs.Snail);
                reference.MoveSpeed = 100;
                var snail = new MobManager(map, null, null).Spawn(reference, new Vector2(31 * Tile, 29 * Tile));
                int crawl = random.Next(60 * 35);
                for (int i = 0; i < crawl; i++) snail.Update(Frame(1 / 60f), map);

                float strength = random.Next(1, 8) * 150f;
                snail.TakeDamage(1, Vector2.Normalize(new Vector2(random.Next(2) * 2 - 1, -0.4f)) * strength);
                string when = $"run {run}, crawled {crawl}, hit with {strength}";
                for (int i = 0; i < 60 * 3; i++)
                {
                    snail.Update(Frame(1 / 60f), map);
                    AssertOutsideBlocks(snail, map, when);
                }

                // Crawls again, touching a block
                Assert.InRange(snail.velocity.Length(), 0f, 51f);
                var around = snail.GetRectangle();
                around.Inflate(2, 2);
                Assert.True(TouchesBlock(around, map), $"in the air at {snail.GetPosition()}, {when}");
            }
        }
    }
}
