using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace TileMaster.Manager
{
    /// <summary>The smoke that defeated mobs vanish in, see <see cref="MobManager.Defeated"/>. Only for show.</summary>
    public class SmokeManager
    {
        private const int MinPuffs = 7;
        private const int MaxPuffs = 40;
        /// <summary>The area of a mob, in square pixels, that adds one more puff.</summary>
        private const float AreaPerPuff = 120f;
        /// <summary>The widest puffs, as a part of the size of the mob.</summary>
        private const float SizeFraction = 0.6f;
        private const float MinSize = 8f;
        private const float MaxSize = 36f;
        /// <summary>The size of a puff when it appears, as a part of its widest.</summary>
        private const float StartFraction = 0.5f;
        /// <summary>How fast the puffs at the edge of the mob move away from its middle, in pixels per second.</summary>
        private const float SpreadSpeed = 28f;
        /// <summary>How fast the smoke rises, in pixels per second.</summary>
        private const float RiseSpeed = 22f;
        private const float MinLifetime = 0.45f;
        /// <summary>Seconds until all the smoke of a mob is gone.</summary>
        public const float MaxLifetime = 0.9f;
        private const float MaxOpacity = 0.8f;

        private const int TextureSize = 12;
        private static readonly Color[] Shades = { new Color(235, 235, 235), new Color(205, 205, 210), new Color(170, 170, 178) };

        /// <param name="Position">Its middle, in world pixels.</param>
        /// <param name="MaxSize">How wide it gets, in pixels.</param>
        /// <param name="Age">In seconds.</param>
        /// <param name="Lifetime">The age at which it is gone, in seconds.</param>
        public readonly record struct Puff(Vector2 Position, Vector2 Velocity, Color Color, float MaxSize, float Age, float Lifetime)
        {
            private float Progress => MathHelper.Clamp(Age / Lifetime, 0f, 1f);

            /// <summary>In pixels. It grows fast at first, then slower.</summary>
            public float Size => MaxSize * MathHelper.Lerp(StartFraction, 1f, 1f - (1f - Progress) * (1f - Progress));

            /// <summary>From 0 to 1. It stays thick at first, and then fades.</summary>
            public float Opacity => MaxOpacity * (1f - Progress * Progress);
        }

        private readonly Random _random;
        private readonly List<Puff> _puffs = new List<Puff>();
        private Texture2D _texture;

        public SmokeManager(Random random = null) => _random = random ?? new Random();

        public IReadOnlyList<Puff> Puffs => _puffs;

        /// <summary>Fills an area with smoke. The larger it is, the more and the bigger the puffs.</summary>
        /// <param name="area">Where the mob was, in world pixels.</param>
        public void Add(Rectangle area)
        {
            var center = area.Center.ToVector2();
            int count = Math.Clamp(MinPuffs + (int)(area.Width * area.Height / AreaPerPuff), MinPuffs, MaxPuffs);
            float size = MathHelper.Clamp(Math.Max(area.Width, area.Height) * SizeFraction, MinSize, MaxSize);
            for (int i = 0; i < count; i++)
            {
                // From the middle, -1 to 1 to each side
                var side = new Vector2(_random.NextSingle() * 2f - 1f, _random.NextSingle() * 2f - 1f);
                var position = center + side * new Vector2(area.Width, area.Height) / 2f;
                var velocity = side * SpreadSpeed - new Vector2(0f, RiseSpeed * MathHelper.Lerp(0.5f, 1f, _random.NextSingle()));
                float lifetime = MathHelper.Lerp(MinLifetime, MaxLifetime, _random.NextSingle());
                _puffs.Add(new Puff(position, velocity, Shades[_random.Next(Shades.Length)], size * MathHelper.Lerp(0.6f, 1f, _random.NextSingle()), 0f, lifetime));
            }
        }

        public void Update(GameTime gameTime)
        {
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
            for (int i = 0; i < _puffs.Count; i++)
            {
                var puff = _puffs[i];
                _puffs[i] = puff with { Position = puff.Position + puff.Velocity * seconds, Age = puff.Age + seconds };
            }
            _puffs.RemoveAll(puff => puff.Age >= puff.Lifetime);
        }

        /// <param name="getLight">The light at a place, in world pixels.</param>
        public void Draw(SpriteBatch spriteBatch, Func<Vector2, Color> getLight)
        {
            if (_puffs.Count == 0) return;
            _texture ??= CreateTexture(spriteBatch.GraphicsDevice);
            foreach (var puff in _puffs)
            {
                var color = new Color(puff.Color.ToVector3() * getLight(puff.Position).ToVector3());
                spriteBatch.Draw(_texture, puff.Position, null, color * puff.Opacity, 0f, new Vector2(TextureSize / 2f), puff.Size / TextureSize, SpriteEffects.None, 0f);
            }
        }

        /// <summary>A white disc, a bit darker at the bottom.</summary>
        private static Texture2D CreateTexture(GraphicsDevice device)
        {
            var pixels = new Color[TextureSize * TextureSize];
            const float radius = TextureSize / 2f;
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    var fromCenter = new Vector2(x + 0.5f - radius, y + 0.5f - radius);
                    if (fromCenter.Length() > radius) continue;
                    pixels[y * TextureSize + x] = fromCenter.Y > radius * 0.4f ? new Color(215, 215, 215) : Color.White;
                }
            }
            var texture = new Texture2D(device, TextureSize, TextureSize);
            texture.SetData(pixels);
            return texture;
        }
    }
}
