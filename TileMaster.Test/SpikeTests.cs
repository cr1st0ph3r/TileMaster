using TileMaster.Entity.Enums;
using Xunit;

namespace TileMaster.Test
{
    public class SpikeTests
    {
        private const int X = 10;
        private const int Y = 10;

        private readonly Map.Map _map = TestHelper.CreateTestMap();

        private void Set(int x, int y, TileType type)
        {
            _map.SetTile(_map.GetTileAt(x, y), (int)type);
            _map.UpdateModifiedTiles();
        }

        private void AssertTexture(string name) =>
            Assert.Contains(_map.GetTileAt(X, Y).SourceRectangle!.Value, Global.AtlasMap[name].AlternativeRectangles);

        [Theory]
        [InlineData(TileType.Stalactite, -1)]
        [InlineData(TileType.Stalagmite, 1)]
        public void Spike_HasTheRockOfTheBlockItGrowsFrom(TileType type, int root)
        {
            Set(X, Y - 1, TileType.Stone);
            Set(X, Y + 1, TileType.Stone);
            Set(X, Y + root, TileType.Granite);
            Set(X, Y, type);
            AssertTexture($"Granite{type}1");

            Set(X, Y + root, TileType.Stone);
            AssertTexture($"{type}1");

            // The block on the other side doesn't matter
            Set(X, Y - root, TileType.Granite);
            AssertTexture($"{type}1");
        }

        [Theory]
        [InlineData(TileType.Stalactite, -1)]
        [InlineData(TileType.Stalagmite, 1)]
        public void Spike_KeepsItsRockWhileItsBlockIsMissing(TileType type, int root)
        {
            Set(X, Y + root, TileType.Granite);
            Set(X, Y, type);
            Set(X, Y + root, TileType.Air);
            AssertTexture($"Granite{type}1");
        }

        [Theory]
        [InlineData(TileType.Stalactite, -1)]
        [InlineData(TileType.Stalagmite, 1)]
        public void Spike_GoesAway_OnlyWhenTheBlockItGrowsFromIsMined(TileType type, int root)
        {
            Set(X, Y - 1, TileType.Stone);
            Set(X, Y + 1, TileType.Stone);
            Set(X, Y, type);
            var pickaxe = Global.ReferenceItems[(int)Items.IronPickaxe];

            TestHelper.Mine(_map, _map.GetTileAt(X, Y - root), pickaxe);
            Assert.Equal((int)type, _map.GetTileAt(X, Y).TileId);

            // It gives nothing, only the block does
            Assert.Equal((int)TileType.Stone, Assert.Single(TestHelper.Mine(_map, _map.GetTileAt(X, Y + root), pickaxe)).TileId);
            Assert.Equal((int)TileType.Air, _map.GetTileAt(X, Y).TileId);
            Assert.Empty(_map.UpdateModifiedTiles());
        }

        [Theory]
        [InlineData(TileType.Stalactite, -1)]
        [InlineData(TileType.Stalagmite, 1)]
        public void Spike_GoesAway_WhenItsBlockFalls(TileType type, int root)
        {
            Set(X, Y + root, TileType.Sand);
            Set(X, Y, type);
            for (int i = 0; i < 3; i++) _map.falling.Step();
            Assert.NotEqual((int)type, _map.GetTileAt(X, Y).TileId);
        }

        [Theory]
        [InlineData(TileType.Stalactite, -1, 3)]
        [InlineData(TileType.Stalagmite, 1, 1)]
        public void Spike_GoesAway_WhenHammeringTakesTheFlatSideOfItsBlock(TileType type, int root, int blows)
        {
            Set(X, Y + root, TileType.Stone);
            Set(X, Y, type);
            for (int blow = 1; blow <= blows; blow++)
            {
                Assert.Equal((int)type, _map.GetTileAt(X, Y).TileId);
                _map.HammerTile(_map.GetTileAt(X, Y + root));
            }
            Assert.Equal((int)TileType.Air, _map.GetTileAt(X, Y).TileId);
        }
    }
}
