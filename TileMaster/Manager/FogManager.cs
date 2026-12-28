using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace TileMaster.Manager
{
    /// <summary>
    /// The fog on screen. Most of it is behind the blocks, where it hides the landscape, and a thin veil goes in front of
    /// everything under the open sky. Both are banks that drift with the wind. It is only for show.
    /// </summary>
    public class FogManager
    {
        /// <summary>Opacity of the thickest banks behind the blocks, for each of the <see cref="Sheets"/>.</summary>
        private const float BackOpacity = 0.6f;

        /// <summary>The same in front of them. Low, to see the player and the enemies well.</summary>
        private const float FrontOpacity = 0.2f;

        /// <summary>How many tiles the fog in front gets below a roof or an overhang.</summary>
        public const int Reach = 8;

        /// <summary>Opacity of the thinnest parts, compared with the thickest ones.</summary>
        public const float MinDensity = 0.3f;

        /// <summary>How much lighter the fog is than the horizon, or it would not be seen in front of it.</summary>
        private const float Lightness = 1.25f;

        /// <summary>Width and height of the texture, which repeats in every direction. One of its pixels is one on screen.</summary>
        public const int TextureSize = 512;

        /// <summary>
        /// The texture is drawn once for each, on top of each other. Their different speeds make the banks change shape,
        /// and hide that they repeat.
        /// </summary>
        private static readonly (float Speed, Point Offset)[] Sheets =
        {
            (14f, new Point(0, 0)),
            (-6f, new Point(190, 270)),
        };

        private Texture2D texture;
        /// <summary>How far each sheet has moved, in pixels.</summary>
        private readonly float[] drift = new float[Sheets.Length];

        public void Update(GameTime gameTime)
        {
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
            for (int i = 0; i < Sheets.Length; i++) drift[i] = (drift[i] + Sheets[i].Speed * seconds) % TextureSize;
        }

        /// <summary>Draws the fog behind the blocks, in its own sprite batch. Walls and blocks drawn later keep it out of caves and houses.</summary>
        /// <param name="visibleArea">The area on screen, in world pixels.</param>
        /// <param name="amount">How thick the fog is, from 0 to 1.</param>
        /// <param name="horizon">Colour of the sky at the horizon.</param>
        public void DrawBack(SpriteBatch spriteBatch, Matrix transform, Rectangle visibleArea, float amount, Color horizon)
        {
            if (amount <= 0f) return;
            Draw(spriteBatch, transform, new[] { (visibleArea, 1f) }, GetColor(horizon) * (BackOpacity * amount));
        }

        /// <summary>Draws the veil in front of what is under the open sky or next to it, in its own sprite batch.</summary>
        /// <param name="visibleTiles">The area on screen, in tiles.</param>
        public void DrawFront(SpriteBatch spriteBatch, Matrix transform, Map.Map map, Rectangle visibleTiles, float amount, Color horizon)
        {
            if (amount <= 0f) return;
            Draw(spriteBatch, transform, GetVeil(map, visibleTiles), GetColor(horizon) * (FrontOpacity * amount));
        }

        /// <summary>
        /// The areas with fog in front, in world pixels, and how thick it is in each, from 0 to 1. Under the open sky there is one
        /// for each column of tiles. From there it gets below roofs and overhangs without a wall, a bit thinner on each tile.
        /// </summary>
        public static IEnumerable<(Rectangle Area, float Amount)> GetVeil(Map.Map map, Rectangle visibleTiles)
        {
            // Also what comes in from the sides of the screen
            int left = visibleTiles.Left - Reach, width = visibleTiles.Width + 2 * Reach;
            var bottoms = new int[width];
            for (int i = 0; i < width; i++)
            {
                int x = left + i;
                bottoms[i] = FindBottom(map, x, visibleTiles.Top, visibleTiles.Bottom);
                if (bottoms[i] > visibleTiles.Top && x >= visibleTiles.Left && x < visibleTiles.Right)
                {
                    yield return (new Rectangle(x * Global.TileSize, visibleTiles.Top * Global.TileSize, Global.TileSize, (bottoms[i] - visibleTiles.Top) * Global.TileSize), 1f);
                }
            }

            var amounts = new float[width];
            var isAir = new bool[width];
            for (int y = visibleTiles.Top; y < visibleTiles.Bottom; y++)
            {
                for (int i = 0; i < width; i++)
                {
                    bool isOpen = y < bottoms[i];
                    bool wasAir = isAir[i];
                    bool isBlocked = IsBlocked(map, left + i, y);
                    isAir[i] = !isBlocked && (isOpen || !HasWall(map, left + i, y));
                    // The top of the ground is covered like the air above it
                    amounts[i] = isOpen ? 1f : isBlocked && wasAir ? amounts[i] : 0f;
                }
                for (int i = 1; i < width; i++) Spread(i - 1, i);
                for (int i = width - 2; i >= 0; i--) Spread(i + 1, i);

                for (int i = Reach; i < width - Reach; i++)
                {
                    if (y >= bottoms[i] && amounts[i] > 0f)
                    {
                        yield return (new Rectangle((left + i) * Global.TileSize, y * Global.TileSize, Global.TileSize, Global.TileSize), amounts[i]);
                    }
                }
            }

            void Spread(int from, int to)
            {
                if (isAir[from] && isAir[to]) amounts[to] = Math.Max(amounts[to], amounts[from] - 1f / Reach);
            }
        }

        /// <summary>The row below the last one with fog. It covers the block or water where it ends, so slopes leave no gap.</summary>
        private static int FindBottom(Map.Map map, int x, int top, int end)
        {
            if (!RainManager.IsUnderOpenSky(map, new Vector2(x, top) * Global.TileSize)) return top;
            for (int y = top; y < end; y++)
            {
                if (IsBlocked(map, x, y)) return y + 1;
                if (HasWall(map, x, y)) return y;
            }
            return end;
        }

        private static bool IsBlocked(Map.Map map, int x, int y) => map.GetTileAt(x, y) is { } tile && (tile.IsSolid || tile.Water > 0);

        /// <summary>Whether it is dark behind a tile, as in caves and houses.</summary>
        private static bool HasWall(Map.Map map, int x, int y) => map.IsBelowSky(y) || map.GetBackgroundTileAt(x, y) is { TileId: not 0 };

        private void Draw(SpriteBatch spriteBatch, Matrix transform, IEnumerable<(Rectangle Area, float Amount)> areas, Color color)
        {
            texture ??= CreateTexture(spriteBatch.GraphicsDevice);
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointWrap, null, null, null, transform);
            foreach (var (area, amount) in areas)
            {
                for (int i = 0; i < Sheets.Length; i++)
                {
                    // Fixed to the world, so it doesn't follow the camera
                    var source = new Rectangle(
                        Wrap(area.X - (int)MathF.Floor(drift[i]) + Sheets[i].Offset.X), Wrap(area.Y + Sheets[i].Offset.Y), area.Width, area.Height);
                    spriteBatch.Draw(texture, area, source, color * amount);
                }
            }
            spriteBatch.End();
        }

        private static int Wrap(int value) => (value % TextureSize + TextureSize) % TextureSize;

        private static Color GetColor(Color horizon) => new Color(horizon.ToVector3() * Lightness);

        private static Texture2D CreateTexture(GraphicsDevice device)
        {
            var density = CreateDensity(new Random(4321)); // the same banks every time
            var pixels = new Color[density.Length];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.White * density[i];
            var texture = new Texture2D(device, TextureSize, TextureSize);
            texture.SetData(pixels);
            return texture;
        }

        /// <summary>How thick the fog is at each pixel, from <see cref="MinDensity"/> to 1. Goes on smoothly from each edge to the opposite one.</summary>
        public static float[] CreateDensity(Random random)
        {
            var density = new float[TextureSize * TextureSize];
            float strength = 0.5f;
            // From large banks to small wisps, all wider than tall
            for (int columns = 2; columns <= 16; columns *= 2, strength /= 2f)
            {
                int rows = columns * 2;
                var points = new float[columns * rows];
                for (int i = 0; i < points.Length; i++) points[i] = random.NextSingle();
                float GetPoint(int column, int row) => points[row % rows * columns + column % columns];

                for (int y = 0; y < TextureSize; y++)
                {
                    float gridY = y * rows / (float)TextureSize;
                    int row = (int)gridY;
                    for (int x = 0; x < TextureSize; x++)
                    {
                        float gridX = x * columns / (float)TextureSize;
                        int column = (int)gridX;
                        float upper = MathHelper.SmoothStep(GetPoint(column, row), GetPoint(column + 1, row), gridX - column);
                        float lower = MathHelper.SmoothStep(GetPoint(column, row + 1), GetPoint(column + 1, row + 1), gridX - column);
                        density[y * TextureSize + x] += strength * MathHelper.SmoothStep(upper, lower, gridY - row);
                    }
                }
            }
            // The sum is mostly around the middle: spread it out
            for (int i = 0; i < density.Length; i++) density[i] = MathHelper.SmoothStep(MinDensity, 1f, (density[i] - 0.2f) / 0.55f);
            return density;
        }
    }
}
