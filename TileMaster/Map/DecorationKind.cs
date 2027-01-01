using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Model;

namespace TileMaster.Map
{
    /// <summary>
    /// A kind of decoration that lies on the ground only to be looked at, like bones or crystals. Nothing collides with it, it
    /// gives nothing when it is broken, and whatever is placed there takes its place. New worlds get them from
    /// <see cref="WorldDecorator.ScatterDecorations"/>.
    /// </summary>
    /// <remarks>
    /// Most take several tiles. Each of them has the <see cref="Type"/>, its <see cref="BaseTile.MultiTileOffset"/> to the top left
    /// one and, in <see cref="BaseTile.TextureId"/>, the id of the sprite. All of it is saved with the tile.
    /// </remarks>
    public class DecorationKind
    {
        public TileType Type { get; private init; }

        /// <summary>The blocks it lies on.</summary>
        private TileType[] Grounds { get; init; }

        /// <summary>The layers of the world where it is found.</summary>
        private Layer[] Layers { get; init; }

        /// <summary>How likely one is on each block where it can be, from 0 to 1. Those without room for it stay empty.</summary>
        public double Chance { get; private init; }

        private static readonly Layer[] Caves = { Layer.Caverns, Layer.Underground, Layer.Underworld };
        private static readonly Layer[] Everywhere = { Layer.Surface, Layer.Caverns, Layer.Underground, Layer.Underworld };

        public static readonly DecorationKind[] All =
        {
            // Of the surface
            new DecorationKind { Type = TileType.DeadWood, Grounds = new[] { TileType.DirtWithGrass, TileType.DarkForestGrass }, Layers = new[] { Layer.Surface }, Chance = 0.05 },
            new DecorationKind { Type = TileType.MossyRocks, Grounds = new[] { TileType.DirtWithGrass, TileType.DarkForestGrass }, Layers = Everywhere, Chance = 0.16 },
            new DecorationKind { Type = TileType.SandstoneRocks, Grounds = new[] { TileType.Sand, TileType.Sandstone }, Layers = Everywhere, Chance = 0.1 },
            new DecorationKind { Type = TileType.IceRocks, Grounds = new[] { TileType.Snow, TileType.Ice }, Layers = Everywhere, Chance = 0.16 },
            // Of the caves
            new DecorationKind { Type = TileType.FungalRocks, Grounds = new[] { TileType.FungalGrass, TileType.Mud }, Layers = Caves, Chance = 0.14 },
            new DecorationKind { Type = TileType.MinerRelics, Grounds = new[] { TileType.Stone, TileType.Dirt }, Layers = new[] { Layer.Caverns, Layer.Underground }, Chance = 0.012 },
            new DecorationKind { Type = TileType.Crystals, Grounds = new[] { TileType.Stone, TileType.Granite }, Layers = new[] { Layer.Underground, Layer.Underworld }, Chance = 0.05 },
            // Of both, in the desert and in the caves
            new DecorationKind { Type = TileType.Bones, Grounds = new[] { TileType.Sand, TileType.Sandstone }, Layers = Everywhere, Chance = 0.07 },
            new DecorationKind { Type = TileType.Bones, Grounds = new[] { TileType.Stone, TileType.Dirt, TileType.Granite }, Layers = Caves, Chance = 0.02 },
            new DecorationKind { Type = TileType.Bones, Grounds = new[] { TileType.Ash, TileType.AshGrass, TileType.Basalt }, Layers = new[] { Layer.Underworld }, Chance = 0.05 },
            new DecorationKind { Type = TileType.Bones, Grounds = new[] { TileType.DungeonBrick }, Layers = Caves, Chance = 0.05 },
            new DecorationKind { Type = TileType.GraniteRubble, Grounds = new[] { TileType.Granite }, Layers = Everywhere, Chance = 0.16 },
            new DecorationKind { Type = TileType.Rubble, Grounds = new[] { TileType.Stone, TileType.Dirt }, Layers = Everywhere, Chance = 0.13 }
        };

        private static readonly HashSet<int> Types = All.Select(kind => (int)kind.Type).ToHashSet();

        public static bool IsDecoration(int? tileId) => tileId is int id && Types.Contains(id);

        public bool IsFoundOn(int groundId, Layer layer) => Array.IndexOf(Grounds, (TileType)groundId) >= 0 && Array.IndexOf(Layers, layer) >= 0;

        /// <summary>What it can look like, from the biggest to the smallest.</summary>
        public IReadOnlyList<RectangleData> Sprites => GetSprites((int)Type);

        /// <summary>The sprites in TileMap.json with the name of the type and a number, starting at 1.</summary>
        private static List<RectangleData> GetSprites(int tileId)
        {
            var sprites = new List<RectangleData>();
            while (Global.AtlasMap.TryGetValue($"{(TileType)tileId}{sprites.Count + 1}", out var sprite)) sprites.Add(sprite);
            return sprites;
        }

        /// <summary>The sprite of a tile, or null if it was not put there by <see cref="Place"/> but on its own, like with a command.</summary>
        private static RectangleData GetSprite(Tile tile) => GetSprites(tile.TileId).Find(sprite => sprite.TextureId == tile.TextureId);

        /// <summary>Puts one in the map. There must be room for it.</summary>
        /// <param name="left">Its left column.</param>
        /// <param name="bottom">Its lowest row, right above the ground.</param>
        /// <param name="sprite">One of <see cref="Sprites"/>.</param>
        public void Place(Map map, int left, int bottom, RectangleData sprite)
        {
            int width = sprite.Rectangle.Width / Global.TileSize, height = sprite.Rectangle.Height / Global.TileSize;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var tile = map.GetTileAt(left + x, bottom - height + 1 + y);
                    map.SetTile(tile, (int)Type);
                    tile.TextureId = sprite.TextureId;
                    tile.MultiTileOffset = new Point(-x, -y);
                    ApplyTexture(tile);
                }
            }
        }

        /// <summary>Gives a tile of a decoration its part of the sprite.</summary>
        public static void ApplyTexture(Tile tile)
        {
            int size = Global.TileSize;
            var origin = (GetSprite(tile) ?? Global.AtlasMap[$"{(TileType)tile.TileId}1"]).Rectangle;
            tile.SourceRectangle = new Rectangle(origin.X - tile.MultiTileOffset.X * size, origin.Y - tile.MultiTileOffset.Y * size, size, size);
        }

        /// <summary>Takes away the whole decoration that a tile is part of. Does nothing if there is none.</summary>
        public static void Remove(Map map, Tile tile)
        {
            if (!IsDecoration(tile?.TileId)) return;

            int tileId = tile.TileId;
            var size = GetSprite(tile)?.Rectangle.Size ?? new Point(Global.TileSize);
            int left = tile.X + tile.MultiTileOffset.X, top = tile.Y + tile.MultiTileOffset.Y;
            for (int y = 0; y < size.Y / Global.TileSize; y++)
            {
                for (int x = 0; x < size.X / Global.TileSize; x++)
                {
                    var part = map.GetTileAt(left + x, top + y);
                    if (part == null || part.TileId != tileId || part.MultiTileOffset != new Point(-x, -y)) continue;

                    // No longer a decoration, or SetTileAsAir would come back here
                    part.TileId = (int)TileType.Air;
                    part.MultiTileOffset = Point.Zero;
                    map.SetTileAsAir(part);
                }
            }
        }
    }
}
