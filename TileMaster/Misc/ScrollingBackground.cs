using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using TileMaster.Entity;

namespace TileMaster.Misc
{
    public class ScrollingBackground : Component
    {
        private float _layer;
        private List<Texture2D> _textures;
        private readonly Player _player;
        private float _parallaxFactor; // 0 = moves with camera (far background), 1 = moves with world (foreground)
        private bool _constantMove; // For clouds that move on their own
        private float _autoMoveSpeed; // Speed for constant moving backgrounds
        private float _autoScrollOffset; // Accumulated offset for auto-moving backgrounds

        public float Layer
        {
            get { return _layer; }
            set { _layer = value; }
        }

        /// <summary>
        /// Creates a scrolling background.
        /// </summary>
        /// <param name="texture">The texture to use.</param>
        /// <param name="player">Reference to player (unused now but kept for compatibility if needed later).</param>
        /// <param name="parallaxFactor">Multiplier for camera movement. 0 = static sky, 1 = fixed to ground. values in between create depth.</param>
        /// <param name="constantMove">If true, the background scrolls automatically (e.g. clouds).</param>
        /// <param name="autoMoveSpeed">Speed of automatic scrolling in pixels per second.</param>
        public ScrollingBackground(Texture2D texture, Player player, float parallaxFactor, bool constantMove = false, float autoMoveSpeed = 0f)
          : this(new List<Texture2D>() { texture }, player, parallaxFactor, constantMove, autoMoveSpeed)
        {
        }

        /// <summary>
        /// Size in pixels of the cells used to find the non-transparent parts of the texture.
        /// </summary>
        public const int RegionCellSize = 32;

        /// <summary>
        /// The parts of the texture that contain visible pixels. Only these are drawn, so fully
        /// transparent areas cost no fill rate.
        /// </summary>
        private readonly List<Rectangle> _regions;

        /// <summary>
        /// True when it hides everything behind it, so it can be drawn without blending.
        /// </summary>
        public bool IsOpaque => _hasOpaqueTexture && Opacity >= 1f;
        private readonly bool _hasOpaqueTexture;

        public ScrollingBackground(List<Texture2D> textures, Player player, float parallaxFactor, bool constantMove = false, float autoMoveSpeed = 0f)
        {
            _player = player;
            _textures = textures;
            _parallaxFactor = parallaxFactor;
            _constantMove = constantMove;
            _autoMoveSpeed = autoMoveSpeed;
            _autoScrollOffset = 0f;
            Texture2D texture = textures[0];

            var pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            _regions = FindVisibleRegions(pixels, texture.Width, texture.Height, RegionCellSize, out bool isOpaque);
            _hasOpaqueTexture = isOpaque;
        }

