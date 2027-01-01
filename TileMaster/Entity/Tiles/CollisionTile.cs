using Microsoft.Xna.Framework;

namespace TileMaster.Entity.Tiles
{
    public class CollisionTile : Tile
    {
        /// <summary>
        /// The amount of water in the tile, from 0 to <see cref="Manager.WaterManager.Full"/>.
        /// Change it with <see cref="Manager.WaterManager.SetWater"/> so the water around it reacts.
        /// </summary>
        public ushort Water { get; set; }

        /// <summary>
        /// Whether what <see cref="Water"/> measures is lava instead of water. A tile never holds both, and an empty one is never lava.
        /// </summary>
        public bool IsLava { get; set; }

        /// <summary>
        /// The colors of the wires in the tile, a bit for each <see cref="Enums.WireColor"/>. They stay when the block changes.
        /// Change them with <see cref="Manager.WiringManager"/>.
        /// </summary>
        public ushort Wires { get; set; }

        /// <summary>Whether the lever placed here was pulled to its other side. It only changes how it looks.</summary>
        public bool IsLeverPulled { get; set; }

        protected override bool ShowsPulledLever => IsLeverPulled;

        /// <summary>Whether water covers most of the tile.</summary>
        public bool IsSubmerged => Water >= Manager.WaterManager.Full / 2;

        public override bool IsPlacedLightOut => PlacedItem?.GoesOutUnderwater == true && IsSubmerged && !IsLava;

        //needed by deserialization
        public CollisionTile() { }

        //constructor for map generation
        public CollisionTile(Tile refTile, int x, int y, int positionOnChunk, int blockId)
        {
            IsOccupied = refTile.IsOccupied;
            ColorArgb = refTile.ColorArgb;
            IsSolid = refTile.IsSolid;
            GlobalId = blockId;
            Name = refTile.Name;
            TileId = refTile.TileId;
            TextureId = refTile.TextureId;
            TextureName = refTile.TextureName;
            LocalId = positionOnChunk;
            Color = refTile.Color;
            X = x;
            Y = y;
        }

        public BackgroundTile ToBackgroundTile()
        {
            var bgTile = new BackgroundTile();
            bgTile.X = X;
            bgTile.Y = Y;
            bgTile.GlobalId = GlobalId;
            bgTile.IsOccupied = IsOccupied;
            bgTile.ColorArgb = ColorArgb;
            bgTile.IsSolid = IsSolid;
            bgTile.Name = Name;
            bgTile.TileId = TileId;
            bgTile.TextureId = TextureId;
            bgTile.TextureName = TextureName;
            bgTile.Color = Color;
            return bgTile;
        }
    }
}
