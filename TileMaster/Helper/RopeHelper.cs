using System;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Tiles;

namespace TileMaster.Helper
{
    /// <summary>
    /// The rules of what the player climbs: tiles with <see cref="ReferenceTile.IsClimbable"/>, which hang from what is
    /// above them. They are neither solid nor occupied, so everything else ignores them.
    /// </summary>
    public static class RopeHelper
    {
        public static bool IsRope(Tile tile) => tile != null && Global.ReferenceTiles[tile.TileId].IsClimbable;

        /// <summary>
        /// Whether the player can hold on at a tile: a rope, or the platform it hangs from, or nobody could get on top of it.
        /// </summary>
        public static bool IsClimbable(Map.Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            return IsRope(tile) || (PlatformHelper.IsPlatform(tile) && IsRope(map.GetTileAt(x, y + 1)));
        }

        /// <summary>Looks for a rope to hold on to: one whose middle is inside the body.</summary>
        /// <param name="body">In world pixels.</param>
        /// <returns>The lowest tile of it that the body touches, or null if there is none.</returns>
        public static Point? Find(Map.Map map, Rectangle body)
        {
            for (int x = body.Left / Global.TileSize; x <= (body.Right - 1) / Global.TileSize; x++)
            {
                int middle = x * Global.TileSize + Global.TileSize / 2;
                if (middle < body.Left || middle >= body.Right) continue;

                for (int y = (body.Bottom - 1) / Global.TileSize; y >= Math.Max(0, body.Top) / Global.TileSize; y--)
                {
                    if (IsClimbable(map, x, y)) return new Point(x, y);
                }
            }
            return null;
        }
    }
}
