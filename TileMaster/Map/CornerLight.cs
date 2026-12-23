using Microsoft.Xna.Framework;
using System;
using TileMaster.Entity.Tiles;

namespace TileMaster.Map
{
    /// <summary>Light at the four corners of a tile.</summary>
    public readonly record struct QuadLight(Color TopLeft, Color TopRight, Color BottomLeft, Color BottomRight)
    {
        public QuadLight(Color color) : this(color, color, color, color) { }

        /// <summary>The same change on every corner.</summary>
        public QuadLight Select(Func<Color, Color> change) =>
            new QuadLight(change(TopLeft), change(TopRight), change(BottomLeft), change(BottomRight));
    }

    /// <summary>
    /// The light where the corners of the tiles meet: the average of the tiles around each corner. Neighbours share
    /// their corners, so the light has no steps between them. Only affects drawing, not the light of the tiles.
    /// </summary>
    public class CornerLight
    {
        /// <summary>Light left at the corners that touch a tile casting a shadow, from 0 to 1.</summary>
        public const float ShadowBrightness = 0.45f;

        private Rectangle area;
        private int stride;
        private Color[] corners = Array.Empty<Color>();
        // Light of the tiles in the area and one more on every side. Alpha is 0 where there is no tile
        private Color[] tiles = Array.Empty<Color>();
        private bool[] shadows = Array.Empty<bool>();

        /// <summary>Reads the light around <paramref name="area"/> (tile coordinates). Reuses its buffers.</summary>
        /// <param name="castsShadow">
        /// Whether something in front of the tile at a position darkens the corners it touches. The shadow fades out over
        /// the next tile. Without it there are no shadows.
        /// </param>
        public void Update(Rectangle area, Func<int, int, Tile> getTile, Func<int, int, bool> castsShadow = null)
        {
            this.area = area;
            stride = area.Width + 1;
            int tileStride = area.Width + 2;
            int rows = area.Height + 2;
            if (corners.Length < stride * (area.Height + 1)) corners = new Color[stride * (area.Height + 1)];
            if (tiles.Length < tileStride * rows) tiles = new Color[tileStride * rows];
            if (shadows.Length < tileStride * rows) shadows = new bool[tileStride * rows];

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < tileStride; x++)
                {
                    tiles[y * tileStride + x] = getTile(area.X + x - 1, area.Y + y - 1)?.GetLight() ?? Color.Transparent;
                    shadows[y * tileStride + x] = castsShadow != null && castsShadow(area.X + x - 1, area.Y + y - 1);
                }
            }

            for (int y = 0; y <= area.Height; y++)
            {
                for (int x = 0; x <= area.Width; x++)
                {
                    int i = y * tileStride + x;
                    Color corner = Average(tiles[i], tiles[i + 1], tiles[i + tileStride], tiles[i + tileStride + 1]);
                    if (shadows[i] || shadows[i + 1] || shadows[i + tileStride] || shadows[i + tileStride + 1])
                    {
                        corner = new Color((int)(corner.R * ShadowBrightness), (int)(corner.G * ShadowBrightness), (int)(corner.B * ShadowBrightness));
                    }
                    corners[y * stride + x] = corner;
                }
            }
        }

        /// <summary>The light at the corners of a tile inside the area of the last <see cref="Update"/>.</summary>
        public QuadLight Get(int x, int y)
        {
            int i = (y - area.Y) * stride + x - area.X;
            return new QuadLight(corners[i], corners[i + 1], corners[i + stride], corners[i + stride + 1]);
        }

        private static Color Average(Color a, Color b, Color c, Color d)
        {
            int count = (a.A > 0 ? 1 : 0) + (b.A > 0 ? 1 : 0) + (c.A > 0 ? 1 : 0) + (d.A > 0 ? 1 : 0);
            if (count == 0) return Color.Black;
            return new Color((a.R + b.R + c.R + d.R) / count, (a.G + b.G + c.G + d.G) / count, (a.B + b.B + c.B + d.B) / count);
        }
    }
}
