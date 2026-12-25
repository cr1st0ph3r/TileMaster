using System;
using Microsoft.Xna.Framework;

namespace TileMaster.Entity.Tiles
{
    public class BackgroundTile : Tile
    {
        public BackgroundTile() { }

        public BackgroundTile(CollisionTile tileType, CollisionTile tileRef)
        {
            IsOccupied = false; // Background tiles are generally not occupied in the collision sense
            IsSolid = false;    // Background tiles are never solid
            GlobalId = tileRef.GlobalId;
            IsEdgeTile = tileRef.IsEdgeTile;
            Name = tileType.Name;
            TileId = tileType.TileId;
            // Texture Logic
            //random???
            Texture = tileType.Texture;
            TextureId = tileType.TextureId;
            TextureName = tileRef.TextureName;
            LocalId = tileRef.LocalId;
            ColorArgb = tileRef.ColorArgb;
            ChunkId = tileRef.ChunkId;

            // Default to a darker color for background tiles if no color is specified
            Color = "Gray";

            X = tileRef.X;
            Y = tileRef.Y;
        }
    }
}
