using Microsoft.Xna.Framework;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class CornerLightTests
    {
        private static CornerLight Create(Map.Map map, Rectangle area)
        {
            var light = new CornerLight();
            light.Update(area, map.GetTileAt);
            return light;
        }

        [Fact]
        public void Corners_AreTheAverageOfTheTilesAround_AndSharedByNeighbours()
        {
            var map = TestHelper.CreateTestMap(1, 1);
            for (int y = 0; y < Global.MapHeight; y++)
                for (int x = 0; x < Global.MapWidth; x++)
                    map.GetTileAt(x, y).SetColor((byte)(x * 7), (byte)(y * 7), 0);
            var light = Create(map, new Rectangle(2, 3, 6, 5));

            for (int y = 3; y < 8; y++)
            {
                for (int x = 2; x < 8; x++)
                {
                    var tile = light.Get(x, y);
                    Assert.Equal(new Color((x * 7 * 2 - 7) / 2, (y * 7 * 2 - 7) / 2, 0), tile.TopLeft);
                    if (x < 7) Assert.Equal(tile.TopRight, light.Get(x + 1, y).TopLeft);
                    if (x < 7) Assert.Equal(tile.BottomRight, light.Get(x + 1, y).BottomLeft);
                    if (y < 7) Assert.Equal(tile.BottomLeft, light.Get(x, y + 1).TopLeft);
                }
            }
        }

        [Fact]
        public void EdgeOfTheMap_IsNotDarkened()
        {
            var map = TestHelper.CreateTestMap(1, 1);
            for (int y = 0; y < Global.MapHeight; y++)
                for (int x = 0; x < Global.MapWidth; x++)
                    map.GetTileAt(x, y).SetColor(200, 150, 100);
            var light = Create(map, new Rectangle(0, 0, Global.MapWidth, Global.MapHeight));

            var expected = new QuadLight(new Color(200, 150, 100));
            Assert.Equal(expected, light.Get(0, 0));
            Assert.Equal(expected, light.Get(Global.MapWidth - 1, Global.MapHeight - 1));
        }

        [Fact]
        public void Shadow_DarkensOnlyTheCornersThatTouchTheBlock()
        {
            var map = TestHelper.CreateTestMap(1, 1);
            for (int y = 0; y < Global.MapHeight; y++)
                for (int x = 0; x < Global.MapWidth; x++)
                    map.GetTileAt(x, y).SetColor(200, 100, 40);
            var light = new CornerLight();
            // The block at 2, 5 is just outside the area, and still has to cast its shadow
            light.Update(new Rectangle(3, 3, 6, 6), map.GetTileAt, (x, y) => x == 2 && y == 5);

            var lit = new Color(200, 100, 40);
            var shadow = new Color(90, 45, 18);
            Assert.Equal(new QuadLight(shadow, lit, shadow, lit), light.Get(3, 5));
            Assert.Equal(new QuadLight(lit, lit, shadow, lit), light.Get(3, 4));
            Assert.Equal(new QuadLight(lit), light.Get(4, 5));
        }

        [Fact]
        public void Update_FollowsASmallerArea()
        {
            var map = TestHelper.CreateTestMap(1, 1);
            for (int y = 0; y < Global.MapHeight; y++)
                for (int x = 0; x < Global.MapWidth; x++)
                    map.GetTileAt(x, y).SetColor((byte)(x * 7), (byte)(y * 7), 0);
            var reused = Create(map, new Rectangle(0, 0, 12, 12));
            reused.Update(new Rectangle(5, 6, 3, 2), map.GetTileAt);

            Assert.Equal(Create(map, new Rectangle(5, 6, 3, 2)).Get(7, 7), reused.Get(7, 7));
        }
    }
}
