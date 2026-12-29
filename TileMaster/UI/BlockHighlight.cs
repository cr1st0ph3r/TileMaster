using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TileMaster.UI
{
    /// <summary>The frame around the block that is selected to be mined, see <see cref="Helper.BlockSelector"/>.</summary>
    public class BlockHighlight
    {
        private static readonly Color FrameColor = new Color(255, 225, 110);

        private Texture2D _pixel;

        /// <param name="tile">Grid position of the block.</param>
        public void Draw(SpriteBatch spriteBatch, Point tile)
        {
            if (_pixel == null)
            {
                _pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
                _pixel.SetData(new[] { Color.White });
            }

            int size = Global.TileSize;
            int left = tile.X * size, top = tile.Y * size;
            spriteBatch.Draw(_pixel, new Rectangle(left, top, size, size), FrameColor * 0.2f);
            spriteBatch.Draw(_pixel, new Rectangle(left, top, size, 1), FrameColor);
            spriteBatch.Draw(_pixel, new Rectangle(left, top + size - 1, size, 1), FrameColor);
            spriteBatch.Draw(_pixel, new Rectangle(left, top + 1, 1, size - 2), FrameColor);
            spriteBatch.Draw(_pixel, new Rectangle(left + size - 1, top + 1, 1, size - 2), FrameColor);
        }
    }
}
