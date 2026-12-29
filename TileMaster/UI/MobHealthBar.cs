using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using TileMaster.Entity;

namespace TileMaster.UI
{
    /// <summary>The small health bar under each mob that is hurt, which goes from green to red as it loses health.</summary>
    public class MobHealthBar
    {
        private const int Height = 6;
        private const int Border = 1;
        /// <summary>Pixels between the mob and its bar.</summary>
        private const int Gap = 4;
        // As wide as the mob, within these limits
        private const int MinWidth = 26;
        private const int MaxWidth = 112;

        private static readonly Color BackColor = new Color(20, 20, 20);
        private static readonly Color HealthyColor = new Color(60, 200, 70);
        private static readonly Color HalfColor = new Color(235, 200, 50);
        private static readonly Color LowColor = new Color(215, 45, 35);

        private Texture2D _pixel;

        /// <summary>Mobs that were not hurt have no bar.</summary>
        public static bool IsVisible(Mob mob) => mob.Health > 0 && mob.Health < mob.MaxHealth;

        /// <param name="fraction">Of the health that is left, from 0 to 1.</param>
        public static Color GetColor(float fraction) => fraction >= 0.5f
            ? Color.Lerp(HalfColor, HealthyColor, (fraction - 0.5f) * 2f)
            : Color.Lerp(LowColor, HalfColor, fraction * 2f);

        /// <summary>The whole bar, in world pixels.</summary>
        public static Rectangle GetBounds(Mob mob)
        {
            var hitbox = mob.GetRectangle();
            int width = Math.Clamp(hitbox.Width, MinWidth, MaxWidth);
            var place = mob.DrawPosition + new Vector2((hitbox.Width - width) / 2f, hitbox.Height + Gap);
            return new Rectangle((int)MathF.Round(place.X), (int)MathF.Round(place.Y), width, Height);
        }

        /// <summary>The part with color, which is never empty while the mob is alive.</summary>
        public static Rectangle GetFill(Rectangle bounds, float fraction)
        {
            bounds.Inflate(-Border, -Border);
            bounds.Width = (int)MathF.Ceiling(bounds.Width * fraction);
            return bounds;
        }

        public void Draw(SpriteBatch spriteBatch, IEnumerable<Mob> mobs)
        {
            if (_pixel == null)
            {
                _pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
                _pixel.SetData(new[] { Color.White });
            }

            foreach (var mob in mobs)
            {
                if (!IsVisible(mob)) continue;

                float fraction = mob.Health / (float)mob.MaxHealth;
                var bounds = GetBounds(mob);
                spriteBatch.Draw(_pixel, bounds, BackColor);
                spriteBatch.Draw(_pixel, GetFill(bounds, fraction), GetColor(fraction));
            }
        }
    }
}
