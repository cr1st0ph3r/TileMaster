using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using TileMaster.Entity;
using TileMaster.Manager;

namespace TileMaster.Misc
{
    /// <summary>Draws the fishing line, from the tip of the rod to its float.</summary>
    public class FishingLineRenderer
    {
        private const int Segments = 14;
        /// <summary>How far the line hangs down in the middle, as a part of its length. It is tight while something pulls on it.</summary>
        private const float Sag = 0.12f;
        /// <summary>How deep the float dips while something bites, in pixels.</summary>
        private const float Dip = 5f;
        private static readonly Color LineColor = new Color(225, 225, 215);

        private readonly Texture2D _bobber;
        private Texture2D _pixel;

        public FishingLineRenderer(ContentManager content)
        {
            _bobber = content.Load<Texture2D>("Items/Fishing Rod/Bobber");
        }

        /// <param name="alpha">How far between the last two steps it is drawn, see <see cref="Helper.FixedStepClock.Alpha"/>.</param>
        /// <param name="getLight">The light at a place, in world pixels.</param>
        public void Draw(SpriteBatch spriteBatch, FishingManager fishing, Player player, float alpha, Func<Vector2, Color> getLight)
        {
            if (fishing.State == FishingState.None || player.RodTip is not Vector2 tip) return;
            if (_pixel == null)
            {
                _pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
                _pixel.SetData(new[] { Color.White });
            }

            bool isBiting = fishing.State == FishingState.Biting;
            Vector2 end = Vector2.Lerp(fishing.PreviousPosition, fishing.Position, alpha);
            if (isBiting) end.Y += Dip;
            // The line is tied to the top of the float
            Vector2 knot = end - new Vector2(0f, _bobber.Height / 2f);

            float sag = isBiting ? 0f : Vector2.Distance(tip, knot) * Sag;
            Vector2 from = tip;
            for (int i = 1; i <= Segments; i++)
            {
                float part = i / (float)Segments;
                Vector2 to = Vector2.Lerp(tip, knot, part) + new Vector2(0f, 4f * part * (1f - part) * sag);
                Vector2 way = to - from;
                var color = new Color(LineColor.ToVector3() * getLight(from).ToVector3());
                spriteBatch.Draw(_pixel, from, null, color * 0.8f, MathF.Atan2(way.Y, way.X), Vector2.Zero, new Vector2(way.Length(), 1f), SpriteEffects.None, 0f);
                from = to;
            }
            spriteBatch.Draw(_bobber, end, null, getLight(end), 0f, new Vector2(_bobber.Width, _bobber.Height) / 2f, 1f, SpriteEffects.None, 0f);
        }
    }
}
