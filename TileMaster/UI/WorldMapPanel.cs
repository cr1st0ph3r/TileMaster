using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;
using TileMaster.Map;

namespace TileMaster.UI
{
    /// <summary>The map of the explored world, in the middle of the screen. The game goes on while it is open.</summary>
    public class WorldMapPanel : Panel
    {
        private const int BorderSize = 2;
        private const int MarkerSize = 8;

        private readonly Image _image = new Image();
        private readonly Panel _playerMarker = new Panel
        {
            Width = MarkerSize,
            Height = MarkerSize,
            Background = new SolidBrush(Color.Red),
            Border = new SolidBrush(Color.White),
            BorderThickness = new Thickness(1)
        };
        /// <summary>One pixel for each tile of the world.</summary>
        private Texture2D _texture;

        public WorldMapPanel()
        {
            Visible = false;
            // Unexplored, like the rest of the panel that the map leaves free
            Background = new SolidBrush(Color.Black);
            Border = new SolidBrush(CommonComponents.PanelColor);
            BorderThickness = new Thickness(BorderSize);
            Widgets.Add(_image);
            Widgets.Add(_playerMarker);
        }

        /// <summary>Call every frame. Does nothing while the map is closed.</summary>
        /// <param name="playerTile">The tile the player is at.</param>
        public void Update(ExploredMap explored, Point playerTile)
        {
            if (!Visible || explored.Width == 0) return;

            UpdateTexture(explored);

            Rectangle panel = WindowLayout.WorldMap(Global.WindowWidth, Global.WindowHeight);
            Left = panel.X;
            Top = panel.Y;
            Width = panel.Width;
            Height = panel.Height;

            var inside = new Point(panel.Width - 2 * BorderSize, panel.Height - 2 * BorderSize);
            Rectangle map = WindowLayout.FitInside(inside, new Point(explored.Width, explored.Height));
            _image.Left = map.X;
            _image.Top = map.Y;
            _image.Width = map.Width;
            _image.Height = map.Height;

            _playerMarker.Left = map.X + (int)((playerTile.X + 0.5f) * map.Width / explored.Width) - MarkerSize / 2;
            _playerMarker.Top = map.Y + (int)((playerTile.Y + 0.5f) * map.Height / explored.Height) - MarkerSize / 2;
        }

        private void UpdateTexture(ExploredMap explored)
        {
            Rectangle changes = explored.TakeChanges();
            if (_texture == null || _texture.Width != explored.Width || _texture.Height != explored.Height)
            {
                _texture?.Dispose();
                _texture = new Texture2D(MyraEnvironment.GraphicsDevice, explored.Width, explored.Height);
                _image.Renderable = new TextureRegion(_texture);
                changes = _texture.Bounds;
            }
            if (changes.IsEmpty) return;

            var pixels = new Color[changes.Width * changes.Height];
            for (int y = 0; y < changes.Height; y++)
                for (int x = 0; x < changes.Width; x++)
                    pixels[y * changes.Width + x] = explored.GetColor(changes.X + x, changes.Y + y);
            _texture.SetData(0, changes, pixels, 0, pixels.Length);
        }
    }
}
