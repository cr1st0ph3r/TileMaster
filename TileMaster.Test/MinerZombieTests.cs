using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class MinerZombieTests : IDisposable
    {
        private const int GroundRow = 60;
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));

        private readonly int _previousGroundLevel = Global.GroundLevel;
        private readonly Map.Map _map = TestHelper.CreateTestMap(6, 4);
        private readonly ReferenceMob _miner = DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.MinerZombie];

        public void Dispose() => Global.GroundLevel = _previousGroundLevel;

        private MobManager CreateManager() => new MobManager(_map, new Player(), null, new Random(1));

        [Fact]
        public void EveryMiner_LightsItsWay()
        {
            var mobs = CreateManager();
            for (int i = 0; i < 20; i++) mobs.Spawn(_miner, new Vector2(100, 100));

            Assert.Equal(20, mobs.GetLights().Count);
            Assert.All(mobs.GetLights(), light => Assert.Equal("Mining Helmet", light.Item.Name));
        }

        [Fact]
        public void OneInTwentyMiners_LeavesItsHelmet()
        {
            var mobs = CreateManager();
            int helmets = 0;
            for (int i = 0; i < 4000; i++)
            {
                mobs.Spawn(_miner, new Vector2(100, 100)).TakeDamage(1000, Vector2.Zero);
                helmets += mobs.Update(Frame, Everywhere, Everywhere).Count(d => d.Item.Name == "Mining Helmet");
            }
            Assert.InRange(helmets, 150, 250);
        }

        [Theory]
        [InlineData(Layer.Surface, false)]
        [InlineData(Layer.Caverns, false)]
        [InlineData(Layer.Underground, true)]
        [InlineData(Layer.Underworld, true)]
        public void Miners_OnlyAppearDeepInTheCaves(Layer layer, bool expected)
        {
            for (int y = GroundRow; y < Global.MapHeight; y++)
                for (int x = 0; x < Global.MapWidth; x++)
                {
                    var tile = _map.GetTileAt(x, y);
                    tile.TileId = (int)TileType.Dirt;
                    tile.IsOccupied = tile.IsSolid = true;
                }
            foreach (var chunk in _map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(0, 0, 0);

            // Moves the surface instead of the place, to where the ground of the map is in the layer
            Global.GroundLevel = GroundRow;
            while (Player.GetLayer(GroundRow - 1) != layer) Global.GroundLevel--;

            var screen = new Rectangle(80 * 16, 45 * 16, 32 * 16, 20 * 16);
            var persistence = new Rectangle(50 * 16, 25 * 16, 92 * 16, 60 * 16);
            var mobs = CreateManager();
            bool found = Enumerable.Range(0, 20).Any(_ => mobs.TryFindSpawnPosition(_miner, screen, persistence, out Vector2 _));
            Assert.Equal(expected, found);
        }

        [Fact]
        public void UnknownWornItems_AreReported()
        {
            var error = Assert.Throws<InvalidDataException>(() => DataLoader.ParseMobs("""[{ "Name": "Test", "WornItem": "Helmt" }]""", Global.ReferenceItems));
            Assert.Contains("Helmt", error.Message);
        }
    }
}
