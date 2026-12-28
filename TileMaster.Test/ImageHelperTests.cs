using Microsoft.Xna.Framework;
using StbImageSharp;
using TileMaster.Entity.Enums;
using TileMaster.Helper;
using Xunit;

namespace TileMaster.Test
{
    public class ImageHelperTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "TileMaster " + Guid.NewGuid());
        private string FilePath => Path.Combine(_folder, "map.png");

        public void Dispose()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Fact]
        public void SaveAsPng_KeepsTheColorOfEveryPixel()
        {
            static Color GetColor(int x, int y) => new Color(x * 5, y * 7, x + y);

            ImageHelper.SaveAsPng(50, 30, GetColor, FilePath);

            var image = Read();
            Assert.Equal((50, 30), (image.Width, image.Height));
            for (int y = 0; y < 30; y++)
                for (int x = 0; x < 50; x++) Assert.Equal(GetColor(x, y), GetPixel(image, x, y));
        }

        [Fact]
        public void SaveMatrixAsImage_ShowsColumnsAndRowsOfBlocks()
        {
            var blocks = new int[3, 2];
            blocks[2, 1] = (int)TileType.Stone;

            ImageHelper.SaveMatrixAsImage(blocks, FilePath);

            var image = Read();
            Assert.Equal((3, 2), (image.Width, image.Height));
            Assert.Equal(Color.Gray, GetPixel(image, 2, 1));
            Assert.NotEqual(Color.Gray, GetPixel(image, 1, 1));
        }

        private ImageResult Read() => ImageResult.FromMemory(File.ReadAllBytes(FilePath), ColorComponents.RedGreenBlue);

        private static Color GetPixel(ImageResult image, int x, int y)
        {
            int start = (y * image.Width + x) * 3;
            return new Color(image.Data[start], image.Data[start + 1], image.Data[start + 2]);
        }
    }
}
