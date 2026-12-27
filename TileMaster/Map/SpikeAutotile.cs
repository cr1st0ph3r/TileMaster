using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Map
{
    /// <summary>
    /// Gives stalactites and stalagmites the rock of the block they grow from: granite, or stone for all the others.
    /// </summary>
    public static class SpikeAutotile
    {
        /// <summary>Updates the texture of a stalactite or stalagmite. Others don't change.</summary>
        public static void Apply(Map map, Tile tile)
        {
            if (tile == null) return;
            bool hangs = tile.TileId == (int)TileType.Stalactite;
            if (!hangs && tile.TileId != (int)TileType.Stalagmite) return;

            var root = map.GetTileAt(tile.X, tile.Y + (hangs ? -1 : 1));
            // Without the block, or while its chunk is not loaded, it stays as it was
            if (root == null || !root.IsSolid) return;

            string texture = (root.TileId == (int)TileType.Granite ? "Granite" : "") + (hangs ? "Stalactite1" : "Stalagmite1");
            if (tile.TextureName == texture) return;
            tile.TextureName = texture;
            tile.SourceRectangle = Global.AtlasMap[texture].GetVariant(tile.X, tile.Y);
        }
    }
}
