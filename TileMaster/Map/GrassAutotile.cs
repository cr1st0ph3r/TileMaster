using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;

namespace TileMaster.Map
{
    /// <summary>
    /// Picks the grass texture of dirt and grass tiles, and of mud and fungal grass, from their neighbours (quadrant autotiling).
    /// </summary>
    /// <remarks>
    /// Each tile is split into four 8x8 quadrants: 0 top-left, 1 top-right, 2 bottom-right, 3 bottom-left.
    /// A quadrant looks at its two orthogonal neighbours and the diagonal between them and becomes one of
    /// five pieces (<see cref="QuadrantState"/>). The four states form a key (0..624) that points to a tile
    /// composed at startup by <see cref="BuildAtlas"/>, so every combination is covered with one draw call.
    /// Bottom edges never get grass, so the undersides of overhangs stay dirt. Only fungal grass grows there too.
    /// Fungal grass has the same tiles in its own colors, to the right of the others in the atlas.
    /// </remarks>
    public static class GrassAutotile
    {
        /// <summary>Texture name given to tiles that use a composed grass texture.</summary>
        public const string TextureName = "GrassAuto";

        public const int StateCount = 5;
        public const int KeyCount = StateCount * StateCount * StateCount * StateCount;
        private const int KeysPerRow = 25;

        /// <summary>
        /// Width of the composed atlas in pixels. It is wide so that it doesn't get taller than 4096 pixels, the most that
        /// graphics cards have to support in the profile the game uses (Reach).
        /// </summary>
        private const int AtlasWidth = 2048;

        /// <summary>Y offset of the composed tiles in <see cref="Global.Atlas"/>: right below the original atlas.</summary>
        public static int AtlasOriginY { get; private set; } = 96;

        public enum QuadrantState
        {
            None = 0,
            /// <summary>Grass along the quadrant's first orthogonal side (top for quadrant 0, rotating clockwise).</summary>
            EdgeA = 1,
            /// <summary>Grass along the quadrant's second orthogonal side (left for quadrant 0, rotating clockwise).</summary>
            EdgeB = 2,
            OuterCorner = 3,
            InnerCorner = 4
        }

        // Neighbour offsets per quadrant, clockwise from top-left: side A, side B, diagonal.
        private static readonly Point[] SideA = { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };
        private static readonly Point[] SideB = { new Point(-1, 0), new Point(0, -1), new Point(1, 0), new Point(0, 1) };
        private static readonly Point[] Diagonal = { new Point(-1, -1), new Point(1, -1), new Point(1, 1), new Point(-1, 1) };

        /// <summary>
        /// Whether the tile's look is handled by the autotiler: plain dirt, mud and grass blocks, not slopes.
        /// </summary>
        public static bool Handles(Tile tile)
        {
            return tile != null && !tile.IsSlope &&
                   (GrassManager.IsGrass(tile.TileId) || GrassManager.GetGrassOf(tile.TileId) != null);
        }

        public static int EncodeKey(QuadrantState q0, QuadrantState q1, QuadrantState q2, QuadrantState q3)
        {
            return (int)q0 + StateCount * ((int)q1 + StateCount * ((int)q2 + StateCount * (int)q3));
        }

        public static QuadrantState DecodeQuadrant(int key, int quadrant)
        {
            for (int i = 0; i < quadrant; i++) key /= StateCount;
            return (QuadrantState)(key % StateCount);
        }

        /// <param name="isFungal">Whether it is mud and fungal grass instead of dirt and grass.</param>
        public static Rectangle GetSourceRectangle(int key, bool isFungal = false)
        {
            int size = Global.TileSize;
            return new Rectangle((key % KeysPerRow + (isFungal ? KeysPerRow : 0)) * size, AtlasOriginY + (key / KeysPerRow) * size, size, size);
        }

        /// <summary>
        /// Computes the autotile key of a dirt, mud or grass tile from the current map state.
        /// </summary>
        public static int ComputeKey(Map map, Tile tile)
        {
            bool isGrass = GrassManager.IsGrass(tile.TileId);
            int key = 0;
            int multiplier = 1;
            for (int q = 0; q < 4; q++)
            {
                var state = ComputeQuadrant(map, tile, q, isGrass);
                key += (int)state * multiplier;
                multiplier *= StateCount;
            }
            return key;
        }

