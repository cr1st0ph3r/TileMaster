using Xunit;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TileMaster.Entity;
using TileMaster.Manager;

namespace TileMaster.Test
{
    public class MobPersistenceTests
    {
        // 800x600 screen, camera centred at (1000, 1000) => visible area (600, 700) to (1401, 1301)
        private static Camera CreateCamera()
        {
            var camera = new Camera(new Viewport(0, 0, 800, 600));
            // Offsets large enough that the camera follows the player instead of clamping to a map edge
            camera.Update(new Vector2(1000, 1000), 100000, 100000);
            return camera;
        }

        private static Mob MobAt(float x, float y)
        {
            var mob = new Mob();
            mob.SetPosition(new Vector2(x, y));
            return mob;
        }

        [Fact]
        public void GetPersistenceArea_AddsHalfTheVisibleSizeOnEachSide()
        {
            var camera = CreateCamera();
            var visible = camera.VisibleArea;

            var area = camera.GetPersistenceArea(0.5f);

            int marginX = (int)System.Math.Ceiling(visible.Width * 0.5f);
            int marginY = (int)System.Math.Ceiling(visible.Height * 0.5f);
            Assert.Equal(visible.Left - marginX, area.Left);
            Assert.Equal(visible.Right + marginX, area.Right);
            Assert.Equal(visible.Top - marginY, area.Top);
            Assert.Equal(visible.Bottom + marginY, area.Bottom);
        }

        [Fact]
        public void Mob_OnScreen_IsKept()
        {
            var area = CreateCamera().GetPersistenceArea(0.5f);
            Assert.False(MobManager.IsOutsidePersistenceArea(MobAt(1000, 1000), area));
        }

        [Fact]
        public void Mob_OffScreenButInsideMargin_IsKept()
        {
            var camera = CreateCamera();
            var visible = camera.VisibleArea;
            var area = camera.GetPersistenceArea(0.5f);

            // Just past the right edge of the screen, well within the margin
            Assert.False(MobManager.IsOutsidePersistenceArea(MobAt(visible.Right + 50, 1000), area));
        }

        [Theory]
        [InlineData(-1, 0)] // left
        [InlineData(1, 0)]  // right
        [InlineData(0, -1)] // up
        [InlineData(0, 1)]  // down
        public void Mob_BeyondMargin_IsDespawned(int dirX, int dirY)
        {
            var area = CreateCamera().GetPersistenceArea(0.5f);
            float x = dirX < 0 ? area.Left - 1 : dirX > 0 ? area.Right : area.Center.X;
            float y = dirY < 0 ? area.Top - 1 : dirY > 0 ? area.Bottom : area.Center.Y;

            Assert.True(MobManager.IsOutsidePersistenceArea(MobAt(x, y), area));
        }

        [Fact]
        public void Mob_OutsideTheMap_IsDespawned()
        {
            // Camera clamped to the top-left map corner: anything far into negative coordinates is gone
            var camera = new Camera(new Viewport(0, 0, 800, 600));
            camera.Update(new Vector2(0, 0), 100000, 100000);
            var area = camera.GetPersistenceArea(0.5f);

            Assert.True(MobManager.IsOutsidePersistenceArea(MobAt(-1000, 300), area));
        }
    }
}
