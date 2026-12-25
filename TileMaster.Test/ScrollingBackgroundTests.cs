using Microsoft.Xna.Framework;
using TileMaster.Misc;
using Xunit;

namespace TileMaster.Test
{
    public class ScrollingBackgroundTests
    {
        private static Color[] Transparent(int width, int height) => new Color[width * height];

        [Theory]
        [InlineData(0.05f)]
        [InlineData(0.15f)]
        public void GetAnchoredScreenY_SitsAtAnchorOnGroundLevel_AndMovesAgainstTheCamera(float parallax)
        {
            const int screen = 1000;
            const float ground = 3680f;
            float atGround = ScrollingBackground.GetAnchoredScreenY(0.4f, parallax, ground - screen / 2f, screen, ground);
            float higher = ScrollingBackground.GetAnchoredScreenY(0.4f, parallax, ground - screen / 2f - 800f, screen, ground);

            Assert.Equal(400f, atGround, 2);
            Assert.Equal(400f + 800f * parallax, higher, 2);
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(150f)]
        [InlineData(200f)]
        [InlineData(12345.5f)]
        [InlineData(-30f)]
        public void GetRepeatOffset_StartsAtTheEdgeOrLessThanOneCopyBefore(float shift)
        {
            const int size = 200;
            float offset = ScrollingBackground.GetRepeatOffset(shift, size);

            Assert.InRange(offset, -size + 0.001f, 0f);
            // A whole number of copies away from where the shift puts the first one
            Assert.Equal(0f, (offset + shift) % size, 2);
        }

        [Fact]
        public void FindVisibleRegions_FullyOpaque_ReturnsWholeImage()
        {
            var pixels = new Color[64 * 32];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.White;

            var regions = ScrollingBackground.FindVisibleRegions(pixels, 64, 32, 16, out bool isOpaque);

            Assert.True(isOpaque);
            Assert.Equal(new[] { new Rectangle(0, 0, 64, 32) }, regions);
        }

        [Fact]
        public void FindVisibleRegions_SkipsTransparentCells_AndCoversVisiblePixels()
        {
            int w = 100, h = 70; // not multiples of the cell size
            var pixels = Transparent(w, h);
            // Two visible blobs: one top-left, one bottom-right touching the image edge
            pixels[5 * w + 3] = Color.Red;
            pixels[69 * w + 99] = Color.Red;
            pixels[40 * w + 50] = new Color(0, 0, 0, 1); // barely visible pixel still counts

            var regions = ScrollingBackground.FindVisibleRegions(pixels, w, h, 16, out bool isOpaque);

            Assert.False(isOpaque);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (pixels[y * w + x].A == 0) continue;
                    Assert.Contains(regions, r => r.Contains(x, y));
                }
            }
            foreach (var r in regions)
            {
                Assert.True(r.Right <= w && r.Bottom <= h, $"{r} is outside the image");
            }
            // Three separate cells, far less than the whole image
            int area = 0;
            foreach (var r in regions) area += r.Width * r.Height;
            Assert.True(area <= 3 * 16 * 16, $"covered {area} pixels");
        }

        [Fact]
        public void FindVisibleRegions_MergesStackedRuns()
        {
            int w = 64, h = 64;
            var pixels = Transparent(w, h);
            // A vertical stripe in the first 16 columns across the whole height
            for (int y = 0; y < h; y++) pixels[y * w + 2] = Color.Blue;

            var regions = ScrollingBackground.FindVisibleRegions(pixels, w, h, 16, out _);

            Assert.Equal(new[] { new Rectangle(0, 0, 16, 64) }, regions);
        }

        [Fact]
        public void FindVisibleRegions_EmptyImage_ReturnsNothing()
        {
            var regions = ScrollingBackground.FindVisibleRegions(Transparent(32, 32), 32, 32, 16, out bool isOpaque);

            Assert.False(isOpaque);
            Assert.Empty(regions);
        }
    }
}
