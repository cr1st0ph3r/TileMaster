using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using TileMaster.Entity;

namespace TileMaster.Misc
{
    /// <summary>Draws the grappling hook of the player and its chain.</summary>
    public static class GrapplingHookRenderer
    {
        /// <param name="alpha">How far between the last two steps it is drawn, see <see cref="Helper.FixedStepClock.Alpha"/>.</param>
        /// <param name="getLight">The light at a place, in world pixels.</param>
        public static void Draw(SpriteBatch spriteBatch, Player player, float alpha, Func<Vector2, Color> getLight)
        {
            var hook = player.Hook;
            // Without its textures it still works
            if (!hook.IsOut || hook.Item.Texture is not Texture2D head || hook.Item.ChainTexture is not Texture2D chain) return;

            Vector2 body = player.BodyCenter + player.DrawPosition - player.GetPosition();
            Vector2 tip = Vector2.Lerp(hook.PreviousPosition, hook.Position, alpha);
            Vector2 way = tip - body;
            float length = way.Length() - head.Width;
            if (way == Vector2.Zero) return;

            Vector2 direction = Vector2.Normalize(way);
            float rotation = MathF.Atan2(way.Y, way.X);
            // From the hook on, so that the links don't slide along the chain while the player moves
            for (float at = length; at > 0f; at -= chain.Width)
            {
                int width = (int)MathF.Ceiling(Math.Min(chain.Width, at));
                var part = new Rectangle(chain.Width - width, 0, width, chain.Height);
                Vector2 end = body + direction * at;
                spriteBatch.Draw(chain, end, part, getLight(end), rotation, new Vector2(width, chain.Height / 2f), 1f, SpriteEffects.None, 0f);
            }
            // The light in front of the block that it is stuck in
            spriteBatch.Draw(head, tip, null, getLight(tip - direction * head.Width), rotation, new Vector2(head.Width, head.Height / 2f), 1f, SpriteEffects.None, 0f);
        }
    }
}
