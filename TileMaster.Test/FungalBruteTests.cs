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
    /// <summary>What sets the fungal brute apart. How mobs throw is tested with the evil snowman, and where it appears with the fungal caves.</summary>
    public class FungalBruteTests
    {
        private const int Tile = 16;
        private const int GroundRow = 60;
        private const int BruteX = 20;

        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));
        private static readonly Rectangle Everywhere = new Rectangle(0, 0, 10000, 10000);

        private readonly Map.Map _map = TestHelper.CreateTestMap(6, 4, GroundRow);
        private readonly TestPlayer _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly ProjectileManager _projectiles;
        private readonly List<Projectile> _thrown = new List<Projectile>();
        private readonly List<ReferenceMob> _all;
        private readonly ReferenceMob _reference;

        public FungalBruteTests()
        {
            TestHelper.Initialize();
            _all = DataLoader.LoadMobs(Global.ReferenceItems).ToList();
            _reference = _all[(int)Mobs.FungalBrute];
            for (int x = 0; x < _map.TilesWide; x++)
                for (int y = GroundRow; y < _map.TilesHigh; y++) _map.SetTile(_map.GetTileAt(x, y), (int)TileType.Mud);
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

        /// <summary>A brute on the ground, and the player at some tiles to a side of it.</summary>
        private Mob Place(int distance)
        {
            _player.SetPosition(Vector2.Zero); // it has no size before
            _player.SetPosition(new Vector2((BruteX + distance) * Tile, GroundRow * Tile - _player.GetRectangle().Height));
            return _mobs.Spawn(_reference, new Vector2(BruteX * Tile, GroundRow * Tile - _reference.HitboxHeight));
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
        public void IsTheStrongestAndRarestOfTheFungalCaves_ButNoBoss()
        {
            Assert.False(_reference.IsBoss);
            var others = _all.Where(m => m.MobType == MobType.Enemy && m.Spawn?.Biome == Biome.Fungal && m.Id != _reference.Id).ToList();
            Assert.Equal(3, others.Count);
            foreach (var other in others)
            {
                Assert.True(_reference.Health >= other.Health * 2, other.Name);
                Assert.True(_reference.AttackPower > other.AttackPower, other.Name);
                Assert.True(_reference.Defense > other.Defense, other.Name);
                Assert.True(_reference.Spawn.Chance < other.Spawn.Chance, other.Name);
            }
        }

        [Theory]
        [InlineData(14)]
        [InlineData(-14)]
        public void FromADistance_HitsThePlayerWithAGlob(int distance)
        {
            Place(distance);
            Run(2f);
            Assert.Equal("Amber Glob", Assert.Single(_thrown).AmmunitionItem.Name);
            Assert.Equal(_player.MaxHealth - _reference.Throw.Damage, _player.Health);
            Assert.Empty(_player.Effects);
        }

        [Fact]
        public void UpClose_HitsAndBreaksTheArmor()
        {
            Place(3);
            Run(1f);
            Assert.Empty(_thrown);
            Assert.Equal(_player.MaxHealth - _reference.AttackPower, _player.Health);
            Assert.Contains(StatusEffect.BrokenArmor, _player.Effects.Keys);
        }

        [Fact]
        public void JumpsOverAStepOfThreeTiles()
        {
            for (int x = BruteX + 5; x < _map.TilesWide; x++)
                for (int y = GroundRow - 3; y < GroundRow; y++) _map.SetTile(_map.GetTileAt(x, y), (int)TileType.Mud);
            var brute = Place(30);
            _player.SetPosition(_player.GetPosition() - new Vector2(0, 3 * Tile));
            Run(6f);
            Assert.True(brute.GetPosition().X > (BruteX + 6) * Tile, $"only got to {brute.GetPosition()}");
        }

        [Fact]
        public void AlwaysLeavesFungus()
        {
            for (int i = 0; i < 200; i++)
            {
                _mobs.Spawn(_reference, new Vector2(100, 100)).TakeDamage(1000, Vector2.Zero);
                var fungus = Assert.Single(_mobs.Update(Frame, Everywhere, Everywhere), d => d.Item1.Id == (int)Items.Fungus);
                Assert.InRange(fungus.Item2, 3, 6);
            }
        }
    }
}
