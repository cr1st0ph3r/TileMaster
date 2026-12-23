using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;

namespace TileMaster.Map
{
    /// <summary>
    /// Picks the texture of moss blocks from their neighbours: stone with a coat of moss along every open side and corner.
    /// The tiles are drawn at startup and appended to the atlas, like the ones of <see cref="GrassAutotile"/>.
    /// Strands grow out of the floors and ceilings into the tile next to them, see <see cref="DrawStrands"/>.
    /// </summary>
    public static class MossAutotile
    {
        /// <summary>Texture name given to moss blocks.</summary>
        public const string TextureName = "MossAuto1";

        // Key: bits 0-3 open sides (up, right, down, left), bits 4-7 open diagonals (up-right, down-right, down-left, up-left).
        // A diagonal only shows, and is only set, when both sides next to it are covered.
        private const int KeyBits = 8;
        private const int Variants = 3;
        private const int StrandVariants = 4;
        /// <summary>How far the strands reach out of the block, in pixels.</summary>
        private const int StrandLength = 7;
        /// <summary>Thickness of the coat, in pixels.</summary>
        private const int CoatDepth = 4;

        private static readonly Point[] Sides = { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };
        private static readonly Point[] Diagonals = { new Point(1, -1), new Point(1, 1), new Point(-1, 1), new Point(-1, -1) };

        /// <summary>The keys that can happen, and the position of each one in the atlas.</summary>
        private static readonly List<int> Keys = FindKeys();

        private static int TilesPerType => Keys.Count * Variants + StrandVariants;

        private static int atlasOriginY;
        private static int tilesPerRow = 25;

        /// <param name="Dark">Outline and shadows.</param>
        /// <param name="Strand">Upper part of the strands.</param>
        private readonly record struct Palette(Color Dark, Color Middle, Color Bright, Color Strand, Color Tip);

        private static Palette GetPalette(TileType type) => type switch
        {
            TileType.RedMoss => new(new Color(42, 14, 14), new Color(92, 34, 28), new Color(136, 54, 44), new Color(140, 138, 84), new Color(200, 200, 164)),
            TileType.GreenMoss => new(new Color(34, 34, 12), new Color(78, 80, 26), new Color(130, 136, 46), new Color(106, 112, 36), new Color(152, 160, 62)),
            TileType.PurpleMoss => new(new Color(32, 14, 44), new Color(76, 32, 92), new Color(124, 48, 134), new Color(98, 88, 152), new Color(178, 170, 194)),
            TileType.TealMoss => new(new Color(8, 40, 32), new Color(24, 84, 66), new Color(46, 136, 110), new Color(28, 104, 84), new Color(40, 142, 122)),
            TileType.BlueMoss => new(new Color(10, 20, 44), new Color(28, 52, 96), new Color(44, 88, 146), new Color(28, 90, 100), new Color(48, 142, 150)),
            TileType.LavaMoss => new(new Color(78, 8, 4), new Color(226, 62, 4), new Color(255, 128, 8), new Color(142, 58, 32), new Color(255, 236, 132)),
            _ => throw new ArgumentException($"{type} is not a moss", nameof(type))
        };

        private static List<int> FindKeys()
        {
            var keys = new List<int>();
            for (int key = 0; key < 1 << KeyBits; key++)
            {
                if (Normalize(key) == key) keys.Add(key);
            }
            return keys;
        }

        private static int Normalize(int key)
        {
            for (int i = 0; i < 4; i++)
            {
                if ((key & (1 << i | 1 << (i + 1) % 4)) != 0) key &= ~(16 << i);
            }
            return key;
        }

        #region Choosing the tile
        /// <summary>Updates the texture of a moss block.</summary>
        public static void Apply(Map map, Tile tile)
        {
            if (tile == null || !MossManager.IsMoss(tile.TileId)) return;
            tile.TextureName = TextureName;
            tile.SourceRectangle = GetRectangle((TileType)tile.TileId, ComputeKey(map, tile.X, tile.Y), Hash(tile.X, tile.Y) % Variants);
        }

        public static int ComputeKey(Map map, int x, int y)
        {
            int key = 0;
            for (int i = 0; i < 4; i++)
            {
                if (IsOpen(map, x + Sides[i].X, y + Sides[i].Y)) key |= 1 << i;
                if (IsOpen(map, x + Diagonals[i].X, y + Diagonals[i].Y)) key |= 16 << i;
            }
            return Normalize(key);
        }

        /// <summary>Chunks that are not loaded and the borders of the map count as covered.</summary>
        private static bool IsOpen(Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            return tile != null && !tile.IsSolid;
        }

        public static Rectangle GetRectangle(TileType type, int key, int variant) =>
            GetRectangle(type, Keys.IndexOf(key) * Variants + variant);

        private static Rectangle GetRectangle(TileType type, int index)
        {
            int size = Global.TileSize;
            index += Array.IndexOf(MossManager.Types, type) * TilesPerType;
            return new Rectangle(index % tilesPerRow * size, atlasOriginY + index / tilesPerRow * size, size, size);
        }

        private static Rectangle GetStrandRectangle(TileType type, int variant) =>
            GetRectangle(type, Keys.Count * Variants + variant);