        private static QuadrantState ComputeQuadrant(Map map, Tile tile, int q, bool isGrass)
        {
            var aPos = new Point(tile.X + SideA[q].X, tile.Y + SideA[q].Y);
            var bPos = new Point(tile.X + SideB[q].X, tile.Y + SideB[q].Y);

            bool isFungal = IsFungal(tile);
            bool aOpen = isGrass && IsEdgeSide(SideA[q], isFungal) && IsOpen(map, aPos.X, aPos.Y);
            bool bOpen = isGrass && IsEdgeSide(SideB[q], isFungal) && IsOpen(map, bPos.X, bPos.Y);

            if (aOpen && bOpen) return QuadrantState.OuterCorner;
            if (aOpen) return QuadrantState.EdgeA;
            if (bOpen) return QuadrantState.EdgeB;

            // Inner corner: both sides covered, diagonal open, and grass on one of the sides whose edge
            // has to be finished. Only the top corners, unless it is fungal: the other grass never wraps around the bottom of a block.
            if (IsEdgeSide(Diagonal[q], isFungal))
            {
                var a = GetTile(map, aPos.X, aPos.Y);
                var b = GetTile(map, bPos.X, bPos.Y);
                bool aSolid = a == null || a.IsSolid;
                bool bSolid = b == null || b.IsSolid;
                if (aSolid && bSolid && IsOpen(map, tile.X + Diagonal[q].X, tile.Y + Diagonal[q].Y) &&
                    (IsGrassBlock(a, tile) || IsGrassBlock(b, tile) || IsFungalSlope(a, q) || IsFungalSlope(b, q)))
                {
                    return QuadrantState.InnerCorner;
                }
            }
            return QuadrantState.None;
        }

        // Grass is drawn on the top and the sides of a block, and only the fungal one on its bottom.
        private static bool IsEdgeSide(Point offset, bool isFungal) => isFungal || offset.Y <= 0;

        /// <summary>Whether a tile is a full block of the grass that grows on, or is, the block next to it.</summary>
        private static bool IsGrassBlock(Tile tile, Tile next) =>
            tile != null && GrassManager.IsGrass(tile.TileId) && !tile.IsSlope && IsFungal(tile) == IsFungal(next);

        /// <summary>
        /// Whether a tile is a slope of fungal grass facing the corner of a quadrant. The block behind the joint of two slopes
        /// continues their grass there. The rotations of slopes go clockwise from the top left, like the quadrants.
        /// </summary>
        private static bool IsFungalSlope(Tile tile, int q) =>
            tile != null && tile.IsSlope && tile.SlopeRotation == q && tile.TileId == (int)TileType.FungalGrass;

        private static bool IsFungal(Tile tile) => GrassManager.IsFungal(tile.TileId);

        /// <summary>
        /// Whether grass can be seen on the side of a block facing this position.
        /// Above the map counts as open; the map's other borders and chunks that are not loaded count as covered.
        /// </summary>
        private static bool IsOpen(Map map, int x, int y)
        {
            if (y < 0) return true;
            var tile = GetTile(map, x, y);
            return tile != null && !tile.IsSolid;
        }

        private static Tile GetTile(Map map, int x, int y)
        {
            if (x < 0 || y < 0 || x >= map.TilesWide || y >= map.TilesHigh) return null;
            return map.GetTileAt(x, y);
        }

        /// <summary>
        /// Updates the texture of a dirt, mud or grass tile. Plain dirt and mud keep their variant.
        /// </summary>
        /// <returns>True when the tile's texture changed.</returns>
        public static bool Apply(Map map, Tile tile)
        {
            if (!Handles(tile)) return false;

            int key = ComputeKey(map, tile);
            if (key == 0 && !GrassManager.IsGrass(tile.TileId))
            {
                if (tile.TextureName != TextureName && !tile.TextureName.StartsWith("DirtWithGrass") && tile.Rotation == 0f)
                {
                    return false; // already plain
                }
                string plain = IsFungal(tile) ? "Mud1" : "Dirt1";
                tile.TextureName = plain;
                tile.SourceRectangle = Global.AtlasMap[plain].GetVariant(tile.X, tile.Y);
                tile.Rotation = 0f;
                return true;
            }

            var rect = GetSourceRectangle(key, IsFungal(tile));
            if (tile.TextureName == TextureName && tile.SourceRectangle == rect && tile.Rotation == 0f)
            {
                return false;
            }
            tile.TextureName = TextureName;
            tile.SourceRectangle = rect;
            tile.Rotation = 0f;
            return true;
        }

        #region Atlas generation
        /// <summary>
        /// Returns a copy of the atlas with every composed grass, tree, moss and cactus tile, and the edges between materials, appended below it.
        /// </summary>
        /// <remarks>
        /// Pieces are cut from existing atlas tiles, drawn for the top-left quadrant and rotated clockwise for the others:
        /// plain dirt (Dirt1), top edge (DirtWithGrass1), outer corner (DirtWithGrass5) and inner corner (DirtWithGrass6).
        /// Those of the fungal grass are the same ones, with mud in place of the dirt and the blades in other colors.
        /// </remarks>
        public static Texture2D BuildAtlas(GraphicsDevice device, Texture2D atlas)
        {
            var source = new Color[atlas.Width * atlas.Height];
            atlas.GetData(source);
            var result = ComposeFullAtlas(source, atlas.Width, atlas.Height, out int width, out int height);

            var texture = new Texture2D(device, width, height, false, SurfaceFormat.Color);
            texture.SetData(result);
            return texture;
        }

