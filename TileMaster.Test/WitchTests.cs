using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.MobMovement;
using TileMaster.Manager;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The witch of the nightmares, who casts three spells from her broom. The bolts are those of the skeletons that cast.</summary>
    public class WitchTests
    {
        private const int Tile = 16;
        private const int GroundRow = 60;
        private const int PlayerX = 96;
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);

        private readonly Map.Map _map = TestHelper.CreateTestMap(6, 4, 80);
        private readonly TestPlayer _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly List<Projectile> _cast = new List<Projectile>();
        private readonly List<ReferenceMob> _all = DataLoader.LoadMobs(Global.ReferenceItems);

        public WitchTests()
        {
            for (int x = 0; x < _map.TilesWide; x++)
                for (int y = GroundRow; y < _map.TilesHigh; y++) _map.SetTile(_map.GetTileAt(x, y), (int)(y == GroundRow ? TileType.DirtWithGrass : TileType.Dirt));
            foreach (var chunk in _map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(98, 98, 98);
            _map.dayNight.TimeOfDay = 0.9f;
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _mobs.Thrown += _cast.Add;
            _player.SetPosition(Vector2.Zero); // it has no size before
            _player.SetPosition(new Vector2(PlayerX * Tile, GroundRow * Tile - _player.GetRectangle().Height));
        }

        // Without graphics there is no texture to tell that it has one
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private ReferenceMob Witch => _all[(int)Mobs.Witch];

        private Mob Place(int x, int y) => _mobs.Spawn(Witch, new Vector2(x, y) * Tile);

        private void Run(float seconds, Action? afterEach = null)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                _mobs.Update(Frame, Everywhere, Everywhere);
                afterEach?.Invoke();
            }
        }

        [Fact]
        public void She_IsABitStrongerThanTheZombie()
        {
            var zombie = _all[(int)Mobs.Zombie];
            Assert.InRange(Witch.Health, zombie.Health + 1, zombie.Health * 1.5);
            Assert.True(Witch.Defense > zombie.Defense);
            Assert.True(Witch.AttackPower > zombie.AttackPower);
            Assert.All(Witch.AllThrows, bolt => Assert.True(bolt.Damage > zombie.AttackPower));
        }

        [Fact]
        public void She_OnlyAppearsDuringNightmares_OnTheSurface()
        {
            var screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
            var persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);
            bool CanAppear() => Enumerable.Range(0, 30).Any(_ => _mobs.TryFindSpawnPosition(Witch, screen, persistence, out Vector2 _));

            Assert.False(CanAppear());
            _map.events.Start(WorldEvent.Nightmare);
            Assert.True(CanAppear());
            for (int i = 0; i < 50; i++)
            {
                if (_mobs.TryFindSpawnPosition(Witch, screen, persistence, out Vector2 place)) Assert.True(place.Y + Witch.HitboxHeight <= (GroundRow - Broom.MinAltitude) * Tile);
            }
            _map.GroundLevel = -50; // now these are caves
            Assert.False(CanAppear());
            _map.GroundLevel = 80;
            _map.events.End();
            Assert.False(CanAppear());
        }

        [Fact]
        public void She_CastsAllThreeSpells_WhileFlying()
        {
            var witch = Place(PlayerX - 8, GroundRow - 9);
            Run(60f, () => Assert.False(witch.IsOnSolidBlock));

            Assert.InRange(_cast.Count, 15, 24);
            Assert.Equal(new[] { (int)Items.ArcaneTome, (int)Items.FireTome, (int)Items.IceTome }.Order(), _cast.Select(bolt => bolt.AmmunitionItem.Id).Distinct().Order());
            foreach (var bolt in _cast)
            {
                var rule = Witch.AllThrows.Single(thrown => thrown.SpellId == bolt.AmmunitionItem.Id);
                Assert.Equal(rule.Speed, bolt.velocity.Length(), 1f);
            }
        }

        private int GetAltitude(Mob witch, int ground = GroundRow) => ground - (int)Math.Ceiling(witch.GetRectangle().Bottom / (float)Tile);

        /// <summary>Also over a player under a roof, whom she doesn't see.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void She_SweepsFromSideToSide_HighAboveTheGround(bool hasRoof)
        {
            if (hasRoof) for (int x = PlayerX - 3; x <= PlayerX + 3; x++) _map.SetTile(_map.GetTileAt(x, GroundRow - 5), (int)TileType.Stone);
            int top = hasRoof ? GroundRow - 5 : GroundRow;
            var witch = Place(PlayerX - 15, GroundRow - 20);
            Run(5f); // to get there
            float player = _player.GetRectangle().Center.X;
            float left = 0, right = 0, still = 0, lastX = witch.GetPosition().X;
            int turns = 0, side = 0;
            Run(30f, () =>
            {
                float way = (witch.GetRectangle().Center.X - player) / Tile;
                (left, right) = (Math.Min(left, way), Math.Max(right, way));
                if (Math.Abs(way) > 4 && Math.Sign(way) != side) (side, turns) = (Math.Sign(way), turns + 1);
                Assert.InRange(GetAltitude(witch), Broom.MinAltitude, Broom.Altitude + 8);
                if (Math.Abs(way) < 3) Assert.True(GetAltitude(witch, top) >= Broom.MinAltitude);
                still = Math.Abs(witch.GetPosition().X - lastX) < 0.2f ? still + 1 : 0;
                lastX = witch.GetPosition().X;
                Assert.True(still < 30);
            });
            Assert.InRange(left, -14, -5);
            Assert.InRange(right, 5, 14);
            Assert.True(turns >= 8);
        }

        [Fact]
        public void She_ClimbsOverHills()
        {
            // A cliff on each side of the player, one of them higher than she flies
            void Raise(int from, int to, int height)
            {
                for (int x = from; x <= to; x++)
                    for (int y = GroundRow - height; y < GroundRow; y++) _map.SetTile(_map.GetTileAt(x, y), (int)TileType.Stone);
            }
            Raise(PlayerX + 6, PlayerX + 20, 8);
            Raise(PlayerX - 20, PlayerX - 6, 15);
            var witch = Place(PlayerX + 15, GroundRow - 22);
            Run(30f, () =>
            {
                int x = witch.GetRectangle().Center.X / Tile;
                int ground = Enumerable.Range(0, GroundRow + 1).First(y => _map.GetTileAt(x, y).IsOccupied);
                Assert.True(GetAltitude(witch, ground) >= Broom.MinAltitude, $"{GetAltitude(witch, ground)} tiles at {x - PlayerX}");
            });
        }

        [Fact]
        public void She_GoesUp_WhenSheIsTooLow()
        {
            var witch = Place(PlayerX - 8, GroundRow - 3);
            Run(2f);
            Assert.True(GetAltitude(witch) >= Broom.MinAltitude);
        }

        /// <summary>Behind a wall she can't cast, and stays up.</summary>
        [Fact]
        public void She_CastsNothing_ThroughBlocks()
        {
            for (int y = 0; y < GroundRow; y++) _map.SetTile(_map.GetTileAt(PlayerX - 5, y), (int)TileType.Stone);
            var witch = Place(PlayerX - 12, GroundRow - 9);
            Run(10f);
            Assert.Empty(_cast);
            Assert.True(witch.GetRectangle().Right <= (PlayerX - 5) * Tile);
        }

        [Fact]
        public void She_LeavesAtDawn_AndCastsNoMore()
        {
            var witch = Place(PlayerX - 8, GroundRow - 9);
            Run(1f);
            _map.dayNight.TimeOfDay = 0.3f;
            _mobs.Update(Frame, Everywhere, Everywhere);
            Assert.True(witch.IsRetreating);
            _cast.Clear();
            float distance = Math.Abs(witch.GetPosition().X - _player.GetPosition().X);
            Run(5f);
            Assert.Empty(_cast);
            Assert.True(Math.Abs(witch.GetPosition().X - _player.GetPosition().X) > distance + 20 * Tile);
        }

        [Fact]
        public void Almanac_TellsWhenSheComes_AndAllHerSpells()
        {
            var stats = MobDetails.For(Witch, Global.ReferenceItems, Difficulty.Normal, Age.Iron).Stats;
            Assert.Contains("Found: on the surface, during a nightmare", stats);
            foreach (var bolt in Witch.AllThrows) Assert.Contains($"Casts: {bolt.Name} ({bolt.Damage} damage)", stats);
            Assert.Contains("Flies", stats);
        }

        [Theory]
        [InlineData("\"OtherThrows\": [ { \"Name\": \"B\", \"Damage\": 1, \"Speed\": 1, \"Interval\": 1, \"MinDistance\": 1, \"MaxDistance\": 2 } ]", "OtherThrows needs a Throw")]
        [InlineData("\"Throw\": { \"Name\": \"A\", \"Damage\": 1, \"Speed\": 1, \"Interval\": 1, \"MinDistance\": 1, \"MaxDistance\": 2 }, \"OtherThrows\": [ { \"Name\": \"B\", \"Damage\": 0, \"Speed\": 1, \"Interval\": 1, \"MinDistance\": 1, \"MaxDistance\": 2 } ]", "Damage must be above 0")]
        [InlineData("\"Movement\": \"Broom\"", "KeepDistance")]
        public void Mistakes_AreReported(string rules, string problem)
        {
            var error = Assert.Throws<InvalidDataException>(() => DataLoader.ParseMobs($"[ {{ \"Id\": 0, \"Name\": \"Mage\", {rules} }} ]", Global.ReferenceItems));
            Assert.Contains(problem, error.Message);
        }
    }
}
