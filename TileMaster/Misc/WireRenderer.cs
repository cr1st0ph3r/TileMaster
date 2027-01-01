using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;

namespace TileMaster.Misc
{
    /// <summary>
    /// Draws the wires over everything else in the world, for who carries pliers. Each color has its own place in the tile,
    /// so that all of them are seen where they run side by side.
    /// </summary>
    public class WireRenderer
    {
        /// <summary>How bright the wires are in the dark. They can be inside the ground, where there is no light.</summary>
        private const float MinLight = 0.6f;
        /// <summary>How much darker the lower and right side of a wire is.</summary>
        private const float Shade = 0.5f;

        /// <param name="Color">How it looks.</param>
        /// <param name="Lane">How far its wire is from the top and from the left of the tile, in pixels.</param>
        private sealed record Look(Color Color, int Lane);

        // The first ones are closest to the middle. Each takes two pixels, and the last two share those of others
        private static readonly Dictionary<WireColor, Look> _looks = new Dictionary<WireColor, Look>
        {
            [WireColor.Red] = new Look(new Color(240, 60, 52), 6),
            [WireColor.Blue] = new Look(new Color(66, 122, 255), 8),
            [WireColor.Green] = new Look(new Color(62, 206, 74), 4),
            [WireColor.Yellow] = new Look(new Color(250, 222, 60), 10),
            [WireColor.White] = new Look(new Color(244, 244, 244), 2),
            [WireColor.Orange] = new Look(new Color(255, 144, 32), 12),
            [WireColor.Purple] = new Look(new Color(160, 84, 232), 0),
            [WireColor.Cyan] = new Look(new Color(64, 226, 232), 14),
            [WireColor.Pink] = new Look(new Color(255, 136, 200), 7),
            [WireColor.Brown] = new Look(new Color(158, 104, 62), 9),
        };

        private Texture2D _pixel;

        public static Color GetColor(WireColor color) => _looks[color].Color;

        /// <param name="visibleTiles">In tile coordinates.</param>
        public void Draw(SpriteBatch spriteBatch, Map.Map map, Rectangle visibleTiles)
        {
            if (_pixel == null)
            {
                _pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
                _pixel.SetData(new[] { Color.White });
            }

            for (int y = visibleTiles.Top; y < visibleTiles.Bottom; y++)
            {
                for (int x = visibleTiles.Left; x < visibleTiles.Right; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (tile == null || tile.Wires == 0) continue;

                    Vector3 light = Vector3.Max(tile.GetLight().ToVector3(), new Vector3(MinLight));
                    var colors = WiringManager.Colors.Where(color => WiringManager.HasWire(tile, color)).ToList();
                    // Those that share a place are only hidden by half
                    foreach (var color in colors) DrawWire(spriteBatch, map, tile, color, 1, light * Shade);
                    foreach (var color in colors) DrawWire(spriteBatch, map, tile, color, 0, light);
                }
            }
        }

        /// <param name="offset">1 for the dark side of the wire.</param>
        private void DrawWire(SpriteBatch spriteBatch, Map.Map map, CollisionTile tile, WireColor wire, int offset, Vector3 light)
        {
            bool IsConnected(int x, int y) => WiringManager.HasWire(map.GetTileAt(tile.X + x, tile.Y + y), wire);

            var look = _looks[wire];
            var color = new Color(look.Color.ToVector3() * light);
            int size = Global.TileSize;
            int left = tile.X * size, top = tile.Y * size;
            int lane = look.Lane + offset;
            bool toLeft = IsConnected(-1, 0), toRight = IsConnected(1, 0), up = IsConnected(0, -1), down = IsConnected(0, 1);

            if (toLeft || toRight)
            {
                int from = toLeft ? 0 : look.Lane, to = toRight ? size : look.Lane + 1;
                spriteBatch.Draw(_pixel, new Rectangle(left + from, top + lane, to - from, 1), color);
            }
            if (up || down)
            {
                int from = up ? 0 : look.Lane, to = down ? size : look.Lane + 1;
                spriteBatch.Draw(_pixel, new Rectangle(left + lane, top + from, 1, to - from), color);
            }

            // A knot where it is connected to something, and where it has no other wire to be seen
            bool isKnot = map.wiring.IsDevice(tile) || !(toLeft || toRight || up || down);
            if (isKnot)
            {
                int start = Math.Clamp(look.Lane - 1, 0, size - 4) + offset;
                spriteBatch.Draw(_pixel, new Rectangle(left + start, top + start, 3, 3), color);
            }
        }
    }
}