        /// <summary>Draws the strands of a moss block over the open tiles above and below it.</summary>
        /// <param name="light">The light at the corners of the block.</param>
        public static void DrawStrands(TileBatch batch, Map map, Tile tile, in QuadLight light)
        {
            if (!MossManager.IsMoss(tile.TileId)) return;

            var area = tile.Rectangle;
            var source = GetStrandRectangle((TileType)tile.TileId, Hash(tile.Y, tile.X) % StrandVariants);
            source = new Rectangle(source.X, source.Bottom - StrandLength, source.Width, StrandLength);
            if (IsOpen(map, tile.X, tile.Y - 1))
            {
                batch.Draw(Global.Atlas, new Rectangle(area.X, area.Top - StrandLength, area.Width, StrandLength), source,
                    new QuadLight(light.TopLeft, light.TopRight, light.TopLeft, light.TopRight));
            }
            if (IsOpen(map, tile.X, tile.Y + 1))
            {
                batch.Draw(Global.Atlas, new Rectangle(area.X, area.Bottom, area.Width, StrandLength), source,
                    new QuadLight(light.BottomLeft, light.BottomRight, light.BottomLeft, light.BottomRight), quarterTurns: 2);
            }
        }
        #endregion

        #region Drawing the tiles
        /// <summary>Appends every moss tile below an atlas. The stone under the moss is the Stone1 tile.</summary>
        public static Color[] ComposeAtlas(Color[] source, int width, int sourceHeight, out int height)
        {
            int size = Global.TileSize;
            tilesPerRow = width / size;
            atlasOriginY = sourceHeight;
            int count = MossManager.Types.Length * TilesPerType;
            height = sourceHeight + (count + tilesPerRow - 1) / tilesPerRow * size;

            var result = new Color[width * height];
            Array.Copy(source, result, width * sourceHeight);

            void Write(Rectangle target, Color[] pixels)
            {
                for (int y = 0; y < size; y++)
                    Array.Copy(pixels, y * size, result, (target.Y + y) * width + target.X, size);
            }

            var stoneArea = Global.AtlasMap["Stone1"].Rectangle;
            var stone = new Color[size * size];
            for (int y = 0; y < size; y++) Array.Copy(source, (stoneArea.Y + y) * width + stoneArea.X, stone, y * size, size);

            foreach (var type in MossManager.Types)
            {
                var palette = GetPalette(type);
                foreach (int key in Keys)
                {
                    for (int variant = 0; variant < Variants; variant++)
                        Write(GetRectangle(type, key, variant), DrawBlock(key, variant, stone, palette));
                }
                for (int variant = 0; variant < StrandVariants; variant++)
                    Write(GetStrandRectangle(type, variant), DrawStrandTile(variant, palette));
            }
            return result;
        }

        private static Color[] DrawBlock(int key, int variant, Color[] stone, Palette palette)
        {
            int size = Global.TileSize;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int noise = Hash(x + variant * 31, y + 57) % 10;
                    pixels[y * size + x] = GetDepth(key, x, y) switch
                    {
                        0 => noise < 7 ? palette.Dark : palette.Middle,
                        1 => noise < 7 ? palette.Bright : palette.Middle,
                        2 => noise < 5 ? palette.Middle : noise < 8 ? palette.Bright : palette.Dark,
                        CoatDepth - 1 when noise < 6 => palette.Dark,
                        // the coat casts a shadow on the stone
                        CoatDepth - 1 or CoatDepth => Color.Lerp(stone[y * size + x], Color.Black, 0.35f),
                        _ => stone[y * size + x]
                    };
                }
            }
            return pixels;
        }

        /// <summary>Pixels between a pixel and the closest open side or corner.</summary>
        private static int GetDepth(int key, int x, int y)
        {
            int last = Global.TileSize - 1;
            Span<int> distance = stackalloc int[] { y, last - x, last - y, x };
            int depth = int.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                if ((key & 1 << i) != 0) depth = Math.Min(depth, distance[i]);
                if ((key & 16 << i) != 0) depth = Math.Min(depth, Math.Max(distance[i], distance[(i + 1) % 4]));
            }
            return depth;
        }

        /// <summary>Strands that stand on the lower edge of the tile. The rest is transparent.</summary>
        private static Color[] DrawStrandTile(int variant, Palette palette)
        {
            int size = Global.TileSize;
            var random = new Random(733 + variant);
            var pixels = new Color[size * size];
            for (int start = random.Next(2); start < size; start += random.Next(2, 5))
            {
                int x = start;
                int length = random.Next(2, StrandLength + 1);
                for (int i = 0; i < length; i++)
                {
                    var color = i == length - 1 && length > 2 ? palette.Tip
                        : i >= length / 2 && length > 3 ? palette.Strand
                        : i == 0 ? palette.Middle : palette.Bright;
                    pixels[(size - 1 - i) * size + x] = color;
                    // they get crooked towards the tip
                    if (i > 0 && random.Next(3) == 0) x = Math.Clamp(x + random.Next(-1, 2), 0, size - 1);
                }
            }
            return pixels;
        }

        private static int Hash(int a, int b)
        {
            uint h = unchecked((uint)(a * 374761393 + b * 668265263));
            h = unchecked((h ^ h >> 13) * 1274126177);
            return (int)((h ^ h >> 16) & 0x7fffffff);
        }
        #endregion
    }
}
