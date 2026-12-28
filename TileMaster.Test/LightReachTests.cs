using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>How far light gets through the air and into the walls.</summary>
    public class LightReachTests
    {
        private const int X = 10, Y = 20;

        /// <summary>A dark map with a light, and stone from column <paramref name="wall"/> on, <paramref name="thickness"/> blocks thick.</summary>
        private static Map.Map CreateLitMap(int wall, int thickness, Items source = Items.Lantern)
        {
            var map = TestHelper.CreateTestMap();
            for (int x = wall; x < wall + thickness; x++)
                for (int y = 0; y < map.TilesHigh; y++) map.SetTile(map.GetTileAt(x, y), (int)TileType.Stone);

            var light = new LightSource(X, Y, Global.ReferenceItems.First(item => item.Id == (int)source));
            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), Layer.Caverns, 0, Color.Black, new[] { light });
            return map;
        }

        private static int LightAt(Map.Map map, int x) => map.GetTileAt(x, Y).GetLight().R;

        [Fact]
        public void Lantern_ReachesFarThroughTheAir_ThenFadesOut()
        {
            var map = CreateLitMap(45, 1);

            Assert.True(LightAt(map, X + 7) > 127);
            Assert.True(LightAt(map, X + 13) > 24);
            Assert.Equal(0, LightAt(map, X + 17));
        }

        [Fact]
        public void Light_GetsSeveralBlocksIntoAWall_FadingOut()
        {
            var map = CreateLitMap(X + 3, 12);

            for (int depth = 0; depth < 4; depth++)
                Assert.True(LightAt(map, X + 3 + depth) > LightAt(map, X + 4 + depth), $"at {depth}");
            Assert.True(LightAt(map, X + 3 + 3) > 24);
            Assert.Equal(0, LightAt(map, X + 3 + 7));
        }

        [Fact]
        public void Torch_StaysOrangeAsItFades_InTheAirAndInTheWall()
        {
            var map = CreateLitMap(X + 6, 12, Items.Torch);
            Color full = map.GetTileAt(X, Y).GetLight();

            for (int distance = 1; distance <= 8; distance++)
            {
                Color light = map.GetTileAt(X + distance, Y).GetLight();
                Assert.True(light.R > 24, $"{light} at {distance}");
                Assert.Equal((float)full.G / full.R, (float)light.G / light.R, 0.05f);
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public void Light_DoesNotComeOutBehindAWall(int thickness)
        {
            var map = CreateLitMap(X + 3, thickness);

            Assert.True(LightAt(map, X + 3 + thickness - 1) > 0);
            Assert.Equal(0, LightAt(map, X + 3 + thickness));
        }
    }
}
