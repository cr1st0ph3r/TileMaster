using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Tiles;
using TileMaster.Map;

namespace TileMaster.Helper
{
    /// <summary>
    /// Finds the block to mine when the player doesn't have to point at it. The cursor only tells the direction: left, right,
    /// up or down. The nearest block that way is chosen, among those that are in the way of the body of the player.
    /// </summary>
    public static class BlockSelector
    {
        /// <summary>Rows that are cleared to walk to a side, from the one of the feet up.</summary>
        public const int TunnelHeight = 3;

        /// <returns>The middle of the block, or null if there is none within reach that the tool can mine.</returns>
        public static MapCursor? Find(Map.Map map, Player player, MapCursor cursor, Item tool)
        {
            var direction = GetDirection(player.GetRectangle(), cursor.Position);
            // The first tiles are the ones the player is in, which can have a slope
            for (int distance = 0; distance <= Player.InteractionRange + TunnelHeight; distance++)
            {
                var blocks = GetSlice(player.GetRectangle(), direction, distance)
                    .Where(tile => player.CanReach(tile) && CanMine(map.GetTileAt(tile.X, tile.Y), tool))
                    .Select(tile => new MapCursor(map, (tile.ToVector2() + new Vector2(0.5f)) * Global.TileSize))
                    .ToList();
                if (blocks.Count > 0) return blocks.MinBy(block => Vector2.DistanceSquared(block.Position, cursor.Position));
            }
            return null;
        }

        /// <summary>The side of the player the cursor is at. In the corners, the one it is further away from.</summary>
        public static Point GetDirection(Rectangle body, Vector2 cursor)
        {
            float outsideX = Math.Max(Math.Max(body.Left - cursor.X, cursor.X - body.Right), 0f);
            float outsideY = Math.Max(Math.Max(body.Top - cursor.Y, cursor.Y - body.Bottom), 0f);
            return outsideX >= outsideY
                ? new Point(cursor.X < body.Center.X ? -1 : 1, 0)
                : new Point(0, cursor.Y < body.Center.Y ? -1 : 1);
        }

        /// <summary>The tiles at some distance from the edge of the body: a column of the tunnel, or a row of the shaft.</summary>
        private static IEnumerable<Point> GetSlice(Rectangle body, Point direction, int distance)
        {
            int left = body.Left / Global.TileSize, right = (body.Right - 1) / Global.TileSize;
            int top = body.Top / Global.TileSize, feet = (body.Bottom - 1) / Global.TileSize;

            if (direction.X != 0)
            {
                int x = (direction.X < 0 ? left : right) + direction.X * distance;
                return Enumerable.Range(0, TunnelHeight).Select(i => new Point(x, feet - i));
            }
            int y = (direction.Y < 0 ? top : feet) + direction.Y * distance;
            return Enumerable.Range(left, right - left + 1).Select(x => new Point(x, y));
        }

        /// <summary>Only blocks that are in the way: not trees, plants, platforms or placed items. Neither ores that need a better tool.</summary>
        private static bool CanMine(Tile tile, Item tool)
        {
            if (tile == null || tile.PlacedItem != null || tile.MultiTileOffset != Point.Zero) return false;

            var reference = Global.ReferenceTiles[tile.TileId];
            return reference.IsSolid && tool.ToolPower >= reference.RequiredToolPower;
        }
    }
}
