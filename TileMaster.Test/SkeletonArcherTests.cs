using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>What sets the skeleton archer apart. How mobs throw is tested with the evil snowman, and where it appears with the dungeon.</summary>
    public class SkeletonArcherTests
    {
        private const int Tile = 16;
        private const int GroundRow = 40;
        private const int ArcherX = 20;
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);

        private readonly Map.Map _map = TestHelper.CreateTestMap(5, 2);
        private readonly Player _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly ProjectileManager _projectiles;
        private readonly List<Projectile> _shot = new List<Projectile>();
        private readonly List<Sound?> _hits = new List<Sound?>();
        private readonly List<ReferenceMob> _all;
        private readonly ReferenceMob _archer;

        public SkeletonArcherTests()
        {
            _all = DataLoader.LoadMobs(Global.ReferenceItems).ToList();
            _archer = _all[(int)Mobs.SkeletonArcher];
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, GroundRow), (int)TileType.DungeonBrick);
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _projectiles = new ProjectileManager(_map, _player, _mobs.Mobs);
            _projectiles.Hit += arrow => _hits.Add(SoundManager.GetImpactSound(arrow.AmmunitionItem));
            _mobs.Thrown += _projectiles.Add;
            _mobs.Thrown += _shot.Add;
        }

        // Without graphics there is no texture to tell that it has one
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private Mob Place(int distance)
        {
            _player.SetPosition(Vector2.Zero); // it has no size before
            _player.SetPosition(new Vector2((ArcherX + distance) * Tile, GroundRow * Tile - _player.GetRectangle().Height));
            return _mobs.Spawn(_archer, new Vector2(ArcherX * Tile, GroundRow * Tile - _archer.HitboxHeight));
        }

        private void Run(float seconds)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                _mobs.Update(Frame, Everywhere, Everywhere);
                _projectiles.Update(Frame);
            }
        }

        /// <summary>The corridors of the dungeon are as high as their openings, so the arc of the arrows has to be flat.</summary>
        [Theory]
        [InlineData(5)]
        [InlineData(14)]
        [InlineData(-14)]
        [InlineData(23)]
        public void ShootsThroughACorridor_AndHits(int distance)
        {
            int ceiling = GroundRow - WorldGeneration.DungeonOpening.Size - 1;
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, ceiling), (int)TileType.DungeonBrick);
            Place(distance);
            Run(1.2f);

            Assert.Equal("Bone Arrow", Assert.Single(_shot).AmmunitionItem.Name);
            Assert.Equal(_player.MaxHealth - _archer.Throw.Damage, _player.Health);
            Assert.Equal(Sound.ArrowHit, Assert.Single(_hits));
        }

        private float GetDistance(Mob archer) => Math.Abs(archer.GetRectangle().Center.X - _player.GetRectangle().Center.X) / (float)Tile;

        [Theory]
        [InlineData(4)]
        [InlineData(-4)]
        [InlineData(7)]
        public void TooNear_GoesAway_AndKeepsShooting(int distance)
        {
            var archer = Place(distance);
            // Away from the edge of the map
            float shift = 20 * Tile;
            archer.SetPosition(archer.GetPosition() + new Vector2(shift, 0));
            _player.SetPosition(_player.GetPosition() + new Vector2(shift, 0));
            Run(6f);

            Assert.InRange(GetDistance(archer), _archer.Throw.KeepDistance - 1, _archer.Throw.KeepDistance + 4);
            Assert.InRange(_shot.Count, 3, 4);
            // It stays there
            float x0 = archer.GetPosition().X;
            Run(3f);
            Assert.Equal(x0, archer.GetPosition().X);
        }

        [Fact]
        public void FarEnough_StandsAndShoots()
        {
            var archer = Place(15);
            float x = archer.GetPosition().X;
            Run(5f);
            Assert.Equal(x, archer.GetPosition().X);
            Assert.Equal(3, _shot.Count);
        }

        [Fact]
        public void TooFarAway_ComesCloser()
        {
            var archer = Place(35);
            Run(12f);
            Assert.InRange(GetDistance(archer), _archer.Throw.KeepDistance, _archer.Throw.MaxDistance);
            Assert.NotEmpty(_shot);
        }

        /// <summary>It turns to shoot, instead of jumping against the wall all the time.</summary>
        [Fact]
        public void Cornered_StandsAndShoots()
        {
            for (int y = GroundRow - 8; y < GroundRow; y++) _map.SetTile(_map.GetTileAt(ArcherX - 3, y), (int)TileType.DungeonBrick);
            var archer = Place(5);
            int steps = 0, stepsInTheAir = 0;
            for (int i = 0; i < 60 * 10; i++)
            {
                Run(1 / 60f);
                steps++;
                if (!archer.IsOnSolidBlock) stepsInTheAir++;
            }
            Assert.InRange(_shot.Count, 4, 5);
            Assert.True(stepsInTheAir < steps * 0.4f, $"{stepsInTheAir}/{steps}");
        }

        [Fact]
        public void GoingAway_JumpsOverSteps()
        {
            for (int x = 0; x < ArcherX - 2; x++) _map.SetTile(_map.GetTileAt(x, GroundRow - 1), (int)TileType.DungeonBrick);
            var archer = Place(4);
            Run(5f);
            Assert.True(GetDistance(archer) >= _archer.Throw.KeepDistance - 1);
        }

        [Fact]
        public void Touching_Hurts()
        {
            Place(0);
            Run(0.1f);
            Assert.Equal(_player.MaxHealth - _archer.AttackPower, _player.Health);
        }

        /// <summary>Without a line of sight it looks for the player like the others.</summary>
        [Fact]
        public void BehindAWall_ComesCloser_AndDoesNotShoot()
        {
            for (int y = 0; y < GroundRow; y++) _map.SetTile(_map.GetTileAt(ArcherX + 6, y), (int)TileType.DungeonBrick);
            var archer = Place(9);
            Run(2f);
            Assert.True(GetDistance(archer) < 7);
            Assert.Empty(_shot);
        }

        [Fact]
        public void Arrows_LeaveFromTheBow()
        {
            Place(14);
            _mobs.Thrown += arrow => Assert.Equal(GroundRow * Tile - _archer.HitboxHeight + _archer.Throw.StartY!.Value, arrow.GetPosition().Y);
            Run(0.6f);
            Assert.Single(_shot);
        }

        [Fact]
        public void Arrows_ThatMiss_CannotBePickedUp()
        {
            Place(14);
            Run(Mob.ThrowWindUp + 0.05f);
            Assert.Single(_shot);
            _player.SetPosition(new Vector2((ArcherX + 14) * Tile, 5 * Tile));
            Run(1.5f);

            Assert.Single(_hits);
            Assert.Empty(_projectiles.Projectiles);
            Assert.Empty(_map.pickups.GetItems());
            Assert.Equal(_player.MaxHealth, _player.Health);
        }

        [Fact]
        public void IsWeakerAndSlowerThanTheArmoredOne_ButHitsFromAfar()
        {
            var armored = _all[(int)Mobs.ArmoredSkeleton];
            Assert.True(_archer.Health < armored.Health && _archer.Defense < armored.Defense && _archer.AttackPower < armored.AttackPower && _archer.MoveSpeed < armored.MoveSpeed);
            Assert.True(_archer.Throw.Damage < armored.AttackPower);
            Assert.Equal(armored.Family, _archer.Family);
            Assert.Null(armored.Throw);
        }

        [Fact]
        public void Almanac_TellsThatItShoots()
        {
            var stats = MobDetails.For(_archer, Global.ReferenceItems, Difficulty.Normal, Age.Iron).Stats;
            Assert.Contains("Shoots: Bone Arrow (18 damage)", stats);
        }
    }
}
