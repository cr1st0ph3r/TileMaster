using System;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Tiles;

namespace TileMaster.Helper
{
    /// <summary>
    /// The rules shared by every platform: tiles with <see cref="ReferenceTile.IsPlatform"/> that hold what falls onto them,
    /// and let everything through from below and from the sides. They are neither solid nor occupied, so light, water,
    /// projectiles and walls ignore them.
    /// </summary>
    public static class PlatformHelper
    {
        /// <summary>Largest gap between the feet and the platform that still counts as standing, as for blocks.</summary>
        private const int SupportTolerance = 4;

        /// <summary>Entities that rise faster than this (px/s) are jumping through the platform. Slopes also add small vertical speeds, so keep it above those.</summary>
        private const float PassSpeed = 100f;

        public static bool IsPlatform(Tile tile) => tile != null && Global.ReferenceTiles[tile.TileId].IsPlatform;

        /// <summary>Whether a platform right under the feet of an entity holds it.</summary>
        public static bool Supports(Tile tile, Entity.Entity entity)
        {
            if (!IsPlatform(tile) || IsIgnored(tile.Y, entity)) return false;

            int gap = tile.Y * Global.TileSize - entity.GetRectangle().Bottom;
            // Standing exactly on it always counts, so jumps from platforms are as high as those from blocks
            return gap == 0 || (gap > 0 && gap <= SupportTolerance && entity.velocity.Y > -PassSpeed);
        }

        /// <summary>
        /// Looks for a platform that stops a fall: one that the feet were above, or on, before moving. In a long frame there can be several.
        /// </summary>
        /// <param name="tileX">Column of the platform.</param>
        /// <param name="tileY">Row of the highest platform in the way.</param>
        public static bool TryFindLanding(Entity.Entity entity, Map.Map map, Rectangle from, Rectangle to, out int tileX, out int tileY)
        {
            int firstRow = (int)MathF.Ceiling(from.Bottom / (float)Global.TileSize);
            for (tileY = firstRow; tileY * Global.TileSize < to.Bottom; tileY++)
            {
                if (IsIgnored(tileY, entity)) continue;
                for (tileX = to.Left / Global.TileSize; tileX <= (to.Right - 1) / Global.TileSize; tileX++)
                {
                    if (IsPlatform(map.GetTileAt(tileX, tileY))) return true;
                }
            }
            tileX = tileY = -1;
            return false;
        }

        /// <summary>Whether an entity stands on platforms alone, so it can drop through them. A block under one foot holds it.</summary>
        /// <param name="row">Row of the platforms.</param>
        public static bool IsOnlyOnPlatforms(Entity.Entity entity, Map.Map map, out int row)
        {
            var bounds = entity.GetRectangle();
            row = (bounds.Bottom - 1) / Global.TileSize + 1;
            if (row * Global.TileSize - bounds.Bottom > SupportTolerance) return false;

            bool found = false;
            for (int x = bounds.Left / Global.TileSize; x <= (bounds.Right - 1) / Global.TileSize; x++)
            {
                var tile = map.GetTileAt(x, row);
                if (tile == null || tile.IsOccupied) return false;
                found |= IsPlatform(tile);
            }
            return found;
        }

        private static bool IsIgnored(int row, Entity.Entity entity) => row * Global.TileSize < entity.IgnorePlatformsAbove;
    }
}
