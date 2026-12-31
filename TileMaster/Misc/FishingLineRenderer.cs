using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using TileMaster.Entity;
using TileMaster.Manager;
using TileMaster.UI;

namespace TileMaster.Misc
{
    /// <summary>Draws the fishing line, from the tip of the rod to its float, and what is pulled in with it.</summary>
    public class FishingLineRenderer
    {
        private const int Segments = 14;
        /// <summary>How far the line hangs down in the middle, as a part of its length. It is tight while something pulls on it.</summary>
        private const float Sag = 0.12f;
        /// <summary>How deep the float dips while something bites, in pixels.</summary>
        private const float Dip = 5f;
        /// <summary>Of what hangs on the line, in pixels. As large as the items on the ground.</summary>
        private const float CatchSize = 2f * PickupManager.HalfSize;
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

            float sag = isBiting || fishing.State == FishingState.Reeling ? 0f : Vector2.Distance(tip, knot) * Sag;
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
            if (fishing.Caught is Item caught) DrawCatch(spriteBatch, fishing, caught, tip, end, getLight(end));
            spriteBatch.Draw(_bobber, end, null, getLight(end), 0f, new Vector2(_bobber.Width, _bobber.Height) / 2f, 1f, SpriteEffects.None, 0f);
        }

        /// <summary>It hangs on the float by its mouth, away from the rod, and struggles.</summary>
        private static void DrawCatch(SpriteBatch spriteBatch, FishingManager fishing, Item caught, Vector2 tip, Vector2 end, Color light)
        {
            var icon = ItemIcons.Get(caught);
            Vector2 pull = tip - end;
            // The mouth of the icons is at the left. Mirrored on the other side of the player, so that it is never on its back
            bool isMirrored = pull.X > 0f;
            float direction = MathF.Atan2(pull.Y, pull.X) + (isMirrored ? 0f : MathF.PI);
            float struggle = caught.IsFish ? MathF.Sin(fishing.ReelTime * 45f) * 0.3f : 0f;
            var bounds = icon.Bounds;
            var mouth = new Vector2(isMirrored ? bounds.Width : 0f, bounds.Height / 2f);
            for (int i = 0; i < fishing.CaughtQuantity; i++)
            {
                // Two hang apart from each other
                float spread = (i - (fishing.CaughtQuantity - 1) / 2f) * 0.9f;
                spriteBatch.Draw(icon.Texture, end, bounds, light, direction + spread + struggle, mouth, CatchSize / bounds.Width,
                    isMirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
            }
        }
    }
}
