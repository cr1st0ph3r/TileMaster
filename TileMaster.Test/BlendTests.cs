using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class BlendTests
    {
        private const int X = 10;
        private const int Y = 10;

        private readonly Map.Map _map = TestHelper.CreateTestMap();

        private CollisionTile At(int x, int y) => _map.GetTileAt(x, y);
        private void Set(int x, int y, TileType type) => _map.SetTile(At(x, y), (int)type);

        private void Fill(TileType type)
        {
            for (int y = Y - 3; y <= Y + 3; y++)
                for (int x = X - 3; x <= X + 3; x++) Set(x, y, type);
            _map.UpdateModifiedTiles();
        }

        [Theory]
        [InlineData(TileType.Granite, TileType.Stone)]
        [InlineData(TileType.Granite, TileType.IronOre)]
        [InlineData(TileType.Granite, TileType.Dirt)]
        [InlineData(TileType.Stone, TileType.Dirt)]
        [InlineData(TileType.Stone, TileType.Sand)]
        [InlineData(TileType.IronOre, TileType.Dirt)]
        [InlineData(TileType.Dirt, TileType.Sandstone)]
        [InlineData(TileType.Dirt, TileType.Sand)]
        [InlineData(TileType.Sandstone, TileType.Sand)]
        [InlineData(TileType.Stone, TileType.Ice)]
        [InlineData(TileType.Ice, TileType.Dirt)]
        [InlineData(TileType.Ice, TileType.Snow)]
        [InlineData(TileType.Dirt, TileType.Snow)]
        [InlineData(TileType.Stone, TileType.Clay)]
        [InlineData(TileType.Clay, TileType.Dirt)]
        [InlineData(TileType.Dirt, TileType.Mud)]
        [InlineData(TileType.Clay, TileType.Mud)]
        [InlineData(TileType.Mud, TileType.Sand)]
        public void OnlyTheHarderMaterial_IsCovered(TileType harder, TileType softer)
        {
            Fill(harder);
            Set(X, Y, softer);
            _map.UpdateModifiedTiles();

            Assert.Equal(0, At(X, Y).BlendIndex);
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (dx != 0 || dy != 0) Assert.NotEqual(0, At(X + dx, Y + dy).BlendIndex);
            Assert.Equal(0, At(X + 2, Y).BlendIndex);
        }

        [Theory]
        [InlineData(TileType.Stone, TileType.IronOre)]
        [InlineData(TileType.Dirt, TileType.DirtWithGrass)]
        [InlineData(TileType.Dirt, TileType.StoneBrick)]
        [InlineData(TileType.WoodenBlock, TileType.Sand)]
        [InlineData(TileType.Dirt, TileType.Air)]
        public void SomeMaterials_DontBlend(TileType around, TileType type)
        {
            Fill(around);
            Set(X, Y, type);
            _map.UpdateModifiedTiles();

            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++) Assert.Equal(0, At(X + dx, Y + dy).BlendIndex);
        }

        [Fact]
        public void RemovingTheBlock_RemovesTheEdges()
        {
            Fill(TileType.Dirt);
            Set(X, Y, TileType.Sand);
            _map.UpdateModifiedTiles();
            _map.SetTileAsAir(At(X, Y));
            _map.UpdateModifiedTiles();

            Assert.Equal(0, At(X + 1, Y).BlendIndex);
            Assert.Equal(0, At(X + 1, Y + 1).BlendIndex);
        }

        [Fact]
        public void CoveredTile_LosesItsEdgeWhenMined()
        {
            Fill(TileType.Dirt);
            Set(X, Y, TileType.Sand);
            _map.UpdateModifiedTiles();
            _map.SetTileAsAir(At(X + 1, Y));
            _map.UpdateModifiedTiles();

            Assert.Equal(0, At(X + 1, Y).BlendIndex);
        }

        [Theory]
        // rotation 0 (/) fills its right and bottom; each turn moves them clockwise
        [InlineData(0, false, true, true, false)]
        [InlineData(1, false, false, true, true)]
        [InlineData(2, true, false, false, true)]
        [InlineData(3, true, true, false, false)]
        public void Slope_SpillsOnlyFromItsFullSides(int rotation, bool up, bool right, bool down, bool left)
        {
            Fill(TileType.Dirt);
            Set(X, Y, TileType.Sand);
            Assert.True(Map.Map.SetSlope(At(X, Y), rotation));
            _map.UpdateModifiedTiles();

            Assert.Equal(up, At(X, Y - 1).BlendIndex != 0);
            Assert.Equal(right, At(X + 1, Y).BlendIndex != 0);
            Assert.Equal(down, At(X, Y + 1).BlendIndex != 0);
            Assert.Equal(left, At(X - 1, Y).BlendIndex != 0);
        }

        [Fact]
        public void Slope_IsNotCovered()
        {
            Fill(TileType.Sand);
            Set(X, Y, TileType.Dirt);
            Assert.True(Map.Map.SetSlope(At(X, Y), 0));
            _map.UpdateModifiedTiles();

            Assert.Equal(0, At(X, Y).BlendIndex);
        }

        [Fact]
        public void Edge_CoversOnlyTheSideOfTheOtherMaterial()
        {
            const int width = 400;
            int height = Global.AtlasMap.Values.Max(data => data.Rectangle.Bottom);
            Fill(TileType.Dirt);
            for (int x = X - 3; x <= X + 3; x++) Set(x, Y - 1, TileType.Sand);
            _map.UpdateModifiedTiles();
            var atlas = new Color[width * height];
            System.Array.Fill(atlas, Color.White);

            var result = BlendAutotile.ComposeAtlas(atlas, width, height, out int newHeight);

            Assert.Equal(width * newHeight, result.Length);
            var area = BlendAutotile.GetRectangle(At(X, Y).BlendIndex);
            Assert.True(area.Top >= height && area.Bottom <= newHeight);
            for (int x = area.Left; x < area.Right; x++)
            {
                Assert.Equal(Color.White, result[area.Top * width + x]);
                for (int y = area.Top + 6; y < area.Bottom; y++) Assert.Equal(default, result[y * width + x]);
            }
        }

        [Fact]
        public void StoneOverGranite_CoversTheWholeFacesThatCrossTheSide()
        {
            const int width = 400;
            int height = Global.AtlasMap.Values.Max(data => data.Rectangle.Bottom);
            Fill(TileType.Granite);
            for (int x = X - 3; x <= X + 3; x++) Set(x, Y - 1, TileType.Stone);
            _map.UpdateModifiedTiles();
            // Two faces: one takes the upper 9 rows and the other what is below
            var atlas = new Color[width * height];
            System.Array.Fill(atlas, Color.White);
            var faces = Global.AtlasMap["StoneFaces"].Rectangle;
            for (int y = faces.Top + 9; y < faces.Bottom; y++)
                for (int x = faces.Left; x < faces.Right; x++) atlas[y * width + x] = Color.Gray;

            var result = BlendAutotile.ComposeAtlas(atlas, width, height, out _);

            var area = BlendAutotile.GetRectangle(At(X, Y).BlendIndex);
            int covered = 0;
            for (int x = area.Left; x < area.Right; x++)
            {
                Assert.Equal(Color.White, result[area.Top * width + x]);
                for (int y = area.Top; y < area.Top + 9; y++) if (result[y * width + x] == Color.White) covered++;
                for (int y = area.Top + 9; y < area.Bottom; y++) Assert.Equal(default, result[y * width + x]);
            }
            Assert.InRange(covered, 9 * 16 * 3 / 4, 9 * 16); // some grains of granite show
        }
    }
}
