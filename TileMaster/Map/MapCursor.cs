using Microsoft.Xna.Framework;

namespace TileMaster.Map
{
    /// <summary>The place of the world the mouse is at.</summary>
    public readonly struct MapCursor
    {
        /// <summary>In pixels.</summary>
        public Vector2 Position { get; }
        /// <summary>The column and the row of the tile.</summary>
        public int GridX { get; }
        public int GridY { get; }
        /// <summary>The GlobalId of the tile.</summary>
        public int TileId { get; }
        /// <summary>1-based, like all chunk ids.</summary>
        public int ChunkId { get; }

        public Point Grid => new Point(GridX, GridY);
        /// <summary>The center of the tile, in pixels.</summary>
        public Vector2 TileCenter => new Vector2((GridX + 0.5f) * Global.TileSize, (GridY + 0.5f) * Global.TileSize);

        public MapCursor(Map map, Vector2 position)
        {
            Position = position;
            GridX = (int)(position.X / Global.TileSize);
            GridY = (int)(position.Y / Global.TileSize);
            TileId = GridY * map.TilesWide + GridX;
            ChunkId = 1 + GridY / Global.ChunkSize * map.ChunksPerRow + GridX / Global.ChunkSize;
        }
    }
}
