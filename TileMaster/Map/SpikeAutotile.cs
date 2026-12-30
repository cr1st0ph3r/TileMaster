using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Map
{
    /// <summary>
    /// Gives stalactites and stalagmites the rock of the block they grow from: granite, or stone for all the others.
    /// Also knows which block that is, and whether it still holds them.
    /// </summary>
    public static class SpikeAutotile
    {
        /// <summary>Where the block that a tile grows from is: -1 above a stalactite, 1 below a stalagmite, and 0 for all other tiles.</summary>
        public static int GetRootSide(int? tileId) => (TileType?)tileId switch { TileType.Stalactite => -1, TileType.Stalagmite => 1, _ => 0 };

        /// <summary>Whether a block has a flat side for a spike to grow from.</summary>
        /// <param name="rootSide">See <see cref="GetRootSide"/>.</param>
        public static bool CanHold(Tile root, int rootSide)
        {
            if (root?.IsSolid != true) return false;
            // The first two slopes are flat at the bottom, and the other two at the top
            return !root.IsSlope || (rootSide < 0 ? root.SlopeRotation < 2 : root.SlopeRotation >= 2);
        }

        /// <summary>Updates the texture of a stalactite or stalagmite. Others don't change.</summary>
        public static void Apply(Map map, Tile tile)
        {
            int rootSide = GetRootSide(tile?.TileId);
            if (rootSide == 0) return;

            var root = map.GetTileAt(tile.X, tile.Y + rootSide);
            // Without the block, or while its chunk is not loaded, it stays as it was
            if (root == null || !root.IsSolid) return;

            string texture = (root.TileId == (int)TileType.Granite ? "Granite" : "") + (rootSide < 0 ? "Stalactite1" : "Stalagmite1");
            if (tile.TextureName == texture) return;
            tile.TextureName = texture;
            tile.SourceRectangle = Global.AtlasMap[texture].GetVariant(tile.X, tile.Y);
        }
    }
}
