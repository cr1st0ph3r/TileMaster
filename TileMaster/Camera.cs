 using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TileMaster
{
   public class Camera
    {
        public Matrix transform;//<-draws the camera on the screen
        private Viewport viewPort;//FOV
        private Vector2 center;//<-center of the camera
        private Vector2 position;//<-position of the camera
        private Point mapSize;//<-in pixels, from the last update

        public Vector2 Center => center;
        public Vector2 Position => position;

        public Camera(Viewport view)
        {
            viewPort = view;
            position = new Vector2(0,0);
        }

        /// <summary>Call after the size of the screen changes, and <see cref="Update"/> after it.</summary>
        public void SetViewport(Viewport view)
        {
            viewPort = view;
        }

        public Matrix Transform
        {
            get { return transform; }
        }

        /// <summary>
        /// The area of the world currently visible on screen, in world pixels.
        /// </summary>
        public Rectangle VisibleArea => new Rectangle(
            (int)System.Math.Floor(center.X - (viewPort.Width / 2)),
            (int)System.Math.Floor(center.Y - (viewPort.Height / 2)),
            viewPort.Width + 1,
            viewPort.Height + 1);

        /// <summary>
        /// The area around the screen in which mobs are kept alive, in world pixels: the visible area
        /// expanded on each side by <paramref name="marginFraction"/> of its width (left/right) and height (top/bottom).
        /// Not clamped to the map, so anything outside the map beyond the margin is outside this area too.
        /// </summary>
        public Rectangle GetPersistenceArea(float marginFraction)
        {
            Rectangle visible = VisibleArea;
            int marginX = (int)System.Math.Ceiling(visible.Width * marginFraction);
            int marginY = (int)System.Math.Ceiling(visible.Height * marginFraction);
            visible.Inflate(marginX, marginY);
            return visible;
        }

        /// <summary>
        /// Returns the tiles currently visible on screen (in tile coordinates, clamped to the map),
        /// expanded by <paramref name="marginTiles"/> on every side.
        /// </summary>
        public Rectangle GetVisibleTileBounds(int marginTiles = 0)
        {
            // The transform translates by (-center + viewport/2), so the world-space top-left of the screen is center - viewport/2
            float left = center.X - (viewPort.Width / 2);
            float top = center.Y - (viewPort.Height / 2);

            int startX = (int)System.Math.Floor(left / Global.TileSize) - marginTiles;
            int startY = (int)System.Math.Floor(top / Global.TileSize) - marginTiles;
            int endX = (int)System.Math.Ceiling((left + viewPort.Width) / Global.TileSize) + marginTiles;
            int endY = (int)System.Math.Ceiling((top + viewPort.Height) / Global.TileSize) + marginTiles;

            startX = MathHelper.Clamp(startX, 0, mapSize.X / Global.TileSize);
            startY = MathHelper.Clamp(startY, 0, mapSize.Y / Global.TileSize);
            endX = MathHelper.Clamp(endX, 0, mapSize.X / Global.TileSize);
            endY = MathHelper.Clamp(endY, 0, mapSize.Y / Global.TileSize);

            return new Rectangle(startX, startY, endX - startX, endY - startY);
        }

        public void Update(Vector2 playerPosition/*to follow*/, int xOffset, int yOffset) 
        {
            mapSize = new Point(xOffset, yOffset);
            //debug
            //var value = ((xOffset / Global.TileSize) + Global.ChunkSize) - (viewPort.Width / 2);

            //=========== X axis camera ============//

            //prevents camera from going beyond boundary x (<----)
            if (playerPosition.X < (viewPort.Width / 2))
            {
               center.X = (viewPort.Width/2);
            }
            //prevents camera from going beyond boundary x (---->)            
            else if (playerPosition.X > xOffset - (viewPort.Width / 2))
            {
                center.X = xOffset - (viewPort.Width / 2);
                position.X = center.X - (viewPort.Width / 2);
            }
            //segue player
            else
            {
               center.X = playerPosition.X;
               position.X = center.X - (viewPort.Width / 2);
            }

            //=========== Y axis camera ============//
             
            //prevents the camera from moving beyond the upper bounds of the map
            if (playerPosition.Y < (viewPort.Height / 2))
            {
                center.Y = (viewPort.Height/2);
            }

            else if (playerPosition.Y > yOffset - (viewPort.Height / 2))
            {
                center.Y = yOffset - (viewPort.Height / 2);
                position.Y = center.Y - (viewPort.Height / 2);
            }
            else
            {
                center.Y = playerPosition.Y;
                position.Y = center.Y - (viewPort.Height / 2);
            }

            transform = Matrix.CreateTranslation(
                new Vector3(
                    -center.X + (viewPort.Width / 2),
                    -center.Y + (viewPort.Height / 2), 0));
        }
    }
}
