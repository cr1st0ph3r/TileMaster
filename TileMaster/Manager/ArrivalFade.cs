using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace TileMaster.Manager
{
    /// <summary>
    /// Covers the world in black when the player appears somewhere else, until the light of the new place is ready, and then
    /// fades away. Only for show.
    /// </summary>
    public class ArrivalFade
    {
        /// <summary>Seconds it takes to fade away.</summary>
        public const float FadeSeconds = 0.35f;

        /// <summary>The longest it waits for the light, in seconds.</summary>
        public const float MaxWait = 1f;

        private float _waitLeft;
        private Texture2D _pixel;

        /// <summary>From 0, when it can't be seen, to 1.</summary>
        public float Opacity { get; private set; }

        public void Start()
        {
            Opacity = 1f;
            _waitLeft = MaxWait;
        }

        /// <summary>The light is ready, so it can fade away.</summary>
        public void Reveal() => _waitLeft = 0f;

        public void Update(float seconds)
        {
            if (_waitLeft > 0f) _waitLeft -= seconds;
            else Opacity = Math.Max(0f, Opacity - seconds / FadeSeconds);
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            if (Opacity <= 0f) return;
            if (_pixel == null)
            {
                _pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
                _pixel.SetData(new[] { Color.White });
            }
            spriteBatch.Begin();
            spriteBatch.Draw(_pixel, spriteBatch.GraphicsDevice.Viewport.Bounds, Color.Black * Opacity);
            spriteBatch.End();
        }
    }
}
