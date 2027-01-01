using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Coming down twice the height of a jump is a fall: it is heard, and hurts the player but no mob.</summary>
    public class FallTests
    {
        private const int Tile = 16;
        private const int PlayerHeight = 42;
        private const int GroundRow = 60;
        private const int Column = 30;

        private readonly Map.Map _map = TestHelper.CreateTestMap(2, 2);
        private readonly TestPlayer _player = new TestPlayer();
        private readonly List<ReferenceMob> _mobs = DataLoader.LoadMobs(DataLoader.LoadItems(null));
        private int _falls;

        public FallTests()
        {
            SetRow(GroundRow, TileType.Stone);
            _player.Fell += () => _falls++;
        }

        private class TestPlayer : Player
        {
            public TestPlayer()
            {
                var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
            }

            protected override bool HasHitbox => true;
        }

        private static GameTime Frame(int fps) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / fps));

        private void SetRow(int row, TileType type)
        {
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, row), (int)type);
        }

        private void Run(float seconds, int fps = 60, params Keys[] keys)
        {
            for (int i = 0; i < seconds * fps; i++) _player.Update(Frame(fps), _map, new KeyboardState(keys));
        }

        /// <summary>Lets the player stand on a floor this many tiles above the ground.</summary>
        private void StandAbove(int tiles, int fps = 60)
        {
            SetRow(GroundRow - tiles, TileType.Stone);
            _player.Teleport(new Vector2(Column * Tile, (GroundRow - tiles) * Tile - PlayerHeight));
            Run(0.2f, fps);
            Assert.True(_player.IsOnSolidBlock);
        }

        /// <summary>Takes away the floor of <see cref="StandAbove"/>.</summary>
        private void Drop(int tiles, int fps = 60, float seconds = 1.5f)
        {
            SetRow(GroundRow - tiles, TileType.Air);
            Run(seconds, fps);
        }

        [Theory]
        [InlineData(4, 30, 0)]
        [InlineData(7, 30, 0)]
        [InlineData(7, 60, 0)]
        [InlineData(7, 144, 0)]
        [InlineData(8, 30, 16)]
        [InlineData(8, 60, 16)]
        [InlineData(8, 144, 16)]
        [InlineData(20, 60, 40)]
        [InlineData(40, 60, 80)]
        public void Player_LosesHealthForTheHeightOfTheFall(int tiles, int fps, int expected)
        {
            StandAbove(tiles, fps);
            Drop(tiles, fps);

            Assert.Equal(GroundRow * Tile - PlayerHeight, _player.GetPosition().Y, 1f);
            Assert.Equal(expected, _player.MaxHealth - _player.Health);
            Assert.Equal(expected > 0 ? 1 : 0, _falls);
        }

        [Fact]
        public void HighFalls_Kill()
        {
            StandAbove(52);
            Drop(52, seconds: 2f);
            Assert.Equal(0, _player.Health);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(144)]
        public void Jumping_IsNotAFall(int fps)
        {
            StandAbove(3, fps);
            Run(0.5f, fps, Keys.Space);
            Drop(3, fps);
            Assert.Equal(_player.MaxHealth, _player.Health);
            Assert.Equal(0, _falls);
        }

        [Fact]
        public void TheFirstLanding_AfterAppearing_IsNotAFall()
        {
            _player.Respawn(new Vector2(Column * Tile, 20 * Tile));
            Run(2f);
            Assert.True(_player.IsOnSolidBlock);
            Assert.Equal(_player.MaxHealth, _player.Health);
            Assert.Equal(0, _falls);

            // but the next one is
            StandAbove(20);
            Drop(20);
            Assert.Equal(1, _falls);
        }

        [Fact]
        public void Water_BreaksTheFall()
        {
            for (int x = 0; x < _map.TilesWide; x++)
                for (int y = GroundRow - 4; y < GroundRow; y++) _map.GetTileAt(x, y).Water = WaterManager.Full;
            StandAbove(30);
            Drop(30, seconds: 4f);
            Assert.Equal(_player.MaxHealth, _player.Health);
            Assert.Equal(0, _falls);
        }

        [Fact]
        public void ArmorAndRecentHits_DontSoftenTheFall()
        {
            _player.Equipment[0] = new InventoryItem { Item = new Item { Defense = 10 }, Quantity = 1 };
            StandAbove(8);
            _player.TakeDamage(11, Vector2.Zero);
            Drop(8, seconds: 0.62f);
            Assert.Equal(1, _falls);
            Assert.Equal(_player.MaxHealth - 1 - 16, _player.Health);
        }

        /// <summary>However far down a slope goes, running down it is not a fall, although the feet hardly touch it.</summary>
        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(144)]
        public void RunningDownALongSlope_IsNotAFall(int fps)
        {
            for (int i = 0; i < GroundRow - 30; i++)
            {
                for (int y = 30 + i; y < GroundRow; y++) _map.SetTile(_map.GetTileAt(10 + i, y), (int)TileType.Dirt);
                var slope = _map.GetTileAt(10 + i, 30 + i);
                slope.IsSlope = true;
                slope.SlopeRotation = 1;
            }
            for (int x = 5; x < 10; x++) _map.SetTile(_map.GetTileAt(x, 30), (int)TileType.Dirt);
            _player.Teleport(new Vector2(6 * Tile, 30 * Tile - PlayerHeight));
            Run(0.2f, fps);
            Run(2.7f, fps, Keys.D);

            Assert.True(_player.GetPosition().Y > 50 * Tile, $"only got to {_player.GetPosition()}");
            Assert.Equal(0, _falls);
        }

        [Theory]
        [InlineData(Mobs.Zombie, 20, true)]
        [InlineData(Mobs.MinerZombie, 20, true)]
        [InlineData(Mobs.FungalZombie, 20, true)]
        [InlineData(Mobs.FrozenZombie, 20, true)]
        [InlineData(Mobs.RaincoatZombie, 20, true)]
        [InlineData(Mobs.EvilSnowman, 20, true)]
        [InlineData(Mobs.QuartzGuardian, 20, true)]
        [InlineData(Mobs.FungalBrute, 20, true)]
        [InlineData(Mobs.OvergrownZombie, 20, true)]
        [InlineData(Mobs.Treant, 20, true)]
        [InlineData(Mobs.Zombie, 7, false)]
        [InlineData(Mobs.GreenSlime, 20, false)]
        [InlineData(Mobs.Snail, 20, false)]
        public void Mobs_AreNeverHurt_AndOnlyHumanoidsAreHeard(Mobs type, int tiles, bool heard)
        {
            var mobs = new MobManager(_map, null, null);
            int sounds = 0;
            mobs.SoundMade += (_, sound) => { if (sound == Sound.HumanoidFall) sounds++; };
            SetRow(GroundRow - tiles, TileType.Stone);
            var reference = _mobs[(int)type];
            var mob = mobs.Spawn(reference, new Vector2(Column * Tile, (GroundRow - tiles) * Tile - reference.HitboxHeight));
            for (int i = 0; i < 12; i++) mob.Update(Frame(60), _map);
            SetRow(GroundRow - tiles, TileType.Air);
            for (int i = 0; i < 90; i++) mob.Update(Frame(60), _map);

            Assert.True(mob.GetPosition().Y > (GroundRow - 6) * Tile, "should be on the ground");
            Assert.Equal(mob.MaxHealth, mob.Health);
            Assert.Equal(heard ? 1 : 0, sounds);
        }
    }
}
