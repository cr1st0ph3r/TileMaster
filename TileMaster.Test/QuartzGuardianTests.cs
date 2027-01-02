using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>What sets the quartz guardian apart. How mobs throw is tested with the evil snowman.</summary>
    public class QuartzGuardianTests
    {
        private const int Tile = 16;
        private const int GroundRow = 60;
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);

        private readonly Map.Map _map = TestHelper.CreateTestMap(6, 4, 0);
        private readonly Player _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly ProjectileManager _projectiles;
        private readonly List<Projectile> _thrown = new List<Projectile>();
        private readonly List<ReferenceMob> _all = DataLoader.LoadMobs(Global.ReferenceItems).ToList();
        private readonly ReferenceMob _guardian;

        public QuartzGuardianTests()
        {
            Global.ReferenceMobs = _all;
            _guardian = _all[(int)Mobs.QuartzGuardian];
            for (int x = 0; x < _map.TilesWide; x++)
                for (int y = GroundRow; y < _map.TilesHigh; y++) _map.SetTile(_map.GetTileAt(x, y), (int)TileType.Quartz);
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

        /// <summary>A guardian on the ground, and the player at some tiles to its right.</summary>
        private void Place(int distance)
        {
            _player.SetPosition(Vector2.Zero); // it has no size before
            _player.SetPosition(new Vector2((80 + distance) * Tile, GroundRow * Tile - _player.GetRectangle().Height));
            _mobs.Spawn(_guardian, new Vector2(80 * Tile, GroundRow * Tile - _guardian.HitboxHeight));
        }

        private void Run(float seconds)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                _mobs.Update(Frame, Everywhere, Everywhere);
                _projectiles.Update(Frame);
            }
        }

        [Fact]
        public void IsTheRarestEnemy_AndTheStrongestOutsideTheVoid()
        {
            foreach (var other in _all.Where(m => m.Id != _guardian.Id && m.MobType == MobType.Enemy && !m.IsBoss))
            {
                Assert.True(_guardian.Spawn.Chance <= other.Spawn.Chance, other.Name);
                if (other.Spawn.Biome == Biome.Void) continue;
                // The treant and the stitched monster come closer than the rest
                Assert.True(_guardian.Health >= other.Health * (other.Id is (int)Mobs.Treant or (int)Mobs.StitchedMonster ? 1.4 : 2), other.Name);
                Assert.True(_guardian.AttackPower > other.AttackPower, other.Name);
                Assert.True(_guardian.Defense > other.Defense, other.Name);
                if (other.Throw != null) Assert.True(_guardian.Throw.Damage > other.Throw.Damage, other.Name);
            }
        }

        [Fact]
        public void FromADistance_ThrowsShards()
        {
            Place(16);
            Run(1.5f);
            Assert.Equal("Quartz Shard", Assert.Single(_thrown).AmmunitionItem.Name);
            Assert.Equal(_player.MaxHealth - _guardian.Throw.Damage, _player.Health);
            Assert.Empty(_player.Effects);
        }

        [Fact]
        public void UpClose_HitsAndBreaksTheArmor()
        {
            Place(3);
            Run(1.5f);
            Assert.Empty(_thrown);
            Assert.Equal(_player.MaxHealth - _guardian.AttackPower, _player.Health);
            Assert.Contains(StatusEffect.BrokenArmor, _player.Effects.Keys);
        }

        [Fact]
        public void OnlyOneIsAliveAtATime()
        {
            foreach (var chunk in _map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(100, 100, 100);
            _player.SetPosition(new Vector2(96 * Tile, 57 * Tile));
            var screen = new Rectangle(36 * Tile, 20 * Tile, 120 * Tile, 60 * Tile);
            var second = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1));
            var seen = new HashSet<Mob>();
            for (int i = 1; i <= 4000; i++)
            {
                _mobs.Update(second, screen, Everywhere);
                var guardians = _mobs.Mobs.Where(m => m.ReferenceId == _guardian.Id).ToList();
                Assert.True(guardians.Count <= 1);
                seen.UnionWith(guardians);
                foreach (var guardian in guardians) guardian.MoveSpeed = 0; // stays off the screen, until it is removed

                // Room for more
                foreach (var mob in _mobs.Mobs.Where(m => m.ReferenceId != _guardian.Id).ToList()) mob.TakeDamage(100000, Vector2.Zero);
            }
            Assert.InRange(seen.Count, 15, 60);
        }

        [Fact]
        public void AlwaysLeavesQuartz_AndOftenTheOtherColorsAndSeeds()
        {
            var counts = new Dictionary<int, int>();
            for (int i = 0; i < 500; i++)
            {
                _mobs.Spawn(_guardian, new Vector2(1000, 500)).TakeDamage(100000, Vector2.Zero);
                foreach (var (item, _, _) in _mobs.Update(Frame, Everywhere, Everywhere)) counts[item.Id] = counts.GetValueOrDefault(item.Id) + 1;
            }
            Assert.Equal(500, counts[(int)Items.Quartz]);
            foreach (var item in new[] { Items.Amethyst, Items.Citrine, Items.CrystalSeed }) Assert.InRange(counts[(int)item], 200, 300);
        }
    }
}
