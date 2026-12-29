using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class EvilSnowmanTests
    {
        private const int Tile = 16;
        private const int GroundRow = 40;
        private const int SnowmanX = 20;
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);

        private readonly Map.Map _map = TestHelper.CreateTestMap(5, 2);
        private readonly Player _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly ProjectileManager _projectiles;
        private readonly List<Projectile> _thrown = new List<Projectile>();
        private readonly ReferenceMob _reference = GetReference(Mobs.EvilSnowman);

        public EvilSnowmanTests()
        {
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, GroundRow), (int)TileType.Snow);
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _projectiles = new ProjectileManager(_map, _player, _mobs.Mobs);
            _mobs.Thrown += _projectiles.Add;
            _mobs.Thrown += _thrown.Add;
        }

        // Without graphics there is no texture to tell that it has one
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private static ReferenceMob GetReference(Mobs type)
        {
            TestHelper.Initialize();
            return DataLoader.LoadMobs(Global.ReferenceItems)[(int)type];
        }

        /// <summary>A snowman on the ground, and the player at some tiles to a side of it.</summary>
        private Mob Place(int distance, int level = 1)
        {
            _player.SetPosition(Vector2.Zero); // it has no size before
            _player.SetPosition(new Vector2((SnowmanX + distance) * Tile, GroundRow * Tile - _player.GetRectangle().Height));
            return _mobs.Spawn(_reference, new Vector2(SnowmanX * Tile, GroundRow * Tile - _reference.HitboxHeight), level: level);
        }

        private void Run(float seconds, Rectangle? screen = null)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                _mobs.Update(Frame, screen ?? Everywhere, Everywhere);
                _projectiles.Update(Frame);
            }
        }

        [Fact]
        public void IsStrongerThanAnyZombieOutsideTheVoidAndTheUnderworld_AndRarer()
        {
            foreach (var zombie in DataLoader.LoadMobs(Global.ReferenceItems).Where(m => m.Family == MobFamily.Zombie && m.Spawn.Biome is not (Biome.Void or Biome.Underworld)))
            {
                Assert.True(_reference.Health > zombie.Health, zombie.Name);
                Assert.True(_reference.AttackPower > zombie.AttackPower, zombie.Name);
                Assert.True(_reference.Defense > zombie.Defense, zombie.Name);
                Assert.True(_reference.Spawn.Chance < zombie.Spawn.Chance, zombie.Name);
            }
        }

        [Theory]
        [InlineData(12)]
        [InlineData(-12)]
        [InlineData(20)]
        public void FromADistance_HitsThePlayerWithASnowball(int distance)
        {
            Place(distance);
            Run(2f);

            var snowball = Assert.Single(_thrown);
            Assert.Equal("Snowball", snowball.AmmunitionItem.Name);
            Assert.Equal(_player.MaxHealth - _reference.Throw.Damage, _player.Health);
            Assert.Empty(_projectiles.Projectiles);
        }

        [Fact]
        public void KeepsThrowing_WithItsInterval()
        {
            // It would reach the player otherwise
            Place(20);
            _mobs.Mobs[0].MoveSpeed = 0;
            Run(_reference.Throw.Interval * 3 - 0.1f);
            Assert.Equal(3, _thrown.Count);
        }

        [Fact]
        public void UpClose_HitsOnContact_AndThrowsNothing()
        {
            Place(3);
            Run(1.5f);
            Assert.Empty(_thrown);
            Assert.Equal(_player.MaxHealth - _reference.AttackPower, _player.Health);
        }

        [Fact]
        public void StandsStillWhileItRaisesTheArm_ThenKeepsComing()
        {
            var snowman = Place(20);
            Run(0.1f);
            Assert.True(snowman.IsThrowing);
            float x = snowman.GetPosition().X;
            Run(Mob.ThrowWindUp - 0.15f);
            Assert.True(snowman.IsThrowing);
            Assert.InRange(snowman.GetPosition().X - x, 0f, 2f);
            Run(1f);
            Assert.False(snowman.IsThrowing);
            Assert.True(snowman.GetPosition().X - x > 2 * Tile);
        }

        [Fact]
        public void AWall_StopsItFromThrowing()
        {
            for (int y = 0; y < GroundRow; y++) _map.SetTile(_map.GetTileAt(SnowmanX + 8, y), (int)TileType.Stone);
            Place(16);
            Run(3f);
            Assert.Empty(_thrown);
        }

        [Fact]
        public void TooFarAway_OrOffScreen_ThrowsNothing()
        {
            Place((int)_reference.Throw.MaxDistance + 5);
            Run(0.5f);
            Assert.Empty(_thrown);

            _mobs.Clear();
            Place(16);
            Run(1f, new Rectangle((SnowmanX + 10) * Tile, 0, 30 * Tile, GroundRow * Tile));
            Assert.Empty(_thrown);
        }

        [Fact]
        public void MovingAway_DodgesTheSnowball()
        {
            Place(16);
            for (int i = 0; i < 120 && _thrown.Count == 0; i++) Run(1 / 60f);
            Assert.Single(_thrown);
            _player.SetPosition(_player.GetPosition() + new Vector2(6 * Tile, 0));
            for (int i = 0; i < 300; i++) _projectiles.Update(Frame);
            Assert.Empty(_projectiles.Projectiles);
            Assert.Equal(_player.MaxHealth, _player.Health);
        }

        [Theory]
        [InlineData(Difficulty.Peaceful, 0)]
        [InlineData(Difficulty.Easy, 6)]
        [InlineData(Difficulty.Normal, 12)]
        [InlineData(Difficulty.Hard, 18)]
        public void Snowballs_FollowTheDifficulty(Difficulty difficulty, int damage)
        {
            _mobs.Difficulty = difficulty;
            Place(16);
            Run(1.5f);
            Assert.Equal(damage > 0 ? 1 : 0, _thrown.Count);
            Assert.Equal(damage, _player.MaxHealth - _player.Health);
        }

        [Fact]
        public void Snowballs_GetStrongerWithTheLevel()
        {
            Place(16, level: 11);
            Run(1f);
            Assert.Equal(LevelRules.GetMobAttack(_reference.Throw.Damage, 11), Assert.Single(_thrown).Damage);
        }

        [Fact]
        public void Snowballs_DoNotHurtOtherMobs()
        {
            Place(16);
            var slime = _mobs.Spawn(GetReference(Mobs.IceSlime), new Vector2((SnowmanX + 1) * Tile, GroundRow * Tile - 40));
            Run(1.5f);
            Assert.NotEmpty(_thrown);
            Assert.Equal(slime.MaxHealth, slime.Health);
        }

        [Fact]
        public void AlwaysLeavesSnow_AndSometimesAFrozenCore()
        {
            const int Count = 1000;
            int snow = 0, cores = 0;
            for (int i = 0; i < Count; i++)
            {
                _mobs.Spawn(_reference, new Vector2(100, 100)).TakeDamage(1000, Vector2.Zero);
                foreach (var (item, quantity, _) in _mobs.Update(Frame, Everywhere, Everywhere))
                {
                    if (item.Id == (int)Items.Snow) { snow++; Assert.InRange(quantity, 3, 6); }
                    if (item.Id == (int)Items.FrozenCore) { cores++; Assert.Equal(1, quantity); }
                }
            }
            Assert.Equal(Count, snow);
            Assert.InRange(cores, 100, 200);
        }

        [Theory]
        [InlineData("\"Damage\": 0, \"Speed\": 1, \"Interval\": 1, \"MinDistance\": 1, \"MaxDistance\": 2")]
        [InlineData("\"Damage\": 1, \"Speed\": 0, \"Interval\": 1, \"MinDistance\": 1, \"MaxDistance\": 2")]
        [InlineData("\"Damage\": 1, \"Speed\": 1, \"Interval\": 0, \"MinDistance\": 1, \"MaxDistance\": 2")]
        [InlineData("\"Damage\": 1, \"Speed\": 1, \"Interval\": 1, \"MinDistance\": 2, \"MaxDistance\": 2")]
        public void WrongThrows_AreReported(string values)
        {
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseMobs("[{ \"Name\": \"X\", \"Throw\": { \"Name\": \"Y\", " + values + " } }]", Global.ReferenceItems));
        }
    }
}
