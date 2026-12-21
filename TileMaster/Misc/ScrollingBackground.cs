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

        private float _baseY;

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
        /// True when every pixel of the texture is fully opaque, so it can be drawn without blending.
        /// </summary>
        public bool IsOpaque { get; }

        public ScrollingBackground(List<Texture2D> textures, Player player, float parallaxFactor, bool constantMove = false, float autoMoveSpeed = 0f)
        {
            _player = player;
            _textures = textures;
            _parallaxFactor = parallaxFactor;
            _constantMove = constantMove;
            _autoMoveSpeed = autoMoveSpeed;
            _autoScrollOffset = 0f;
            // Initialize BaseY based on the original logic
            Texture2D texture = textures[0];
            _baseY = Global.WindowHeight - texture.Height + 800;

            var pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            _regions = FindVisibleRegions(pixels, texture.Width, texture.Height, RegionCellSize, out bool isOpaque);
            IsOpaque = isOpaque;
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


        public override void Draw(GameTime gameTime, SpriteBatch spriteBatch)
        {
            Vector2 cameraPosition = Game.camera.Position;
            int screenWidth = Global.WindowWidth; 
            int screenHeight = Global.WindowHeight;

            // We will use the first texture for now. If list has multiple, we could randomize or alternate.
            // For simple parallax, we assume one repeatable texture.
            Texture2D texture = _textures[0];
            
            // Calculate parallax position
            
            // Horizontal Parallax
            float worldX = cameraPosition.X * (1 - _parallaxFactor);
            float parallaxShift = cameraPosition.X * _parallaxFactor; 
            if (_constantMove) parallaxShift -= _autoScrollOffset;
            float offset = -(parallaxShift % texture.Width);
            if (offset > 0) offset -= texture.Width;
            
            // Vertical Parallax
            // Formula: drawY = BaseY * P + CameraY * (1 - P)
            // If P=0 (Sky), drawY = CameraY (Follows camera)
            // If P=1 (Ground), drawY = BaseY (Fixed in world)
            // Note: We might want to adjust BaseY for P=0 cases to center it? 
            // For now, let's keep it simple as it ensures Sky is visible.
            float drawY = _baseY * _parallaxFactor + cameraPosition.Y * (1 - _parallaxFactor);

            float x = offset;
            // Ensure we cover the screen width. 
            // Since 'x' is in "screen space" relative to the camera (due to logic above?), 
            // Wait. 'offset' is relative to... 
            // Loop draws at 'x'. SpriteBatch has Camera Transform!
            // So we are drawing in WORLD SPACE.
            
            // If we are drawing in World Space:
            // The camera is at cameraPosition.
            // The left edge of the screen in World Space is cameraPosition.X.
            // We want to draw tiles starting from cameraPosition.X + offset.
            
            float startX = cameraPosition.X + offset;
            
            // However, 'offset' was calculated as -(parallaxShift % width).
            // parallaxShift = camX * P.
            // visualX = (worldX - camX) -> No.
            
            // Let's deduce correct World X to draw at.
            // ScreenX = WorldX - CameraX.
            // We want ScreenX to shift by -parallaxShift?
            // Actually, let's look at the result we want.
            // We want the texture pattern to appear shifted by 'parallaxShift'.
            
            // Effectively, we want to tile textures such that at CameraX, the texture phase is determined by parallaxShift.
            
            // WorldX of tile = CameraX + offset + i * width?
            // Yes.
            
            x = startX;
            // The layer is off screen vertically
            Rectangle view = Game.camera.VisibleArea;
            if (drawY >= view.Bottom || drawY + texture.Height <= view.Top)
            {
                return;
            }

            // Draw enough tiles to cover screen, only the parts with visible pixels that are on screen
            while (x < cameraPosition.X + screenWidth + texture.Width && x < view.Right)
            {
                if (x + texture.Width > view.Left)
                {
                    foreach (var region in _regions)
                    {
                        float rx = x + region.X;
                        float ry = drawY + region.Y;
                        if (rx >= view.Right || rx + region.Width <= view.Left || ry >= view.Bottom || ry + region.Height <= view.Top)
                        {
                            continue;
                        }
                        spriteBatch.Draw(texture, new Vector2(rx, ry), region, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, _layer);
                    }
                }
                x += texture.Width;
            }
        }
    }
}