        /// <summary>Pixel work of <see cref="BuildAtlas"/>.</summary>
        public static Color[] ComposeFullAtlas(Color[] source, int sourceWidth, int sourceHeight, out int width, out int height)
        {
            var result = ComposeAtlas(source, sourceWidth, sourceHeight, out width, out height);
            result = TreeAutotile.ComposeAtlas(result, width, height, out height);
            result = MossAutotile.ComposeAtlas(result, width, height, out height);
            result = CactusAutotile.ComposeAtlas(result, width, height, out height);
            return BlendAutotile.ComposeAtlas(result, width, height, out height);
        }

        /// <summary>
        /// First step of <see cref="ComposeFullAtlas"/>: the source atlas with every composed grass tile appended below it.
        /// </summary>
        public static Color[] ComposeAtlas(Color[] source, int sourceWidth, int sourceHeight, out int width, out int height)
        {
            int size = Global.TileSize;
            int half = size / 2;
            int rows = (KeyCount + KeysPerRow - 1) / KeysPerRow;
            width = System.Math.Max(sourceWidth, AtlasWidth);
            height = sourceHeight + rows * size;

            var result = new Color[width * height];
            for (int y = 0; y < sourceHeight; y++)
                System.Array.Copy(source, y * sourceWidth, result, y * width, sourceWidth);

            Color[] Piece(string name)
            {
                var r = Global.AtlasMap[name].Rectangle;
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        pixels[y * size + x] = source[(r.Y + y) * sourceWidth + r.X + x];
                return pixels;
            }

            var dirt = Piece("Dirt1");
            var edge = Piece("DirtWithGrass1");
            var outer = Piece("DirtWithGrass5");
            var inner = Piece("DirtWithGrass6");

            var mud = Piece("Mud1");
            var pieces = (Soil: dirt, Edge: edge, Outer: outer, Inner: inner);
            var fungalPieces = (Soil: mud, Edge: ToFungal(edge, mud), Outer: ToFungal(outer, mud), Inner: ToFungal(inner, mud));

            AtlasOriginY = sourceHeight;
            for (int i = 0; i < KeyCount * 2; i++)
            {
                int key = i % KeyCount;
                bool isFungal = i >= KeyCount;
                var kind = isFungal ? fungalPieces : pieces;

                // Source tile and clockwise quarter turns that put each piece in the top-left quadrant.
                (Color[] Pixels, int Turns) Canonical(QuadrantState state) => state switch
                {
                    QuadrantState.EdgeA => (kind.Edge, 0),       // grass on top
                    QuadrantState.EdgeB => (kind.Edge, 3),       // top rotated to the left
                    QuadrantState.OuterCorner => (kind.Outer, 0),
                    QuadrantState.InnerCorner => (kind.Inner, 0),
                    _ => (kind.Soil, 0)
                };

                var target = GetSourceRectangle(key, isFungal);
                int ox = target.X, oy = target.Y;
                for (int q = 0; q < 4; q++)
                {
                    var (pixels, turns) = Canonical(DecodeQuadrant(key, q));
                    turns = (turns + q) % 4;
                    int qx = (q == 1 || q == 2) ? half : 0;
                    int qy = (q >= 2) ? half : 0;
                    for (int y = qy; y < qy + half; y++)
                        for (int x = qx; x < qx + half; x++)
                        {
                            // Only the blades turn. The clods of the soil are always lit from the top left
                            var pixel = SampleRotated(pixels, size, x, y, turns);
                            bool isSoil = pixel.A > 0 && pixel.G <= pixel.R;
                            result[(oy + y) * width + ox + x] = isSoil ? kind.Soil[y * size + x] : pixel;
                        }
                }
            }
            return result;
        }

        private static readonly Color FungalShadow = new Color(16, 84, 78);
        private static readonly Color FungalMiddle = new Color(58, 190, 132);
        private static readonly Color FungalHighlight = new Color(196, 255, 206);

        /// <summary>Turns a piece of dirt with grass into one of mud with fungal grass.</summary>
        private static Color[] ToFungal(Color[] piece, Color[] mud)
        {
            var result = new Color[piece.Length];
            for (int i = 0; i < piece.Length; i++)
            {
                var pixel = piece[i];
                bool isBlade = pixel.G > pixel.R;
                if (pixel.A == 0) result[i] = pixel;
                else if (!isBlade) result[i] = mud[i];
                else
                {
                    float light = pixel.G / 255f;
                    result[i] = light < 0.6f ? Color.Lerp(FungalShadow, FungalMiddle, light / 0.6f) : Color.Lerp(FungalMiddle, FungalHighlight, (light - 0.6f) / 0.4f);
                }
            }
            return result;
        }

        /// <summary>Pixel (x, y) of the tile after rotating it clockwise by the given quarter turns.</summary>
        private static Color SampleRotated(Color[] pixels, int size, int x, int y, int turns)
        {
            for (int i = 0; i < turns; i++)
            {
                // one clockwise turn: rotated(x, y) = original(y, size - 1 - x)
                int nx = y;
                int ny = size - 1 - x;
                x = nx;
                y = ny;
            }
            return pixels[y * size + x];
        }
        #endregion
    }
}
