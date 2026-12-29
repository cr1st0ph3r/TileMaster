using System;
using System.Collections.Generic;
using System.IO;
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
    /// <summary>The first boss, and what is common to all of them.</summary>
    public class GiantSlimeTests : IDisposable
    {
        private const int GroundRow = 60;
        private const int Tile = 16;
        private static readonly GameTime Step = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));
        private static readonly GameTime Second = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1));
        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 40 * Tile, 32 * Tile, 25 * Tile);
        private static readonly Rectangle Persistence = new Rectangle(50 * Tile, 20 * Tile, 92 * Tile, 65 * Tile);
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly Mobs[] Helpers = { Mobs.Slime, Mobs.GreenSlime, Mobs.SandSlime, Mobs.IceSlime };

        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;
        private readonly Map.Map _map = TestHelper.CreateTestMap(6, 4, GroundRow);
        private readonly TestPlayer _player = new TestPlayer { IsOnSolidBlock = true };
        private readonly MobManager _mobs;
        private readonly ReferenceMob _boss;

        public GiantSlimeTests()
        {
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            _boss = Global.ReferenceMobs[(int)Mobs.GiantSlime];
            foreach (var tile in _map.Chunks.SelectMany(chunk => chunk.Tiles))
            {
                if (tile.Y >= GroundRow)
                {
                    tile.TileId = (int)TileType.Dirt;
                    tile.IsOccupied = tile.IsSolid = true;
                }
                tile.SetColor(64, 76, 122); // as at night, so zombies could appear
            }
            PlacePlayer(96);
            _mobs = new MobManager(_map, _player, null, new Random(1));
        }

        public void Dispose() => Global.ReferenceMobs = _previousMobs;

        // Without graphics there is no texture to tell that it has one
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private void PlacePlayer(int column) => _player.SetPosition(new Vector2(column * Tile, GroundRow * Tile - 42));

        private Mob SpawnBoss(int column) => _mobs.Spawn(_boss, new Vector2(column * Tile, GroundRow * Tile - _boss.HitboxHeight));

        private void Run(float seconds, Rectangle screen)
        {
            for (int i = 0; i < seconds * 60; i++) _mobs.Update(Step, screen, Everywhere);
        }

        private float GetJumpHeight(Mobs kind)
        {
            var reference = Global.ReferenceMobs[(int)kind];
            var mob = new MobManager(_map, null, null).Spawn(reference, new Vector2(30 * Tile, GroundRow * Tile - reference.HitboxHeight));
            mob.Target = _player;
            float highest = 0f;
            for (int i = 0; i < 60 * 5; i++)
            {
                mob.Update(Step, _map);
                highest = Math.Max(highest, GroundRow * Tile - mob.GetRectangle().Bottom);
            }
            return highest;
        }

        [Fact]
        public void IsAGreenSlime_WithFourTimesTheSizeAndHealth()
        {
            var green = Global.ReferenceMobs[(int)Mobs.GreenSlime];
            Assert.True(_boss.IsBoss);
            Assert.Null(_boss.Spawn);
            Assert.Equal((green.HitboxWidth * 4, green.HitboxHeight * 4), (_boss.HitboxWidth, _boss.HitboxHeight));
            Assert.Equal(green.Health * 4, _boss.Health);
        }

        [Fact]
        public void JumpsFourTimesAsHigh()
        {
            Assert.InRange(GetJumpHeight(Mobs.GiantSlime) / GetJumpHeight(Mobs.GreenSlime), 3.8f, 4.2f);
        }

        [Theory]
        [InlineData(70)]
        [InlineData(115)]
        public void ReachesThePlayer_FromBothSides_AndHurtsThem(int column)
        {
            SpawnBoss(column);
            for (int i = 0; i < 60 * 7 && _player.Health == _player.MaxHealth; i++) _mobs.Update(Step, Everywhere, Everywhere);
            Assert.Equal(_player.MaxHealth - _boss.AttackPower, _player.Health);
        }

        [Fact]
        public void CallsSlimes_UpToItsLimit_WhichStayAsNormalEnemies()
        {
            PlacePlayer(92); // it touches the player, so it isn't stuck
            var boss = SpawnBoss(90);
            boss.MoveSpeed = 0;
            Run(_boss.Summon.Interval - 0.5f, Screen);
            Assert.Equal(boss, Assert.Single(_mobs.Mobs));

            Run(1f, Screen);
            Assert.InRange(_mobs.Mobs.Count - 1, _boss.Summon.Min, _boss.Summon.Max);

            var kinds = new HashSet<Mobs>();
            for (int i = 0; i < 40; i++)
            {
                Run(_boss.Summon.Interval, Screen);
                var helpers = _mobs.Mobs.Where(mob => mob != boss).ToList();
                Assert.InRange(helpers.Count, 1, _boss.Summon.MaxAlive);
                Assert.All(helpers, mob => Assert.Equal(boss, mob.SummonedBy));
                kinds.UnionWith(helpers.Select(mob => (Mobs)mob.ReferenceId));
                foreach (var mob in helpers.Take(2)) mob.TakeDamage(100000, Vector2.Zero);
            }
            Assert.Equal(Helpers.OrderBy(kind => kind), kinds.OrderBy(kind => kind));

            Run(_boss.Summon.Interval, Screen);
            int left = _mobs.Mobs.Count - 1;
            boss.TakeDamage(100000, Vector2.Zero);
            _mobs.Update(Step, Screen, Everywhere);
            Assert.False(_mobs.IsBossAlive);
            Assert.Equal(left, _mobs.Mobs.Count);
        }

        [Fact]
        public void CallsNobody_WhileItIsOffTheScreen()
        {
            var boss = SpawnBoss(20);
            boss.MoveSpeed = 0;
            // Without a place to come back to
            for (int i = 0; i < 60 * 30; i++) _mobs.Update(Step, new Rectangle(150 * Tile, 40 * Tile, Tile, Tile), new Rectangle(0, 0, 40 * Tile, GroundRow * Tile * 2));
            Assert.All(_mobs.Mobs, mob => Assert.Equal(boss, mob));
        }

        [Fact]
        public void NothingElseAppears_UntilItIsDefeated()
        {
            var boss = SpawnBoss(90);
            boss.MoveSpeed = 0;
            for (int i = 0; i < 300; i++)
            {
                _mobs.Update(Second, Screen, Everywhere);
                Assert.True(_mobs.IsBossAlive);
                Assert.All(_mobs.Mobs, mob => Assert.True(mob == boss || mob.SummonedBy == boss, mob.Name));
            }

            boss.TakeDamage(100000, Vector2.Zero);
            var seen = new HashSet<Mob>();
            for (int i = 0; i < 300; i++)
            {
                _mobs.Update(Second, Screen, Everywhere);
                seen.UnionWith(_mobs.Mobs.Where(mob => mob.SummonedBy == null));
            }
            Assert.Contains(seen, mob => mob.Name == "Zombie");
        }

        [Fact]
        public void DefeatOfThePlayer_EndsTheFight()
        {
            SpawnBoss(90);
            _mobs.Clear(); // what the game does when the player respawns
            Assert.False(_mobs.IsBossAlive);
        }

        [Fact]
        public void ComesBack_WhenThePlayerRunsAway()
        {
            // Out of the area where other mobs are removed
            var boss = SpawnBoss(10);
            for (int i = 0; i < 60 * 10; i++) {
                _mobs.Update(Step, Screen, Persistence);
                if (boss.GetPosition().X > 40 * Tile) break;
            }

            Assert.Contains(boss, _mobs.Mobs);
            Assert.False(MobManager.IsOutsidePersistenceArea(boss, Persistence));
            AssertIsAbovePlayerOnScreen(boss);
        }

        [Theory]
        [InlineData(Difficulty.Peaceful, 2)]
        [InlineData(Difficulty.Normal, 4)]
        [InlineData(Difficulty.Hard, 4)]
        public void CalledSlimes_AreNeverMoreThanFour_EvenWithTwoBosses(Difficulty difficulty, int limit)
        {
            _mobs.Difficulty = difficulty;
            PlacePlayer(92);
            var bosses = new[] { SpawnBoss(90), SpawnBoss(91) };
            foreach (var boss in bosses) boss.MoveSpeed = 0;
            int most = 0;
            for (int i = 0; i < 60 * 40; i++)
            {
                _mobs.Update(Step, Everywhere, Everywhere);
                most = Math.Max(most, _mobs.Mobs.Count(mob => mob.SummonedBy != null));
            }
            Assert.Equal(limit, most);

            // Those of a defeated boss still take room
            foreach (var boss in bosses) boss.TakeDamage(100000, Vector2.Zero);
            SpawnBoss(90).MoveSpeed = 0;
            Run(20, Everywhere);
            Assert.Equal(limit, _mobs.Mobs.Count(mob => mob.SummonedBy != null));
        }

        private void Build(int left, int right, int top, int bottom)
        {
            for (int x = left; x <= right; x++)
                for (int y = top; y <= bottom; y++) _map.SetTile(_map.GetTileAt(x, y), (int)TileType.Dirt);
        }

        /// <summary>Runs until the boss reappears somewhere else.</summary>
        /// <returns>How far it moved at once, or null if it never did.</returns>
        private Vector2? WaitForEscape(Mob boss, float seconds)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                Vector2 before = boss.GetPosition();
                _mobs.Update(Step, Screen, Persistence);
                Vector2 moved = boss.GetPosition() - before;
                if (moved.Length() > 5 * Tile) return moved;
            }
            return null;
        }

        private void AssertIsAbovePlayerOnScreen(Mob boss)
        {
            Assert.InRange(boss.GetRectangle().Center.X, Screen.Left, Screen.Right);
            Assert.InRange(boss.GetRectangle().Center.X - _player.GetRectangle().Center.X, -4 * Tile, 4 * Tile);
            Assert.InRange(_player.GetRectangle().Top - boss.GetRectangle().Bottom, 0, (MobManager.BossEscapeTiles + 1) * Tile);
        }

        [Fact]
        public void DodgingItInTheOpen_DoesNotMakeItReappear()
        {
            var boss = SpawnBoss(90);
            for (int i = 0; i < 60 * 40; i++)
            {
                // Now on one side and then on the other, so it stays around the same place
                PlacePlayer(i / 90 % 2 == 0 ? 80 : 108);
                Vector2 before = boss.GetPosition();
                _mobs.Update(Step, Everywhere, Everywhere);
                Assert.True(Vector2.Distance(before, boss.GetPosition()) < 2 * Tile, $"after {i / 60f} s");
            }
        }

        [Fact]
        public void StuckUnderARoof_ReappearsTenBlocksAbove_AndGetsOut()
        {
            // Room for the boss and nothing more, with a roof one block thick
            Build(82, 82, GroundRow - 6, GroundRow - 1);
            Build(90, 90, GroundRow - 6, GroundRow - 1);
            Build(82, 90, GroundRow - 6, GroundRow - 6);
            PlacePlayer(105);
            var boss = SpawnBoss(83);

            Assert.Equal(new Vector2(0, -MobManager.BossEscapeTiles * Tile), WaitForEscape(boss, MobManager.BossStuckTime + 2));

            for (int i = 0; i < 60 * 15 && _player.Health == _player.MaxHealth; i++) _mobs.Update(Step, Screen, Persistence);
            Assert.True(_player.Health < _player.MaxHealth);
        }

        [Fact]
        public void StuckInAPit_ComesBackNearThePlayer_WhenGoingUpDoesNotHelp()
        {
            // Walls higher than it jumps, open at the top
            Build(82, 82, GroundRow - 30, GroundRow - 1);
            Build(90, 90, GroundRow - 30, GroundRow - 1);
            PlacePlayer(105);
            var boss = SpawnBoss(83);

            // It may be in the middle of a jump
            Assert.InRange(WaitForEscape(boss, 7)!.Value.Y, -(MobManager.BossEscapeTiles + 1) * Tile, -(MobManager.BossEscapeTiles - 1) * Tile);
            Assert.NotNull(WaitForEscape(boss, 10));
            AssertIsAbovePlayerOnScreen(boss);
        }

        [Fact]
        public void WhereItDoesNotFitAbove_ComesBackNearThePlayer()
        {
            Build(82, 90, GroundRow - 20, GroundRow - 6);
            Build(82, 82, GroundRow - 6, GroundRow - 1);
            Build(90, 90, GroundRow - 6, GroundRow - 1);
            PlacePlayer(105);
            var boss = SpawnBoss(83);

            Assert.NotNull(WaitForEscape(boss, 12));
            AssertIsAbovePlayerOnScreen(boss);
        }

        [Fact]
        public void ChasingInTheOpen_IsNotBeingStuck()
        {
            PlacePlayer(170);
            var boss = SpawnBoss(20);
            for (int i = 0; i < 60 * 15; i++)
            {
                Vector2 before = boss.GetPosition();
                _mobs.Update(Step, Everywhere, Everywhere);
                Assert.True(Vector2.Distance(before, boss.GetPosition()) < 2 * Tile);
            }
        }

        [Fact]
        public void SlimeTime_DoesNotNeedIt()
        {
            var achievement = Achievement.All.Single(a => a.Id == "SlimeTime");
            Assert.Equal(Global.ReferenceMobs.Count(mob => mob.Family == MobFamily.Slime) - 1, achievement.GetGoal());
            _player.Records.AddDefeat((int)Mobs.GiantSlime);
            Assert.Equal(0, achievement.GetProgress(_player));
        }

        [Theory]
        [InlineData("\"Mobs\": [], \"Interval\": 5, \"MaxAlive\": 3")]
        [InlineData("\"Mobs\": [\"Nobody\"], \"Interval\": 5, \"MaxAlive\": 3")]
        [InlineData("\"Mobs\": [\"Boss\"], \"Interval\": 5, \"MaxAlive\": 3")]
        [InlineData("\"Mobs\": [\"Slime\"], \"Interval\": 0, \"MaxAlive\": 3")]
        [InlineData("\"Mobs\": [\"Slime\"], \"Interval\": 5, \"MaxAlive\": 0")]
        [InlineData("\"Mobs\": [\"Slime\"], \"Interval\": 5, \"MaxAlive\": 3, \"Min\": 2")]
        public void InvalidSummons_AreReported(string summon)
        {
            string json = "[{ \"Name\": \"Slime\" }, { \"Name\": \"Boss\", \"IsBoss\": true, \"Summon\": { " + summon + " } }]";
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseMobs(json, Global.ReferenceItems));
        }
    }
}
