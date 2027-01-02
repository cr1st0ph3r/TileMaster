using Microsoft.Xna.Framework;
using TileMaster.Misc;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The face of the moon during a nightmare.</summary>
    public class NightmareMoonTests
    {
        [Fact]
        public void Moon_IsRound_AndHasTwoBurningEyes()
        {
            var burning = new List<int>();
            for (int y = 0; y < NightmareMoon.Size; y++)
            {
                for (int x = 0; x < NightmareMoon.Size; x++)
                {
                    Color color = NightmareMoon.GetPixel(x, y);
                    bool isBorder = x == 0 || y == 0 || x == NightmareMoon.Size - 1 || y == NightmareMoon.Size - 1;
                    if (isBorder) Assert.Equal(Color.Transparent, color);
                    if (color.R == 255) burning.Add(x);
                }
            }
            // As many on each side
            Assert.NotEmpty(burning);
            Assert.Equal(burning.Count(x => x < NightmareMoon.Size / 2), burning.Count(x => x >= NightmareMoon.Size / 2));
        }
    }
}
