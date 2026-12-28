using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.MobMovement;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class CaveBatTests
    {
        private const int Tile = 16;
        private const int CeilingRow = 10;
        private const int GroundRow = 40;
        private const float Step = 1 / 60f;
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(Step));
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
        private static readonly Rectangle Persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);

        private readonly Map.Map _map = TestHelper.CreateTestMap(6, 4);
        private readonly Player _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly ReferenceMob _reference;

        public CaveBatTests()
        {
            _reference = DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.CaveBat];
            // A long cave
            for (int x = 0; x < _map.TilesWide; x++)
            {
                Fill(x, CeilingRow);
                Fill(x, GroundRow);
            }
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _player.SetPosition(Vector2.Zero); // it has no size before
        }

        // Without graphics there is no texture to tell that it has a hitbox, nor animations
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

        private void Fill(int x, int y, TileType type = TileType.Stone) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private void PlacePlayer(int x) => _player.SetPosition(new Vector2(x * Tile, GroundRow * Tile - _player.GetRectangle().Height));

        private Mob PlaceBat(int x, int y, bool roosts = false) => _mobs.Spawn(_reference, new Vector2(x, y) * Tile, roosts: roosts);

        private void Run(float seconds, Action? afterEach = null)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                _mobs.Update(Frame, Everywhere, Everywhere);
                afterEach?.Invoke();
            }
        }

        [Fact]
        public void IsTheWeakestEnemy()
        {
            Assert.Equal("Cave Bat", _reference.Name);
            foreach (var enemy in DataLoader.LoadMobs(Global.ReferenceItems).Where(m => m.MobType == MobType.Enemy && m.Id != _reference.Id))
            {
                Assert.True(_reference.Health < enemy.Health, enemy.Name);
                Assert.True(_reference.AttackPower < enemy.AttackPower, enemy.Name);
            }
        }

        [Fact]
        public void FungalBat_IsAStrongerBat_ThatAlsoHangsFromFungalCeilings()
        {
            var fungal = DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.FungalBat];
            Assert.Equal("Fungal Bat", fungal.Name);
            Assert.True(fungal.Health > _reference.Health && fungal.AttackPower > _reference.AttackPower);

            var map = CreateCave(Layer.Caverns, 150);
            bool CanRoost() => new MobManager(map, null, null, new Random(1)).TryFindSpawnPosition(fungal, Screen, Persistence, out _, roosts: true);
            Assert.False(CanRoost());

            foreach (var chunk in map.Chunks)
                foreach (var tile in chunk.Tiles.Where(t => t.IsOccupied)) tile.TileId = (int)(tile.Y == 29 ? TileType.FungalGrass : TileType.Mud);
            Assert.True(CanRoost());
            Assert.True(new MobManager(map, null, null).Spawn(fungal, new Vector2(60, 30) * Tile, roosts: true).IsRoosting);
        }

        [Fact]
        public void NeverStops_AndStaysOutOfTheBlocks()
        {
            PlacePlayer(40);
            var bat = PlaceBat(20, 20);
            float minSpeed = bat.MoveSpeed * Fly.MinSpeedFactor;
            Run(30f, () =>
            {
                Assert.True(bat.velocity.Length() >= minSpeed - 0.01f, $"{bat.velocity}");
                Assert.InRange(bat.GetRectangle().Top, (CeilingRow + 1) * Tile, GroundRow * Tile - bat.GetRectangle().Height);
            });
        }

        [Fact]
        public void WithoutATarget_AlsoKeepsFlying()
        {
            var bat = PlaceBat(20, 20);
            for (int i = 0; i < 1200; i++)
            {
                bat.Update(Frame, _map);
                Assert.True(bat.velocity.Length() >= bat.MoveSpeed * Fly.MinSpeedFactor - 0.01f);
            }
        }

        [Fact]
        public void ToTurnBack_SlowsDownFirst()
        {
            PlacePlayer(10);
            var bat = PlaceBat(40, 25);
            bat.velocity = new Vector2(bat.MoveSpeed, 0f);
            float start = bat.GetPosition().X;

            int frames = 0;
            while (bat.velocity.X > 0)
            {
                float before = bat.velocity.X;
                _mobs.Update(Frame, Everywhere, Everywhere);
                Assert.InRange(before - bat.velocity.X, 0f, bat.MoveSpeed * 0.1f);
                Assert.True(++frames < 120);
            }
            Assert.True(frames > 20, $"{frames} frames");
            Assert.True(bat.GetPosition().X > start + 2 * Tile);

            Run(1f);
            Assert.True(bat.velocity.X < -bat.MoveSpeed / 2);
        }

        [Fact]
        public void HitsThePlayerAgainAndAgain_ButOnlyALittle()
        {
            PlacePlayer(40);
            PlaceBat(25, 25);
            var hits = new List<int>();
            _player.Damaged += (_, damage) => hits.Add(damage);
            // Also the player, or it would be immune forever after the first hit
            Run(12f, () => _player.Update(Frame, _map, new KeyboardState()));

            Assert.True(hits.Count >= 4, $"{hits.Count} hits");
            Assert.All(hits, damage => Assert.InRange(damage, 1, _reference.AttackPower));
        }

        [Fact]
        public void FindsAWayAroundAWall()
        {
            // Open only near the ceiling, and the straight way is far below
            for (int y = CeilingRow + 8; y < GroundRow; y++) Fill(30, y);
            PlacePlayer(36);
            PlaceBat(24, 33);
            Run(60f);
            Assert.True(_player.Health < _player.MaxHealth);
        }

        [Fact]
        public void FliesThroughPlatforms()
        {
            int platform = Global.ReferenceTiles.First(t => t.IsPlatform).TileId;
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, 30), platform);
            PlacePlayer(40);
            var bat = PlaceBat(40, 20);
            float lowest = 0f;
            Run(4f, () => lowest = Math.Max(lowest, bat.GetPosition().Y));
            Assert.True(lowest > 31 * Tile);
        }

        [Fact]
        public void Roosting_WaitsForThePlayer_AndThenNeverStops()
        {
            PlacePlayer(80);
            var bat = PlaceBat(20, CeilingRow + 1, roosts: true);
            var position = bat.GetPosition();
            // Longer than the time after which others that are off-screen are removed
            for (int i = 0; i < (MobManager.MaxOffScreenTime + 2) * 60; i++) _mobs.Update(Frame, new Rectangle(75 * Tile, 20 * Tile, 10 * Tile, 10 * Tile), Everywhere);
            Assert.Contains(bat, _mobs.Mobs);
            Assert.True(bat.IsRoosting);
            Assert.Equal(position, bat.GetPosition());

            _player.SetPosition(position + new Vector2(5 * Tile, 4 * Tile));
            Run(0.5f);
            Assert.False(bat.IsRoosting);
            Assert.NotEqual(position, bat.GetPosition());

            PlacePlayer(80);
            Run(5f, () => Assert.True(!bat.IsRoosting && bat.velocity != Vector2.Zero));
        }

        [Fact]
        public void Roosting_WakesWhenHurt_OrWithoutItsCeiling()
        {
            PlacePlayer(80);
            var hurt = PlaceBat(20, CeilingRow + 1, roosts: true);
            var dropped = PlaceBat(25, CeilingRow + 1, roosts: true);
            var other = PlaceBat(30, CeilingRow + 1, roosts: true);
            hurt.TakeDamage(1, Vector2.Zero);
            _map.SetTile(_map.GetTileAt(25, CeilingRow), (int)TileType.Air);
            Run(0.1f);

            Assert.False(hurt.IsRoosting);
            Assert.False(dropped.IsRoosting);
            Assert.True(other.IsRoosting);
        }

        /// <summary>A trunk on the ground at a column, with a branch to the right that is 5 tiles long.</summary>
        private static void PlaceTree(Map.Map map, int x, int branchRow, int groundRow)
        {
            for (int y = groundRow - 1; y >= branchRow - 2; y--) map.SetTile(map.GetTileAt(x, y), (int)TileType.TreeTrunk);
            for (int i = 1; i <= 5; i++) map.SetTile(map.GetTileAt(x + i, branchRow), (int)TileType.TreeTrunk);
        }

        [Fact]
        public void HangsFromABranch_RightBelowTheWood_UntilItIsCut()
        {
            PlacePlayer(80);
            PlaceTree(_map, 20, 30, GroundRow);
            var bat = PlaceBat(22, 31, roosts: true);
            Assert.Equal(31 * Tile - TreeAutotile.BranchMargin, bat.GetPosition().Y);
            Run(2f);
            Assert.True(bat.IsRoosting);

            _map.SetTile(_map.GetTileAt(22, 30), (int)TileType.Air);
            Run(0.1f);
            Assert.False(bat.IsRoosting);
        }

        [Fact]
        public void AppearsHangingFromBranches_ButNotFromTrunksOrTips()
        {
            var map = TestHelper.CreateTestMap(6, 4);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = 70; y < map.TilesHigh; y++) map.SetTile(map.GetTileAt(x, y), (int)TileType.Dirt);
            foreach (var chunk in map.Chunks)
                foreach (var tile in chunk.Tiles) tile.SetColor(0, 0, 0);
            map.GroundLevel = 70;
            var mobs = new MobManager(map, null, null, new Random(1));
            bool TryFind(out Vector2 position) => mobs.TryFindSpawnPosition(_reference, Screen, Persistence, out position, roosts: true);
            for (int i = 0; i < 20; i++) Assert.False(TryFind(out _));

            for (int x = 54; x < 74; x += 8) PlaceTree(map, x, 60, 70);
            int found = 0;
            for (int i = 0; i < 100; i++)
            {
                if (!TryFind(out Vector2 position)) continue;
                found++;
                Assert.Equal(61 * Tile, position.Y);
                Assert.InRange(((int)position.X / Tile - 54) % 8, 1, 4);
            }
            Assert.True(found > 10, $"{found} found");
        }

        [Fact]
        public void AtDawn_ThoseThatHangFromBranchesAlsoLeave()
        {
            _map.GroundLevel = GroundRow;
            _map.weather.Restore(Weather.Sunny, 1000f);
            _map.dayNight.TimeOfDay = DayNightCycle.Sunrise - 0.01f;
            PlacePlayer(80);
            PlaceTree(_map, 50, 30, GroundRow);
            var mobs = new MobManager(_map, _player, null, new Random(1));
            var bat = mobs.Spawn(_reference, new Vector2(52, 31) * Tile, roosts: true);
            var screen = new Rectangle(44 * Tile, CeilingRow * Tile, 40 * Tile, 32 * Tile);
            mobs.Update(Frame, screen, Everywhere);
            Assert.True(bat.IsRoosting);

            _map.dayNight.TimeOfDay = DayNightCycle.Sunrise;
            mobs.Update(Frame, screen, Everywhere);
            Assert.True(bat.IsRetreating && !bat.IsRoosting);
            for (int i = 0; i < 4.5f * 60; i++) mobs.Update(Frame, screen, Everywhere);
            Assert.Empty(mobs.Mobs);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void StaysOutOfLiquids(bool isLava)
        {
            for (int x = 0; x < _map.TilesWide; x++)
                for (int y = GroundRow - 6; y < GroundRow; y++)
                {
                    var tile = _map.GetTileAt(x, y);
                    tile.Water = WaterManager.Full;
                    tile.IsLava = isLava;
                }
            PlacePlayer(40);
            var bat = PlaceBat(30, 20);
            Run(15f, () => Assert.True(bat.GetRectangle().Bottom <= (GroundRow - 6) * Tile + 1));
            Assert.Equal(bat.MaxHealth, bat.Health);
        }

        /// <summary>Rock with an open cave around the screen, all of it in one layer.</summary>
        private Map.Map CreateCave(Layer layer, byte light)
        {
            var map = TestHelper.CreateTestMap(6, 4);
            foreach (var chunk in map.Chunks)
                foreach (var tile in chunk.Tiles)
                {
                    if (tile.Y < 30 || tile.Y > 75) { tile.TileId = (int)TileType.Stone; tile.IsOccupied = tile.IsSolid = true; }
                    tile.SetColor(light, light, light);
                }
            map.GroundLevel = 30;
            while (map.GetLayer(30) != layer) map.GroundLevel--;
            return map;
        }

        [Theory]
        [InlineData(Layer.Sky, 0, false)]
        [InlineData(Layer.Surface, 0, true)]
        [InlineData(Layer.Surface, 255, false)]
        [InlineData(Layer.Caverns, 0, true)]
        [InlineData(Layer.Underground, 0, true)]
        [InlineData(Layer.Caverns, 255, false)]
        public void AppearsInTheDark_FlyingOrHanging_ButNotInTheSky(Layer layer, byte light, bool appears)
        {
            var map = CreateCave(layer == Layer.Sky ? Layer.Surface : layer, light);
            // The rows of the cave are all in the layer
            if (layer == Layer.Sky) map.GroundLevel = 126;
            if (layer == Layer.Surface) map.GroundLevel = 70;
            if (layer <= Layer.Surface) Assert.True(map.GetLayer(30) == layer && map.GetLayer(75) == layer);
            var mobs = new MobManager(map, null, null, new Random(1));
            bool flew = false;
            for (int i = 0; i < 20; i++)
            {
                bool found = mobs.TryFindSpawnPosition(_reference, Screen, Persistence, out Vector2 flying);
                bool hangs = mobs.TryFindSpawnPosition(_reference, Screen, Persistence, out Vector2 hanging, roosts: true);
                Assert.Equal(appears, found);
                Assert.Equal(appears, hangs);
                if (!appears) continue;

                Assert.False(Screen.Contains(flying) || Screen.Contains(hanging));
                Assert.Equal(30 * Tile, hanging.Y);
                flew |= flying.Y > 30 * Tile && flying.Y < 75 * Tile;
            }
            Assert.Equal(appears, flew);
        }

        [Theory]
        [InlineData(0f, Weather.Sunny, true)]
        [InlineData(0.5f, Weather.Sunny, false)]
        [InlineData(0.5f, Weather.Overcast, false)]
        [InlineData(0.5f, Weather.Rainy, true)]
        public void AppearsUnderTheOpenSky_AtNightOrInTheRain(float time, Weather weather, bool appears)
        {
            var map = TestHelper.CreateTestMap(6, 4);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = 60; y < map.TilesHigh; y++) map.SetTile(map.GetTileAt(x, y), (int)TileType.Dirt);
            map.GroundLevel = 60;
            map.dayNight.TimeOfDay = time;
            map.weather.Restore(weather, 1000f);
            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), Layer.Surface, 0, map.weather.Sunlight);

            var mobs = new MobManager(map, null, null, new Random(1));
            Assert.Equal(appears, mobs.TryFindSpawnPosition(_reference, Screen, Persistence, out _));
        }

        [Fact]
        public void AtDawn_FliesAway_ButThoseThatHangStay()
        {
            _map.GroundLevel = GroundRow;
            _map.weather.Restore(Weather.Sunny, 1000f);
            _map.dayNight.TimeOfDay = DayNightCycle.Sunrise - 0.01f;
            PlacePlayer(60);
            var mobs = new MobManager(_map, _player, null, new Random(1));
            var flying = mobs.Spawn(_reference, new Vector2(55, 25) * Tile);
            var hanging = mobs.Spawn(_reference, new Vector2(80, CeilingRow + 1) * Tile, roosts: true);
            var screen = new Rectangle(44 * Tile, CeilingRow * Tile, 40 * Tile, 32 * Tile);
            mobs.Update(Frame, screen, Everywhere);
            Assert.False(flying.IsRetreating);

            _map.dayNight.TimeOfDay = DayNightCycle.Sunrise;
            mobs.Update(Frame, screen, Everywhere);
            Assert.True(flying.IsRetreating);
            // Before anything else is due to appear
            for (int i = 0; i < 4.5f * 60; i++) mobs.Update(Frame, screen, Everywhere);
            Assert.Equal(new[] { hanging }, mobs.Mobs);
            Assert.False(hanging.IsRetreating);

            _player.SetPosition(hanging.GetPosition() + new Vector2(0, 5 * Tile));
            mobs.Update(Frame, screen, Everywhere);
            Assert.False(hanging.IsRoosting);
        }

        [Fact]
        public void BothKindsAppear_WithinTheirOwnLimits()
        {
            var all = Global.ReferenceMobs;
            try
            {
                Global.ReferenceMobs = new List<ReferenceMob> { _reference };
                var map = CreateCave(Layer.Caverns, 0);
                _player.SetPosition(new Vector2(96, 55) * Tile);
                var mobs = new MobManager(map, _player, null, new Random(1)) { Difficulty = Difficulty.Normal };
                int maxRoosting = 0, maxFlying = 0;
                for (int i = 0; i < 180 * 60; i++)
                {
                    mobs.Update(Frame, Screen, Persistence);
                    maxRoosting = Math.Max(maxRoosting, mobs.Mobs.Count(m => m.IsRoosting));
                    maxFlying = Math.Max(maxFlying, mobs.Mobs.Count(m => !m.IsRoosting));
                }
                Assert.Equal(MobManager.MaxRoosting, maxRoosting);
                Assert.InRange(maxFlying, 1, _reference.Spawn.MaxEnemies + MobManager.MaxRoosting);
            }
            finally
            {
                Global.ReferenceMobs = all;
            }
        }

        [Theory]
        [InlineData("""[{ "Name": "Test", "Movement": "Walk", "Spawn": { "RoostChance": 0.5 } }]""")]
        [InlineData("""[{ "Name": "Test", "Movement": "Fly", "Spawn": { "RoostChance": 2 } }]""")]
        public void WrongRoostChances_AreReported(string json)
        {
            var error = Assert.Throws<InvalidDataException>(() => DataLoader.ParseMobs(json, Global.ReferenceItems));
            Assert.Contains("RoostChance", error.Message);
        }
    }
}
