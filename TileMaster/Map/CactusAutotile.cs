using System;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Map
{
    /// <summary>
    /// Picks the texture of cactus tiles from their neighbours, so the stem and its arms are drawn as one shape with
    /// round ends. The tiles are drawn at startup and appended to the atlas, like the ones of <see cref="TreeAutotile"/>.
    /// </summary>
    public static class CactusAutotile
    {
        public const string TextureName = "CactusAuto1";

        // Key: the sides joined to other cactus tiles or to the ground, as bits (up, right, down, left)
        public const int KeyCount = 16;

        private const float Radius = 5f;
        private static readonly Point[] Sides = { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };

        private static int atlasOriginY;

        public static Rectangle GetRectangle(int key)
        {
            const int KeysPerRow = 4;
            int size = Global.TileSize;
            return new Rectangle(key % KeysPerRow * size, atlasOriginY + key / KeysPerRow * size, size, size);
        }

        public static void Apply(Map map, Tile tile)
        {
            if (tile == null || tile.TileId != (int)TileType.Cactus) return;
            tile.TextureName = TextureName;
            tile.SourceRectangle = GetRectangle(ComputeKey(map, tile.X, tile.Y));
        }

        public static int ComputeKey(Map map, int x, int y)
        {
            int key = 0;
            for (int i = 0; i < 4; i++)
            {
                var neighbour = map.GetTileAt(x + Sides[i].X, y + Sides[i].Y);
                if (neighbour == null) continue;
                bool ground = Sides[i].Y > 0 && neighbour.IsSolid;
                if (neighbour.TileId == (int)TileType.Cactus || ground) key |= 1 << i;
            }
            return key;
        }

        /// <summary>Appends every cactus tile below an atlas. The color comes from the Cactus1 tile.</summary>
        public static Color[] ComposeAtlas(Color[] source, int width, int sourceHeight, out int height)
        {
            int size = Global.TileSize;
            atlasOriginY = sourceHeight;
            height = GetRectangle(KeyCount - 1).Bottom;

            var result = new Color[width * height];
            Array.Copy(source, result, width * sourceHeight);

            var origin = Global.AtlasMap["Cactus1"].Rectangle;
            var pixels = Enumerable.Range(0, size * size)
                .Select(i => source[(origin.Y + i / size) * width + origin.X + i % size]).ToList();
            var green = new Color((int)pixels.Average(c => c.R), (int)pixels.Average(c => c.G), (int)pixels.Average(c => c.B));

            for (int key = 0; key < KeyCount; key++)
            {
                var target = GetRectangle(key);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        result[(target.Y + y) * width + target.X + x] = GetPixel(key, x, y, green);
            }
            return result;
        }

        private static Color GetPixel(int key, int x, int y, Color green)
        {
            float dx = x + 0.5f - Global.TileSize / 2f, dy = y + 0.5f - Global.TileSize / 2f;

            // Distance to the closest of the lines that go from the middle to each joined side
            float distance = MathF.Sqrt(dx * dx + dy * dy), across = dx;
            for (int i = 0; i < 4; i++)
            {
                if ((key & 1 << i) == 0 || dx * Sides[i].X + dy * Sides[i].Y < 0) continue;
                float side = Sides[i].X == 0 ? dx : dy;
                if (MathF.Abs(side) > distance) continue;
                distance = MathF.Abs(side);
                across = side;
            }
            if (distance >= Radius) return Color.Transparent;

            // Ribs run along the stem, lit from the top left
            float shade;
            if (distance > Radius - 1) shade = 0.5f;
            else if (across < -3) shade = 1.3f;
            else if (across < -2) shade = 1.15f;
            else if (across < -1) shade = 0.75f;
            else if (across < 1) shade = 1.1f;
            else if (across < 2) shade = 0.7f;
            else shade = 0.85f;

            // Spines
            if (shade > 1 && (x * 5 + y * 3) % 16 == 0) return new Color(226, 224, 178);
            return new Color(Scale(green.R, shade), Scale(green.G, shade), Scale(green.B, shade), 255);
        }

        private static int Scale(byte value, float factor) => Math.Min(255, (int)(value * factor));
    }
}
