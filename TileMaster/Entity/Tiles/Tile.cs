using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Map;

namespace TileMaster.Entity.Tiles
{
    public abstract class Tile : BaseTile
    {
        public Texture2D Texture { get; set; }
        /// <summary>The area it covers, in world pixels.</summary>
        public Rectangle Rectangle => new Rectangle(X * Global.TileSize, Y * Global.TileSize, Global.TileSize, Global.TileSize);
        public Item PlacedItem { get; set; }

        /// <summary>
        /// Runtime color filter using actual RGB(A) values. Not serialized.
        /// When present, this takes precedence over the string-based Color name.
        /// </summary>
        public Color? ColorFilter { get; set; } = null;

        /// <summary>
        /// Provides a case-insensitive mapping of color names to their corresponding <see cref="Color"/> values.
        /// </summary>
        private static Dictionary<string, Color> _colorTable = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Brightness of <see cref="BaseTile.UnderlaySourceRectangle"/> relative to the tile.</summary>
        public const float UnderlayBrightness = 0.7f;

        /// <summary>Whether water has put out the light placed on it.</summary>
        public virtual bool IsPlacedLightOut => false;

        /// <summary>Whether the lever placed on it is drawn as pulled.</summary>
        protected virtual bool ShowsPulledLever => false;

        /// <param name="light">The light at the corners of the tile, see <see cref="CornerLight"/>.</param>
        /// <param name="pose">How the placed item is drawn, if it has a texture for each pose. See <see cref="Map.Map.GetAttachedPose"/>.</param>
        /// <param name="itemOffsetX">Moves the placed item sideways, in pixels. See <see cref="Map.Map.GetAttachedOffset"/>.</param>
        /// <param name="isItemActive">Whether the placed item is working. See <see cref="Map.Map.IsPlacedItemActive"/>.</param>
        public void Draw(TileBatch batch, in QuadLight light, AttachedPose pose = AttachedPose.Upright, int itemOffsetX = 0, bool isItemActive = false)
        {
            if (GlobalId == 8621)
            {

            }
            // Air has no texture. Without a source rectangle the whole atlas would be drawn behind the placed item
            if (TileId != (int)TileType.Air)
            {
                var drawTexture = Global.Atlas;
                if (UnderlaySourceRectangle.HasValue)
                {
                    batch.Draw(drawTexture, Rectangle, UnderlaySourceRectangle, light.Select(Darken));
                }
                int quarterTurns = Rotation == 0 ? 0 : (int)Math.Round(Rotation / MathHelper.PiOver2);
                batch.Draw(drawTexture, Rectangle, SourceRectangle, light, quarterTurns);
                if (BlendIndex != 0) batch.Draw(drawTexture, Rectangle, BlendAutotile.GetRectangle(BlendIndex), light);
            }

            if (PlacedItem != null)
            {
                if (PlacedItem.Texture is null) return;
                // Draw the item centered on its designated tile area
                bool hasPoses = PlacedItem.UprightTexture != null;
                var itemTexture = PlacedItem.GetTexture(IsPlacedLightOut, isUpright: pose == AttachedPose.Upright);
                // Only closed doors occupy their tiles
                if (PlacedItem.IsDoor && !IsOccupied && PlacedItem.OpenTexture != null) itemTexture = PlacedItem.OpenTexture;
                bool isPulled = PlacedItem.IsLever && ShowsPulledLever;
                if (isPulled && pose != AttachedPose.Upright && PlacedItem.OpenTexture != null) itemTexture = PlacedItem.OpenTexture;

                // Calculate total area size in pixels
                float targetWidth = PlacedItem.Width * Global.TileSize;
                float targetHeight = PlacedItem.Height * Global.TileSize;

                // Single-tile items often have some padding (80% of tile size), 
                // but large objects like anvils might need to fill the space more.
                // Items with poses fill it too, to touch what holds them.
                float padding = (!hasPoses && PlacedItem.Width == 1 && PlacedItem.Height == 1) ? 0.8f : 1.0f;

                var itemScale = new Vector2(
                    (float)targetWidth / itemTexture.Width * padding,
                    (float)targetHeight / itemTexture.Height * padding
                );

                // Position is the center of the NxM area
                var itemPosition = new Vector2(
                    Rectangle.X + targetWidth / 2f + itemOffsetX,
                    Rectangle.Y + targetHeight / 2f
                );

                var itemHalfSize = new Vector2(itemTexture.Width, itemTexture.Height) * itemScale / 2f;

                // Lights glow on their own, everything else is lit like the tile it is on
                var itemColor = PlacedItem.IsLightSource && !PlacedItem.LightsOnlyWhenActive && !IsPlacedLightOut ? Microsoft.Xna.Framework.Color.White : getColor();
                batch.Draw(itemTexture, itemPosition - itemHalfSize, itemPosition + itemHalfSize, null, new QuadLight(itemColor),
                    mirrored: hasPoses && (pose == AttachedPose.OnRightBlock || (isPulled && pose == AttachedPose.Upright)));

                if (PlacedItem.ActiveTexture != null && isItemActive)
                {
                    int frameWidth = PlacedItem.ActiveTexture.Width / PlacedItem.ActiveFrames;
                    // Starts at a different frame depending on the position, so several of them don't move in unison
                    int frame = (int)((Environment.TickCount64 / PlacedItem.ActiveFrameTime + X + Y) % PlacedItem.ActiveFrames);
                    var source = new Rectangle(frame * frameWidth, 0, frameWidth, PlacedItem.ActiveTexture.Height);
                    batch.Draw(PlacedItem.ActiveTexture, itemPosition - itemHalfSize, itemPosition + itemHalfSize, source, new QuadLight(PlacedItem.Boss != null ? itemColor : Microsoft.Xna.Framework.Color.White));
                }
            }
        }

