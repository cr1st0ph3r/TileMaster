using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>The flames over the player and the mobs that burn. Only for show: <see cref="Entity.Entity"/> has what burning does.</summary>
    public class FlameManager
    {
        /// <summary>The textures have these frames side by side.</summary>
        public const int Frames = 4;
        public const int FrameWidth = 9;
        public const int FrameHeight = 12;
        private const float FrameTime = 0.09f;

        /// <summary>One flame for each of these square pixels of the body.</summary>
        private const int AreaPerFlame = 180;
        private const int MinFlames = 3;

        // Seconds that a flame is seen before it appears again somewhere else. Each one has its own, so they never go together
        private const float MinLifetime = 0.6f;
        private const float MaxLifetime = 1.1f;
        /// <summary>The part of its life in which a flame fades in, and the same again to fade out.</summary>
        private const float FadeFraction = 0.35f;
        /// <summary>The last seconds of the fire, in which all the flames fade out.</summary>
        private const float EndFadeSeconds = 0.4f;
        private const float MaxOpacity = 0.9f;

        /// <param name="Offset">Its top left corner, from that of the hitbox.</param>
        /// <param name="Opacity">From 0 to 1.</param>
        public readonly record struct Flame(Vector2 Offset, int Frame, bool IsMirrored, float Opacity);

        /// <summary>The flames of each fire. Empty when it runs without textures.</summary>
        private readonly Dictionary<StatusEffect, Texture2D> _textures = new Dictionary<StatusEffect, Texture2D>();
        private double _time;

        /// <param name="content">Where the textures are loaded from, or null to run without them.</param>
        public FlameManager(ContentManager content)
        {
            if (content == null) return;
            foreach (var fire in Enum.GetValues<StatusEffect>().Where(effect => StatusEffectRules.For(effect).IsFire))
            {
                _textures[fire] = content.Load<Texture2D>($"Particles/{StatusEffectRules.For(fire).Flames}");
            }
        }

        public void Update(GameTime gameTime) => _time += gameTime.ElapsedGameTime.TotalSeconds;

        /// <summary>The flames on a body, the more the larger it is. Each fades in at a random place, fades out, and starts again at another.</summary>
        /// <param name="seed">Different for each body, or all would burn the same way.</param>
        /// <param name="time">Seconds, to animate them. The same time always gives the same flames.</param>
        public static IEnumerable<Flame> GetFlames(int width, int height, int seed, double time)
        {
            int count = Math.Max(MinFlames, width * height / AreaPerFlame);
            for (int i = 0; i < count; i++)
            {
                float lifetime = MathHelper.Lerp(MinLifetime, MaxLifetime, GetRandom(seed, i, 0, 0));
                // They start at different moments
                double lives = time / lifetime + GetRandom(seed, i, 0, 1);
                int life = (int)lives;
                float age = (float)(lives - life);
                float opacity = MaxOpacity * Math.Min(1f, Math.Min(age, 1f - age) / FadeFraction);

                float y = GetRandom(seed, i, life, 2) * Math.Max(0, height - FrameHeight);
                // Narrower towards the top, like heads and slimes, or flames would hang in the air next to them
                float fromBottom = 1f - (y + FrameHeight / 2f) / height;
                float reach = MathF.Sqrt(Math.Max(0f, 1f - fromBottom * fromBottom)) * (width - FrameWidth / 2f) / 2f;
                float x = width / 2f + (GetRandom(seed, i, life, 3) * 2f - 1f) * reach - FrameWidth / 2f;

                int frame = (int)(age * lifetime / FrameTime) + i;
                yield return new Flame(new Vector2(x, y), frame % Frames, GetRandom(seed, i, life, 4) < 0.5f, opacity);
            }
        }

        /// <summary>A number from 0 to 1 that is always the same for the same values, so nothing about the flames has to be kept.</summary>
        private static float GetRandom(int seed, int flame, int life, int use)
        {
            unchecked
            {
                uint hash = (uint)seed;
                foreach (int value in stackalloc[] { flame, life, use })
                {
                    hash = (hash ^ (uint)value) * 0x9E3779B1;
                    hash = (hash ^ (hash >> 15)) * 0x85EBCA77;
                    hash ^= hash >> 13;
                }
                return (hash >> 8) / (float)(1 << 24);
            }
        }

        /// <summary>Draws the flames of an entity over it, if it burns. Each fire has its own.</summary>
        public void Draw(SpriteBatch spriteBatch, Entity.Entity entity)
        {
            foreach (var fire in entity.Fires)
            {
                if (_textures.TryGetValue(fire, out var texture)) Draw(spriteBatch, entity, fire, texture);
            }
        }

        private void Draw(SpriteBatch spriteBatch, Entity.Entity entity, StatusEffect fire, Texture2D texture)
        {
            var body = entity.GetRectangle();
            float strength = Math.Min(1f, entity.Effects[fire] / EndFadeSeconds);
            foreach (var flame in GetFlames(body.Width, body.Height, RuntimeHelpers.GetHashCode(entity) + (int)fire, _time))
            {
                var source = new Rectangle(flame.Frame * FrameWidth, 0, FrameWidth, FrameHeight);
                var effects = flame.IsMirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                // Fire glows on its own, so it doesn't depend on the light there
                spriteBatch.Draw(texture, entity.DrawPosition + flame.Offset, source, Color.White * (flame.Opacity * strength), 0f, Vector2.Zero, 1f, effects, 0f);
            }
        }
    }
}
