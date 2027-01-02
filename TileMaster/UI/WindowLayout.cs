using Microsoft.Xna.Framework;
using System;

namespace TileMaster.UI
{
    /// <summary>
    /// The place of each window. They never cover each other, the action bar or the player in the middle of the screen:
    /// the inventory and containers are stacked on the player's left, with the equipment beside them if it fits, and crafting and stations on the right.
    /// The stats of the player take the place of the container while none is open, and a book that of the crafting window.
    /// Only the map, the skills, the almanac and the list of items open over everything else.
    /// </summary>
    public static class WindowLayout
    {
        // Sizes of the windows with their borders and title bar
        public const int SlotWindowWidth = 520;
        public const int InventoryHeight = 249;
        public const int ContainerHeight = 249;
        public const int CraftingWidth = 400;
        /// <summary>With two inputs.</summary>
        public const int StationWidth = 300;
        public const int StationHeight = 109;
        public const int EquipmentWidth = 120;
        public const int EquipmentHeight = InventoryHeight;
        public const int StatsHeight = 140;
        /// <summary>Three trees of 270 with their margins, on the page of the main skills.</summary>
        public const int SkillsWidth = 866;
        public const int SkillsHeight = 490;
        /// <summary>As wide as the skills, and as high as fits on a 1366 x 768 display.</summary>
        public const int AlmanacWidth = SkillsWidth;
        public const int AlmanacHeight = 496;
        /// <summary>The list of items for debugging, in the same place as the almanac.</summary>
        public const int ItemBrowserWidth = AlmanacWidth;
        public const int ItemBrowserHeight = AlmanacHeight;
        private const int MaxCraftingHeight = 500;

        /// <summary>Below the buttons and the command box at the top of the screen.</summary>
        private const int Top = 80;
        /// <summary>The action bar and the health bar at the bottom of the screen.</summary>
        public const int BottomBarsHeight = 86;
        // The windows of a column just fit between the top and the bottom bars on a 1366 x 768 display
        private const int Gap = 4;
        /// <summary>Space between the middle of the screen, where the player is, and the windows on each side.</summary>
        private const int PlayerMargin = 100;

        public static Point Inventory(int screenWidth) => new Point(LeftColumn(screenWidth), Top);
        /// <summary>Beside the inventory or, on small screens, where there is no room for it, on the other side of the crafting window.</summary>
        public static Point Equipment(int screenWidth)
        {
            int left = LeftColumn(screenWidth) - Gap - EquipmentWidth;
            return new Point(left >= 0 ? left : Crafting(screenWidth).X + CraftingWidth + Gap, Top);
        }
        public static Point Container(int screenWidth) => new Point(LeftColumn(screenWidth), Top + InventoryHeight + Gap);
        /// <summary>Below the inventory, and also below the equipment if it is beside it.</summary>
        public static Rectangle Stats(int screenWidth)
        {
            var inventory = Inventory(screenWidth);
            int left = Math.Min(inventory.X, Equipment(screenWidth).X);
            return new Rectangle(left, inventory.Y + InventoryHeight + Gap, inventory.X + SlotWindowWidth - left, StatsHeight);
        }
        public static Point Crafting(int screenWidth) => new Point(screenWidth / 2 + PlayerMargin, Top);
        public static Point Station(int screenWidth, int screenHeight) => new Point(Crafting(screenWidth).X, Top + CraftingHeight(screenHeight) + Gap);

        /// <summary>Shorter on small screens, to leave room for a station below. Its recipes scroll.</summary>
        public static int CraftingHeight(int screenHeight) =>
            Math.Min(MaxCraftingHeight, screenHeight - BottomBarsHeight - Top - StationHeight - Gap);

        /// <summary>In the middle, over the player and the other windows like the map, but not over the bars.</summary>
        public static Point Skills(int screenWidth, int screenHeight) => InTheMiddle(screenWidth, screenHeight, SkillsWidth, SkillsHeight);

        /// <summary>In the same place as the skills.</summary>
        public static Point Almanac(int screenWidth, int screenHeight) => InTheMiddle(screenWidth, screenHeight, AlmanacWidth, AlmanacHeight);

        private static Point InTheMiddle(int screenWidth, int screenHeight, int width, int height) =>
            new Point((screenWidth - width) / 2, Top + (screenHeight - BottomBarsHeight - Top - height) / 2);

        /// <summary>The map of the world covers 3/4 of the area of the screen, in the middle and with the same shape.</summary>
        public static Rectangle WorldMap(int screenWidth, int screenHeight)
        {
            double scale = Math.Sqrt(0.75);
            int width = (int)Math.Round(screenWidth * scale);
            int height = (int)Math.Round(screenHeight * scale);
            return new Rectangle((screenWidth - width) / 2, (screenHeight - height) / 2, width, height);
        }

        /// <summary>The largest area with the proportions of <paramref name="content"/> that fits, in the middle of the space.</summary>
        public static Rectangle FitInside(Point space, Point content)
        {
            float scale = Math.Min(space.X / (float)content.X, space.Y / (float)content.Y);
            int width = (int)(content.X * scale);
            int height = (int)(content.Y * scale);
            return new Rectangle((space.X - width) / 2, (space.Y - height) / 2, width, height);
        }

        private static int LeftColumn(int screenWidth) => screenWidth / 2 - PlayerMargin - SlotWindowWidth;
    }
}