        private static Color Darken(Color light) =>
            new Color((int)(light.R * UnderlayBrightness), (int)(light.G * UnderlayBrightness), (int)(light.B * UnderlayBrightness), light.A);

        public void InitializeTexture()
        {
            var refTile = Global.ReferenceTiles[(int)TileId];

            if (IsSlope)
            {            
                var slopeTexture = Global.AtlasMap.FirstOrDefault(x=>x.Value.TextureId==TextureId).Value;
                if (slopeTexture != null)
                {
                    SourceRectangle = slopeTexture.GetSlope(SlopeRotation);
                    return;
                }
                // No slope texture for this tile, fall back to the regular texture
                System.Diagnostics.Debug.WriteLine($"No slope texture found for tile {Name} (TextureId {TextureId})");
            }
            if (TextureName == "Air")
            {
                return;
            }
            if (DecorationKind.IsDecoration(TileId))
            {
                DecorationKind.ApplyTexture(this);
                return;
            }
            //temporary fix
            //add number to txturename that does not end with number
            //TODO fix
            if (!char.IsDigit(TextureName[TextureName.Length - 1]))
            {
                TextureName += "1";
            }

            SourceRectangle = Global.AtlasMap[TextureName].GetVariant(X, Y);
        }
        
        #region Private Methods
        /// <summary>
        /// Helper to set color via bytes (RGB[A]). Sets runtime ColorFilter and persists the value into ColorArgb.
        /// </summary>
        public void SetColor(byte r, byte g, byte b, byte a = 255)
        {
            ColorFilter = new Color(r, g, b, a);
            ColorArgb = PackArgb(ColorFilter.Value);
        }

        /// <summary>The light on this tile, from the last lighting pass.</summary>
        public Color GetLight() => getColor();

        private Color getColor()
        {
            // If a runtime RGB(A) color filter is present, use it (preferred for smooth gradients).
            if (ColorFilter.HasValue)
                return ColorFilter.Value;

            // If an ARGB integer was stored with the tile, restore it to ColorFilter and use it.
            if (ColorArgb.HasValue)
            {
                ColorFilter = UnpackArgb(ColorArgb.Value);
                return ColorFilter.Value;
            }

            if (string.IsNullOrEmpty(Color))
                return Microsoft.Xna.Framework.Color.White;

            if (_colorTable.TryGetValue(Color, out var cachedColor))
                return cachedColor;

            // Fallback to the existing reflection-based named color lookup so older code/data still works.
            var prop = typeof(Color).GetProperty(Color);
            if (prop != null)
            {
                var colorValue = (Color)prop.GetValue(null, null);
                _colorTable[Color] = colorValue;
                return colorValue;
            }
            return Microsoft.Xna.Framework.Color.White;
        }
        /// <summary>
        /// Pack a Color into an int (A<<24 | R<<16 | G<<8 | B).
        /// </summary>
        public static int PackArgb(Color c)
        {
            return (c.A << 24) | (c.R << 16) | (c.G << 8) | c.B;
        }

        /// <summary>
        /// Unpack an int ARGB into a Color.
        /// </summary>
        public static Color UnpackArgb(int argb)
        {
            byte a = (byte)((argb >> 24) & 0xFF);
            byte r = (byte)((argb >> 16) & 0xFF);
            byte g = (byte)((argb >> 8) & 0xFF);
            byte b = (byte)(argb & 0xFF);
            return new Color(r, g, b, a);
        }
        #endregion
    }
}