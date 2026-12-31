using Microsoft.Xna.Framework;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class WindowLayoutTests
    {
        [Theory]
        [InlineData(1266, 668)]  // 1366 x 768 display
        [InlineData(1820, 980)]  // 1920 x 1080 display
        [InlineData(2460, 1340)] // 2560 x 1440 display
        public void Windows_AreOnScreen_AndDontCoverEachOtherOrThePlayer(int width, int height)
        {
            var areas = new[]
            {
                new Rectangle(WindowLayout.Inventory(width), new Point(WindowLayout.SlotWindowWidth, WindowLayout.InventoryHeight)),
                new Rectangle(WindowLayout.Equipment(width), new Point(WindowLayout.EquipmentWidth, WindowLayout.EquipmentHeight)),
                new Rectangle(WindowLayout.Container(width), new Point(WindowLayout.SlotWindowWidth, WindowLayout.ContainerHeight)),
                new Rectangle(WindowLayout.Station(width, height), new Point(WindowLayout.StationWidth, WindowLayout.StationHeight)),
                new Rectangle(WindowLayout.Crafting(width), new Point(WindowLayout.CraftingWidth, WindowLayout.CraftingHeight(height))),
                new Rectangle(width / 2 - 50, height / 2 - 50, 100, 100), // the player
                new Rectangle(width / 2 - 255, height - WindowLayout.BottomBarsHeight, 510, WindowLayout.BottomBarsHeight)
            };

            var screen = new Rectangle(0, 0, width, height);
            for (int i = 0; i < areas.Length; i++)
            {
                Assert.True(screen.Contains(areas[i]), $"{areas[i]} is not inside {screen}");
                for (int j = i + 1; j < areas.Length; j++)
                    Assert.False(areas[i].Intersects(areas[j]), $"{areas[i]} covers {areas[j]}");
            }
        }

        [Theory]
        [InlineData(1266, 668, false)] // the equipment is on the other side
        [InlineData(1820, 980, true)]
        public void Stats_AreBelowTheInventory_AndTheEquipmentBesideIt(int width, int height, bool isBelowEquipment)
        {
            var stats = WindowLayout.Stats(width);
            var inventory = new Rectangle(WindowLayout.Inventory(width), new Point(WindowLayout.SlotWindowWidth, WindowLayout.InventoryHeight));

            Assert.True(new Rectangle(0, 0, width, height - WindowLayout.BottomBarsHeight).Contains(stats));
            Assert.True(stats.Top > inventory.Bottom);
            Assert.Equal(inventory.Right, stats.Right);
            Assert.Equal(isBelowEquipment ? WindowLayout.Equipment(width).X : inventory.Left, stats.Left);
        }

        [Theory]
        [InlineData(1266, 668)]
        [InlineData(1920, 1080)]
        public void SkillsAndAlmanac_AreInTheMiddle_AndDontCoverTheBars(int width, int height)
        {
            var skills = new Rectangle(WindowLayout.Skills(width, height), new Point(WindowLayout.SkillsWidth, WindowLayout.SkillsHeight));
            var almanac = new Rectangle(WindowLayout.Almanac(width, height), new Point(WindowLayout.AlmanacWidth, WindowLayout.AlmanacHeight));

            Assert.All(new[] { skills, almanac }, window =>
            {
                Assert.True(new Rectangle(0, 0, width, height - WindowLayout.BottomBarsHeight).Contains(window));
                Assert.Equal(width / 2, window.Center.X);
            });
        }

        [Theory]
        [InlineData(1266, 668)]
        [InlineData(1920, 1080)]
        public void WorldMap_CoversThreeQuartersOfTheScreen_InTheMiddle(int width, int height)
        {
            var map = WindowLayout.WorldMap(width, height);

            Assert.Equal(0.75, map.Width * map.Height / (double)(width * height), 2);
            Assert.InRange(map.Center.X, width / 2 - 1, width / 2 + 1);
            Assert.InRange(map.Center.Y, height / 2 - 1, height / 2 + 1);
        }

        [Fact]
        public void FitInside_KeepsTheProportions()
        {
            Assert.Equal(new Rectangle(0, 50, 400, 200), WindowLayout.FitInside(new Point(400, 300), new Point(200, 100)));
            Assert.Equal(new Rectangle(100, 0, 200, 100), WindowLayout.FitInside(new Point(400, 100), new Point(200, 100)));
        }
    }
}
