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
    /// <summary>Uses the save file, so it must not run at the same time as other tests that do. See <see cref="SaveDataManager"/>.</summary>
    public class LevelTests
    {
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new Player();
        private readonly MobManager _mobs;

        public LevelTests() => _mobs = new MobManager(_map, _player, null, new Random(1));

        private static ReferenceMob Reference(Mobs mob) => DataLoader.LoadMobs(Global.ReferenceItems)[(int)mob];

        private static Mob Create(Mobs mob, int level)
        {
            var created = new Mob();
            created.Load(null, new Vector2(100, 100), Reference(mob), level);
            return created;
        }

        [Fact]
        public void Experience_GivesLevels_AndTheirHealth()
        {
            int gained = 0, reached = 0;
            _player.ExperienceGained += amount => gained += amount;
            _player.LevelReached += () => reached++;
            _player.TakeDamage(40, Vector2.Zero);

            _player.AddExperience(99);
            Assert.Equal((1, 99, 100, 60, 0), (_player.Level, _player.Experience, _player.MaxHealth, _player.Health, reached));
            _player.AddExperience(1);
            Assert.Equal((2, 0, 103, 63, 1), (_player.Level, _player.Experience, _player.MaxHealth, _player.Health, reached));
            // Two at once: 200 and 300
            _player.AddExperience(510);
            Assert.Equal((4, 10, 109, 69, 2), (_player.Level, _player.Experience, _player.MaxHealth, _player.Health, reached));
            Assert.Equal(610, gained);
        }

        [Fact]
        public void LastLevel_IsNotPassed()
        {
            _player.AddExperience(10_000_000);
            _player.AddExperience(50);
            Assert.Equal((LevelRules.MaxLevel, 0), (_player.Level, _player.Experience));
        }

        [Fact]
        public void DeadPlayer_IsNotRevivedByALevel()
        {
            _player.TakeDamage(1000, Vector2.Zero);
            _player.AddExperience(100);
            Assert.Equal((2, 0), (_player.Level, _player.Health));
        }

        [Theory]
        [InlineData(1, 30, 14)]
        [InlineData(10, 52, 20)]
        public void Levels_MakeMobsStronger_ButNotTheirDefense(int level, int health, int attack)
        {
            var zombie = Create(Mobs.Zombie, level);
            Assert.Equal((health, health, attack), (zombie.Health, zombie.MaxHealth, zombie.AttackPower));
            Assert.Equal(Create(Mobs.PurpleSlime, 1).Defense, Create(Mobs.PurpleSlime, level).Defense);
        }

        [Theory]
        [InlineData(1, Layer.Surface, Difficulty.Normal, 1, 2)]
        [InlineData(5, Layer.Surface, Difficulty.Normal, 4, 6)]
        [InlineData(20, Layer.Surface, Difficulty.Normal, 8, 8)]
        [InlineData(1, Layer.Caverns, Difficulty.Easy, 5, 5)]
        [InlineData(20, Layer.Caverns, Difficulty.Normal, 15, 15)]
        [InlineData(1, Layer.Underground, Difficulty.Peaceful, 10, 10)]
        [InlineData(30, Layer.Underworld, Difficulty.Normal, 29, 30)]
        [InlineData(5, Layer.Surface, Difficulty.Hard, 5, 9)]
        [InlineData(20, Layer.Surface, Difficulty.Hard, 9, 11)]
        public void MobLevels_FollowThePlayer_WithinTheLayer(int player, Layer layer, Difficulty difficulty, int lowest, int highest)
        {
            var random = new Random(1);
            var levels = Enumerable.Range(0, 500).Select(_ => LevelRules.PickMobLevel(player, layer, DifficultyRules.Of(difficulty), random)).ToList();
            Assert.Equal((lowest, highest), (levels.Min(), levels.Max()));
        }

        [Fact]
        public void NewMobs_GetTheLevelOfTheirDepth_ButCrittersNone()
        {
            var map = TestHelper.CreateTestMap(2, 8, 20);
            var mobs = new MobManager(map, _player, null, new Random(1));
            int row = Enumerable.Range(0, map.TilesHigh).First(y => map.GetLayer(y) == Layer.Caverns);
            var position = new Vector2(10, row) * Global.TileSize;

            Assert.Equal(5, mobs.PickLevel(Reference(Mobs.Zombie), position));
            Assert.Equal(1, mobs.PickLevel(Reference(Mobs.GlowingSnail), position));
        }

        [Fact]
        public void DefeatedEnemies_GiveExperience_CrittersDoNot()
        {
            _mobs.Spawn(Reference(Mobs.Snail), new Vector2(100, 100)).TakeDamage(1000, Vector2.Zero);
            _mobs.Update(Frame, Everywhere, Everywhere);
            Assert.Equal(0, _player.Experience);

            _mobs.Spawn(Reference(Mobs.Zombie), new Vector2(100, 100)).TakeDamage(1000, Vector2.Zero);
            _mobs.Update(Frame, Everywhere, Everywhere);
            Assert.Equal(30 + 14, _player.Experience);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void MobsKilledByCacti_GiveExperience_OnlyIfThePlayerHurtThem(bool attacked)
        {
            // Cactus everywhere, over a floor
            foreach (var tile in _map.Chunks.SelectMany(c => c.Tiles))
            {
                tile.TileId = (int)TileType.Cactus;
                tile.IsOccupied = tile.IsSolid = tile.Y >= 20;
            }
            var zombie = _mobs.Spawn(Reference(Mobs.Zombie), new Vector2(200, 200));
            if (attacked) zombie.TakeDamage(1, Vector2.Zero);

            for (int i = 0; i < 60 * 60 && _mobs.Mobs.Contains(zombie); i++) _mobs.Update(Frame, Everywhere, Everywhere);

            Assert.DoesNotContain(zombie, _mobs.Mobs);
            Assert.Equal(attacked ? 44 : 0, _player.Experience);
        }

        [Theory]
        [InlineData(1, 72)]
        [InlineData(12, 72)] // 2 levels above it
        [InlineData(14, 43)] // 2 more: 40% less
        [InlineData(30, 7)]
        public void WeakMobs_GiveLessExperience(int playerLevel, int expected)
        {
            Assert.Equal(expected, LevelRules.GetExperience(Create(Mobs.Zombie, 10), playerLevel));
        }

        [Fact]
        public void Level_IsSavedWithThePlayer()
        {
            _player.RestoreLevel(7, 120);
            SaveDataManager.SavePlayerData(_player);
            var data = SaveDataManager.LoadPlayerData();
            Assert.Equal((7, 120), (data.Level, data.Experience));

            var loaded = new Player();
            loaded.RestoreLevel(data.Level!.Value, data.Experience);
            Assert.Equal((118, 118), (loaded.MaxHealth, loaded.Health));
        }

        [Fact]
        public void SetLevelCommand_ChangesIt_WithinTheLimits()
        {
            var commands = new CommandManager(_map, _player, _mobs);
            commands.Run("set fishing 5", Point.Zero);
            commands.Run("set fishing 13", Point.Zero);
            Assert.Equal(5, _player.GetPracticeLevel(SkillTree.Fishing));
            commands.Run("set level 12", Point.Zero);
            Assert.Equal(12, _player.Level);
            commands.Run("set level 31", Point.Zero);
            commands.Run("set level x", Point.Zero);
            Assert.Equal(12, _player.Level);
        }
    }
}
