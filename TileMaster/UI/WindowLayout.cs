using Microsoft.Xna.Framework;
using System;

namespace TileMaster.UI
{
    /// <summary>
    /// The place of each window. They never cover each other, the action bar or the player in the middle of the screen:
    /// the inventory and containers are stacked on the player's left, and crafting and stations on the right.
    /// </summary>
    public static class WindowLayout
    {
        // Sizes of the windows with their borders and title bar
        public const int SlotWindowWidth = 520;
        public const int InventoryHeight = 249;
        public const int ContainerHeight = 249;
        public const int CraftingWidth = 400;
        public const int StationHeight = 109;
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
        public static Point Container(int screenWidth) => new Point(LeftColumn(screenWidth), Top + InventoryHeight + Gap);
        public static Point Crafting(int screenWidth) => new Point(screenWidth / 2 + PlayerMargin, Top);
        public static Point Station(int screenWidth, int screenHeight) => new Point(Crafting(screenWidth).X, Top + CraftingHeight(screenHeight) + Gap);

        /// <summary>Shorter on small screens, to leave room for a station below. Its recipes scroll.</summary>
        public static int CraftingHeight(int screenHeight) =>
            Math.Min(MaxCraftingHeight, screenHeight - BottomBarsHeight - Top - StationHeight - Gap);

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
