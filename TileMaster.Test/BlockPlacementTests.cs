using TileMaster.Entity.Enums;
using Xunit;

namespace TileMaster.Test
{
    public class BlockPlacementTests
    {
        private const int X = 10;
        private const int Y = 10;

        private static readonly int Id = Y * 2 * Global.ChunkSize + X; // the map is two chunks wide

        [Theory]
        [InlineData(TileType.Stone, TileType.Dirt)]
        [InlineData(TileType.Dirt, TileType.Stone)]
        [InlineData(TileType.DirtWithGrass, TileType.Stone)]
        [InlineData(TileType.Stone, TileType.Stone)]
        [InlineData(TileType.TreeTrunk, TileType.Dirt)]
        [InlineData(TileType.TreeLeaf, TileType.Dirt)]
        [InlineData(TileType.Stalagmite, TileType.Dirt)]
        public void Block_DoesNotReplaceAnotherBlock(TileType existing, TileType placed)
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id, (int)existing);

            Assert.False(map.PlaceTile(1, Id, (int)placed));
            Assert.Equal((int)existing, map.GetTileAt(X, Y).TileId);
        }

        [Fact]
        public void Block_DoesNotReplaceASlope()
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id, (int)TileType.Dirt);
            map.HammerTile(map.GetTileAt(X, Y));

            Assert.False(map.PlaceTile(1, Id, (int)TileType.Stone));
            Assert.True(map.GetTileAt(X, Y).IsSlope);
        }

        [Theory]
        [InlineData(TileType.Air)]
        [InlineData(TileType.TallGrass)]
        [InlineData(TileType.Water)]
        public void Block_CanBePlacedInOpenTiles(TileType existing)
        {
            var map = TestHelper.CreateTestMap();
            if (existing != TileType.Air) map.SetTile(1, Id, (int)existing);

            Assert.True(map.PlaceTile(1, Id, (int)TileType.Dirt));
            Assert.Equal((int)TileType.Dirt, map.GetTileAt(X, Y).TileId);
        }
    }
}
