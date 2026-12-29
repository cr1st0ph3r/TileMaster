using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using TileMaster.Helper;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>The particles that projectiles leave on their path, for those whose item has a <see cref="Trail"/>. Only for show.</summary>
    public class TrailManager
    {
        private const int MinSize = 2;
        private const int MaxSize = 4;
        /// <summary>The fastest that a particle drifts away, in pixels per second.</summary>
        private const float MaxDrift = 9f;
        /// <summary>The life of the shortest particles, as a part of that of the longest.</summary>
        private const float MinLifeFraction = 0.4f;
        private const float MaxOpacity = 0.85f;

        /// <param name="Position">Its middle, in world pixels.</param>
        /// <param name="Age">In seconds. Below 0 it is not seen yet.</param>
        /// <param name="Lifetime">The age at which it is gone, in seconds.</param>
        public readonly record struct Particle(Vector2 Position, Vector2 Velocity, Color Color, int Size, float Age, float Lifetime)
        {
            /// <summary>From 0 to 1. It fades little by little.</summary>
            public float Opacity => Age < 0f ? 0f : MaxOpacity * MathHelper.Clamp(1f - Age / Lifetime, 0f, 1f);
        }

        private readonly Random _random;
        private readonly List<Particle> _particles = new List<Particle>();
        private Texture2D _pixel;

        public TrailManager(Random random = null) => _random = random ?? new Random();

        public IReadOnlyList<Particle> Particles => _particles;

        /// <summary>Leaves particles on the path of one step of the game.</summary>
        /// <param name="from">Where the step began, in world pixels.</param>
        public void Add(Trail trail, Vector2 from, Vector2 to)
        {
            Vector2 path = to - from;
            float length = path.Length();
            if (length <= 0f) return;

            var side = new Vector2(-path.Y, path.X) / length;
            // What doesn't make a whole particle is the chance of one more, so slow ones leave as many for each pixel
            int count = (int)(length / trail.Spacing + _random.NextSingle());
            for (int i = 0; i < count; i++)
            {
                float along = _random.NextSingle();
                // The sum of two makes more of them near the middle
                float aside = (_random.NextSingle() + _random.NextSingle() - 1f) * trail.Width / 2f;
                float angle = _random.NextSingle() * MathHelper.TwoPi;
                var drift = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (_random.NextSingle() * MaxDrift);
                var color = trail.Palette[_random.Next(trail.Palette.Count)].Value;
                float lifetime = trail.Seconds * MathHelper.Lerp(MinLifeFraction, 1f, _random.NextSingle());
                // Projectiles are drawn up to a step behind where they are, so the particles wait to not be seen ahead of them
                float age = -along * (float)FixedStepClock.Step.TotalSeconds;
                _particles.Add(new Particle(from + path * along + side * aside, drift, color, _random.Next(MinSize, MaxSize + 1), age, lifetime));
            }
        }

        public void Update(GameTime gameTime)
        {
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
            int kept = 0;
            for (int i = 0; i < _particles.Count; i++)
            {
                var particle = _particles[i];
                particle = particle with { Position = particle.Position + particle.Velocity * seconds, Age = particle.Age + seconds };
                if (particle.Age < particle.Lifetime) _particles[kept++] = particle;
            }
            _particles.RemoveRange(kept, _particles.Count - kept);
        }

        /// <param name="getLight">The light at a place, in world pixels.</param>
        public void Draw(SpriteBatch spriteBatch, Func<Vector2, Color> getLight)
        {
            if (_particles.Count == 0) return;
            if (_pixel == null)
            {
                _pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
                _pixel.SetData(new[] { Color.White });
            }
            foreach (var particle in _particles)
            {
                if (particle.Opacity <= 0f) continue;
                var color = new Color(particle.Color.ToVector3() * getLight(particle.Position).ToVector3());
                spriteBatch.Draw(_pixel, particle.Position, null, color * particle.Opacity, 0f, new Vector2(0.5f), particle.Size, SpriteEffects.None, 0f);
            }
        }
    }
}
