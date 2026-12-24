using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace TileMaster.Test
{
    public class CameraTests
    {
        [Theory]
        [InlineData(0, 0)]
        [InlineData(2500, 1500)]
        [InlineData(5000, 3000)]
        public void View_StaysInsideTheMap_WhenTheScreenGetsLarger(int playerX, int playerY)
        {
            const int mapWidth = 5000, mapHeight = 3000;
            var player = new Vector2(playerX, playerY);
            var camera = new Camera(new Viewport(0, 0, 1820, 980));
            camera.Update(player, mapWidth, mapHeight);

            camera.SetViewport(new Viewport(0, 0, 1920, 1080));
            camera.Update(player, mapWidth, mapHeight);

            Rectangle view = camera.VisibleArea;
            Assert.InRange(view.Left, 0, mapWidth - 1920);
            Assert.InRange(view.Top, 0, mapHeight - 1080);
        }
    }
}