        /// <summary>
        /// Splits an image into rectangles that cover every pixel with alpha above zero, skipping
        /// <paramref name="cellSize"/>-sized cells that are fully transparent.
        /// </summary>
        /// <param name="isOpaque">Set to true when every pixel is fully opaque.</param>
        public static List<Rectangle> FindVisibleRegions(Color[] pixels, int width, int height, int cellSize, out bool isOpaque)
        {
            isOpaque = true;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].A != 255) { isOpaque = false; break; }
            }
            if (isOpaque)
            {
                return new List<Rectangle> { new Rectangle(0, 0, width, height) };
            }

            var regions = new List<Rectangle>();
            int cellsX = (width + cellSize - 1) / cellSize;
            var cellVisible = new bool[cellsX];
            // Rectangles from the previous band, so identical runs stacked vertically are merged
            var previousBand = new List<int>();
            var currentBand = new List<int>();

            for (int y0 = 0; y0 < height; y0 += cellSize)
            {
                int bandHeight = System.Math.Min(cellSize, height - y0);

                // Which cells in this band contain a visible pixel?
                for (int cx = 0; cx < cellsX; cx++)
                {
                    cellVisible[cx] = false;
                    int x0 = cx * cellSize;
                    int x1 = System.Math.Min(x0 + cellSize, width);
                    for (int y = y0; y < y0 + bandHeight && !cellVisible[cx]; y++)
                    {
                        int row = y * width;
                        for (int x = x0; x < x1; x++)
                        {
                            if (pixels[row + x].A != 0) { cellVisible[cx] = true; break; }
                        }
                    }
                }

                // Turn runs of visible cells into rectangles
                currentBand.Clear();
                int cxRun = 0;
                while (cxRun < cellsX)
                {
                    if (!cellVisible[cxRun]) { cxRun++; continue; }
                    int start = cxRun;
                    while (cxRun < cellsX && cellVisible[cxRun]) cxRun++;

                    int runX = start * cellSize;
                    int runWidth = System.Math.Min(cxRun * cellSize, width) - runX;

                    // Extend a rectangle from the band above when it has exactly the same columns
                    int merged = previousBand.FindIndex(idx => regions[idx].X == runX && regions[idx].Width == runWidth);
                    if (merged >= 0)
                    {
                        int idx = previousBand[merged];
                        var r = regions[idx];
                        regions[idx] = new Rectangle(r.X, r.Y, r.Width, r.Height + bandHeight);
                        currentBand.Add(idx);
                    }
                    else
                    {
                        regions.Add(new Rectangle(runX, y0, runWidth, bandHeight));
                        currentBand.Add(regions.Count - 1);
                    }
                }

                (previousBand, currentBand) = (currentBand, previousBand);
            }

            return regions;
        }

        // New Update method that takes the camera position
        public void Update(GameTime gameTime, Vector2 cameraPosition)
        {
            if (_constantMove)
            {
                float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
                _autoScrollOffset += _autoMoveSpeed * dt;
            }
        }
        
        // Deprecated Update method kept for compatibility if called without camera pos, but won't work correctly for parallax
        public override void Update(GameTime gameTime)
        {
            Vector2 camPos = Game.camera.Position;
            Update(gameTime, camPos);
        }


        /// <summary>
        /// Colour the art is multiplied by, used to light it for the time of the day.
        /// </summary>
        public Color Tint { get; set; } = Color.White;

        /// <summary>
        /// From 0, which draws nothing, to 1.
        /// </summary>
        public float Opacity { get; set; } = 1f;

        /// <summary>
        /// How much of the haze colour the layer takes instead of plain sunlight: 1 for the farthest scenery,
        /// 0 for the closest. Null for layers that don't change with the time of the day, like caves.
        /// </summary>
        public float? Haze { get; init; }

        /// <summary>
        /// How many screen pixels each texture pixel takes. Low-res art uses a value above 1.
        /// </summary>
        public int Scale { get; init; } = 1;

        /// <summary>
        /// When set, the top of the texture sits at this fraction of the screen height while the camera
        /// is centered on the ground level. Without it the texture repeats vertically too, to cover the whole screen
        /// at any depth.
        /// </summary>
        public float? GroundAnchor { get; init; }

        /// <summary>
        /// Vertical parallax. Kept apart from the horizontal one so the layers with a <see cref="GroundAnchor"/>
        /// stay in view from the highest mountain to the deepest valley.
        /// </summary>
        public float VerticalParallax { get; init; }

        /// <summary>
        /// Stretches the last row of the texture down to the bottom of the screen, so its lower edge never shows.
        /// </summary>
        public bool ExtendDown { get; init; }

        /// <summary>
        /// Height of the center of the camera, in the world, from which the lower edge of a layer with a
        /// <see cref="GroundAnchor"/> is at the bottom of the screen: the lowest place that shows all of it.
        /// </summary>
        public float GetCameraYToShowAll(int screenHeight, float groundY)
        {
            float missing = screenHeight * (1f - GroundAnchor.Value) - _textures[0].Height * Scale;
            // The camera doesn't go above the world
            return System.Math.Max(screenHeight / 2f, groundY - System.Math.Max(0f, missing) / VerticalParallax);
        }

        /// <summary>
        /// Distance in pixels from the top of the screen to the top of a layer placed with <see cref="GroundAnchor"/>.
        /// </summary>
        public static float GetAnchoredScreenY(float anchor, float verticalParallax, float cameraY, int screenHeight, float groundY)
        {
            float cameraCenterY = cameraY + screenHeight / 2f;
            return anchor * screenHeight + (groundY - cameraCenterY) * verticalParallax;
        }

        /// <summary>
        /// Where the first copy of a repeating texture starts, relative to the edge of the screen: at it or before it,
        /// by less than one <paramref name="size"/>.
        /// </summary>
        public static float GetRepeatOffset(float shift, int size)
        {
            float offset = -(shift % size);
            return offset > 0 ? offset - size : offset;
        }

        public override void Draw(GameTime gameTime, SpriteBatch spriteBatch)
        {
            if (Opacity <= 0f) return;
            Color color = Tint * Opacity;
            Vector2 cameraPosition = Game.camera.Position;
            Rectangle view = Game.camera.VisibleArea;
            Texture2D texture = _textures[0];
            int width = texture.Width * Scale;
            int height = texture.Height * Scale;

            // The sprite batch has the camera transform, so everything is drawn in world space:
            // the position on screen plus the position of the camera.
            float parallaxShift = cameraPosition.X * _parallaxFactor;
            if (_constantMove) parallaxShift -= _autoScrollOffset;
            float offset = GetRepeatOffset(parallaxShift, width);

            float screenY = GroundAnchor.HasValue
                ? GetAnchoredScreenY(GroundAnchor.Value, VerticalParallax, cameraPosition.Y, Global.WindowHeight, Global.GroundLevel * Global.TileSize)
                : GetRepeatOffset(cameraPosition.Y * VerticalParallax, height);

            if (Scale > 1)
            {
                // Whole pixels only, so the enlarged pixels keep an even size and leave no gaps
                offset = (float)System.Math.Floor(offset);
                screenY = (float)System.Math.Floor(screenY);
            }

            float drawY = cameraPosition.Y + screenY;
            do
            {
                DrawRow(spriteBatch, texture, view, new Vector2(cameraPosition.X + offset, drawY), color);
                drawY += height;
            }
            while (!GroundAnchor.HasValue && drawY < view.Bottom);
        }

        /// <summary>Draws the texture side by side across the screen, from <paramref name="start"/>.</summary>
        private void DrawRow(SpriteBatch spriteBatch, Texture2D texture, Rectangle view, Vector2 start, Color color)
        {
            int width = texture.Width * Scale;
            float drawY = start.Y;
            float bottom = drawY + texture.Height * Scale;

            // The layer is off screen vertically
            if (drawY >= view.Bottom || (bottom <= view.Top && !ExtendDown))
            {
                return;
            }

            // Draw enough tiles to cover the screen, only the parts with visible pixels that are on screen
            for (float x = start.X; x < view.Right; x += width)
            {
                if (x + width <= view.Left) continue;

                foreach (var region in _regions)
                {
                    float rx = x + region.X * Scale;
                    float ry = drawY + region.Y * Scale;
                    if (rx >= view.Right || rx + region.Width * Scale <= view.Left || ry >= view.Bottom || ry + region.Height * Scale <= view.Top)
                    {
                        continue;
                    }
                    spriteBatch.Draw(texture, new Vector2(rx, ry), region, color, 0f, Vector2.Zero, Scale, SpriteEffects.None, _layer);
                }

                if (ExtendDown && bottom < view.Bottom)
                {
                    var lastRow = new Rectangle(0, texture.Height - 1, texture.Width, 1);
                    spriteBatch.Draw(texture, new Vector2(x, bottom), lastRow, color, 0f, Vector2.Zero, new Vector2(Scale, view.Bottom - bottom), SpriteEffects.None, _layer);
                }
            }
        }
    }
}
