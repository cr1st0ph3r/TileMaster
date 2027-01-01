using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class DifficultyTests : IDisposable
    {
        private const int GroundRow = 60;
        private const int Tile = 16;
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);

        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;

        public void Dispose()
        {
            Global.ReferenceMobs = _previousMobs;
        }

        /// <summary>Player with a hitbox but no sprite.</summary>
        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private static GameTime Frame(float seconds) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

        private static ReferenceMob CreateReference() =>
            new ReferenceMob { Name = "Test", Movement = "Walk", HitboxWidth = 16, HitboxHeight = 16, Health = 5, MobType = MobType.Enemy };

        private static Map.Map CreateMap()
        {
            var map = TestHelper.CreateTestMap(6, 4);
            for (int y = GroundRow; y < map.TilesHigh; y++)
                for (int x = 0; x < map.TilesWide; x++)
                {
                    CollisionTile tile = map.GetTileAt(x, y);
                    tile.TileId = (int)TileType.Dirt;
                    tile.IsOccupied = tile.IsSolid = true;
                }
            return map;
        }

        [Theory]
        [InlineData(Difficulty.Peaceful, 0)]
        [InlineData(Difficulty.Easy, 7)]
        [InlineData(Difficulty.Normal, 14)]
        [InlineData(Difficulty.Hard, 21)]
        public void Hits_FollowTheDifficulty(Difficulty difficulty, int expected)
        {
            var player = new StillPlayer();
            player.SetPosition(new Vector2(200, 200));
            var reference = CreateReference();
            reference.AttackPower = 14;
            reference.HitDebuff = new HitDebuff { Type = StatusEffect.Frozen, Seconds = 4 };
            var mobs = new MobManager(TestHelper.CreateTestMap(), player, null) { Difficulty = difficulty };
            mobs.Spawn(reference, player.GetPosition());

            mobs.Update(Frame(1 / 60f), Everywhere, Everywhere);

            Assert.Equal(expected, player.MaxHealth - player.Health);
            Assert.Equal(expected > 0, player.IsImmune);
            Assert.Equal(expected > 0, player.Effects.Count > 0);
        }

        [Theory]
        [InlineData(Difficulty.Peaceful, 5, 2)]
        [InlineData(Difficulty.Easy, 5, 4)]
        [InlineData(Difficulty.Normal, 5, 5)]
        [InlineData(Difficulty.Hard, 5, 8)]
        [InlineData(Difficulty.Peaceful, 3, 1)]
        [InlineData(Difficulty.Easy, 3, 2)]
        [InlineData(Difficulty.Normal, 3, 3)]
        [InlineData(Difficulty.Hard, 3, 5)]
        public void Enemies_AppearUpToTheLimitOfTheDifficulty(Difficulty difficulty, int normalLimit, int expected)
        {
            var map = CreateMap();
            var reference = CreateReference();
            reference.Spawn = new MobSpawnRule { Chance = 1f, MaxEnemies = normalLimit };
            Global.ReferenceMobs = new List<ReferenceMob> { reference };
            var mobs = new MobManager(map, new Player(), null, new Random(1)) { Difficulty = difficulty };

            // Few enough that none is removed for being off-screen
            for (int i = 0; i < 100; i++)
            {
                mobs.Update(Frame(1f), Screen, Everywhere);
                foreach (var mob in mobs.Mobs) mob.OffScreenTime = 0f;
            }

            Assert.Equal(expected, mobs.Mobs.Count);
        }

        [Fact]
        public void ForcedEnemyCount_ReplacesTheLimitAndTheChance()
        {
            var map = CreateMap();
            var reference = CreateReference();
            reference.Spawn = new MobSpawnRule { Chance = 0f, MaxEnemies = 1 };
            Global.ReferenceMobs = new List<ReferenceMob> { reference };
            var mobs = new MobManager(map, new Player(), null, new Random(1)) { Difficulty = Difficulty.Peaceful, ForcedEnemyCount = 60 };

            void Run(int seconds)
            {
                for (int i = 0; i < seconds; i++)
                {
                    mobs.Update(Frame(1f), Screen, Everywhere);
                    foreach (var mob in mobs.Mobs) mob.OffScreenTime = 0f;
                }
            }

            Run(30);
            Assert.Equal(60, mobs.EnemyCount);

            // Back to the normal rules
            mobs.Clear();
            mobs.ForcedEnemyCount = null;
            Run(30);
            Assert.Equal(0, mobs.EnemyCount);

            mobs.ForcedEnemyCount = 0;
            reference.Spawn.Chance = 1f;
            Run(30);
            Assert.Equal(0, mobs.EnemyCount);
        }

        [Fact]
        public void Enemies_AppearMoreOften_TheHarderItIs()
        {
            var map = CreateMap();
            var reference = CreateReference();
            reference.Spawn = new MobSpawnRule { Chance = 0.2f };
            Global.ReferenceMobs = new List<ReferenceMob> { reference };

            var counts = Enum.GetValues<Difficulty>().Select(difficulty =>
            {
                var mobs = new MobManager(map, new Player(), null, new Random(1)) { Difficulty = difficulty };
                int count = 0;
                for (int i = 0; i < 4000; i++)
                {
                    mobs.Update(Frame(1f), Screen, Everywhere);
                    count += mobs.Mobs.Count;
                    // Also holds back the next ones for 5 seconds. Always empty, so the limit plays no part
                    if (mobs.Mobs.Count > 0) mobs.Clear();
                }
                return count;
            }).ToList();

            Assert.Equal(counts.Distinct().Order(), counts);
        }

        [Theory]
        [InlineData(Difficulty.Peaceful, 0.2, 1.0)]
        [InlineData(Difficulty.Easy, 0.3, 1.0)]
        [InlineData(Difficulty.Normal, 0.4, 1.0)]
        [InlineData(Difficulty.Hard, 0.6, 1.5)]
        public void Drops_FollowTheDifficulty_ButCertainOnesStayCertain(Difficulty difficulty, double uncertain, double certain)
        {
            const int Count = 4000;
            var reference = CreateReference();
            reference.Drops = new List<MobDrop>
            {
                new MobDrop { ItemId = (int)Items.Wood, Chance = 0.4 },
                new MobDrop { ItemId = (int)Items.Gel }
            };
            var mobs = new MobManager(TestHelper.CreateTestMap(), new Player(), null, new Random(1)) { Difficulty = difficulty };
            int wood = 0, gel = 0;
            for (int i = 0; i < Count; i++)
            {
                mobs.Spawn(reference, new Vector2(100, 100)).TakeDamage(1000, Vector2.Zero);
                var drops = mobs.Update(Frame(0f), Everywhere, Everywhere);
                Assert.Contains(drops, d => d.Item.Name == "Gel");
                wood += drops.Count(d => d.Item.Name == "Wood");
                gel += drops.Count(d => d.Item.Name == "Gel");
            }

            Assert.Equal(uncertain, wood / (double)Count, 0.04);
            Assert.Equal(certain, gel / (double)Count, 0.04);
        }
    }
}
