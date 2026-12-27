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
        public void Spike_KeepsItsRockWhenTheBlockIsMined(TileType type, int root)
        {
            Set(X, Y + root, TileType.Granite);
            Set(X, Y, type);
            Set(X, Y + root, TileType.Air);
            AssertTexture($"Granite{type}1");
        }
    }
}
