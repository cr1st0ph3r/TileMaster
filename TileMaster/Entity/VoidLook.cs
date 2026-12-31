using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using TileMaster.Manager;
using TileMaster.Model;

namespace TileMaster.Entity
{
    /// <summary>
    /// What a complete set with <see cref="ItemSet.VoidLook"/> does to the player: glowing eyes, an edge around the body and wisps that rise from it.
    /// Its light is too faint to explore with.
    /// </summary>
    public class VoidLook
    {
        /// <summary>How long it takes to appear and to fade out.</summary>
        private const float FadeSeconds = 0.6f;
        private const float PulseSeconds = 2.4f;
        private const float MinEdgeOpacity = 0.35f;
        private const float MaxEdgeOpacity = 0.8f;

        private const float WispsPerSecond = 13f;
        /// <summary>How many there are at once when the set is completed.</summary>
        public const int BurstWisps = 36;
        private const float MinWispSeconds = 0.7f;
        private const float MaxWispSeconds = 1.5f;
        private const float MaxWispOpacity = 1f;

        /// <summary>The light around the player. Loses strength like any other, so little of it is left after a few tiles.</summary>
        public static readonly Item Glow = new Item { Name = "Void Glow", IsLightSource = true, LightColor = new Color(178, 96, 255), LightIntensity = 0.6f };

        private static readonly Color[] WispColors = { new Color(66, 28, 112), new Color(104, 44, 176), new Color(170, 88, 240) };

        /// <param name="Position">Its middle, in world pixels. It stays behind when the player moves on.</param>
        public readonly record struct Wisp(Vector2 Position, Vector2 Velocity, Color Color, int Size, float Age, float Lifetime)
        {
            /// <summary>From 0 to 1. It fades little by little.</summary>
            public float Opacity => MaxWispOpacity * MathHelper.Clamp(1f - Age / Lifetime, 0f, 1f);
        }

        private readonly Random _random;
        private readonly List<Wisp> _wisps = new List<Wisp>();
        private readonly Dictionary<Animation, (Texture2D Edge, Texture2D Eyes)> _overlays = new Dictionary<Animation, (Texture2D Edge, Texture2D Eyes)>();
        private Texture2D _pixel;
        private bool _wasWorn;
        private float _time;
        private float _nextWisp;

        public VoidLook(Random random = null) => _random = random ?? new Random();

        public IReadOnlyList<Wisp> Wisps => _wisps;

        /// <summary>From 0, when nothing of it is seen, to 1.</summary>
        public float Strength { get; private set; }

        public float EdgeOpacity => Strength * MathHelper.Lerp(MinEdgeOpacity, MaxEdgeOpacity, (1f - MathF.Cos(_time / PulseSeconds * MathHelper.TwoPi)) / 2f);

        /// <param name="pose">The name of the texture of the animation.</param>
        public void Load(ContentManager content, Animation animation, string pose) =>
            _overlays[animation] = (content.Load<Texture2D>($"Entities/Player/{pose}VoidEdge"), content.Load<Texture2D>($"Entities/Player/{pose}VoidEyes"));

        /// <summary>Once per frame.</summary>
        /// <param name="isWorn">Whether the set is complete.</param>
        /// <param name="position">The top left corner of the body, in world pixels.</param>
        public void Update(float seconds, bool isWorn, Vector2 position, int width, int height)
        {
            Strength = MathHelper.Clamp(Strength + (isWorn ? seconds : -seconds) / FadeSeconds, 0f, 1f);
            // The pulse starts when the edge appears
            _time = Strength > 0f ? (_time + seconds) % PulseSeconds : 0f;

            _wisps.RemoveAll(wisp => wisp.Age + seconds >= wisp.Lifetime);
            for (int i = 0; i < _wisps.Count; i++)
            {
                _wisps[i] = _wisps[i] with { Position = _wisps[i].Position + _wisps[i].Velocity * seconds, Age = _wisps[i].Age + seconds };
            }

            if (isWorn)
            {
                if (!_wasWorn)
                {
                    for (int i = 0; i < BurstWisps; i++) AddWisp(position, width, height);
                }
                _nextWisp += seconds * WispsPerSecond;
                for (; _nextWisp >= 1f; _nextWisp--) AddWisp(position, width, height);
            }
            _wasWorn = isWorn;
        }

        private void AddWisp(Vector2 position, int width, int height)
        {
            // Also a bit to the sides, or the body would hide most of them
            var place = position + new Vector2((_random.NextSingle() * 1.6f - 0.3f) * width, _random.NextSingle() * height);
            var velocity = new Vector2((_random.NextSingle() - 0.5f) * 14f, -MathHelper.Lerp(12f, 30f, _random.NextSingle()));
            float lifetime = MathHelper.Lerp(MinWispSeconds, MaxWispSeconds, _random.NextSingle());
            _wisps.Add(new Wisp(place, velocity, WispColors[_random.Next(WispColors.Length)], _random.Next(2, 4), 0f, lifetime));
        }

        /// <summary>The wisps and the edge, before the body is drawn.</summary>
        /// <param name="opacity">That of the body, from 0 to 1.</param>
        public void DrawBehind(SpriteBatch spriteBatch, AnimationManager body, SpriteEffects flip, Vector2 offset, float opacity)
        {
            if (_wisps.Count > 0 && _pixel == null)
            {
                _pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
                _pixel.SetData(new[] { Color.White });
            }
            foreach (var wisp in _wisps)
            {
                spriteBatch.Draw(_pixel, wisp.Position, null, wisp.Color * wisp.Opacity, 0f, new Vector2(0.5f), wisp.Size, SpriteEffects.None, 0f);
            }
            if (Strength > 0f && _overlays.TryGetValue(body.CurrentAnimation, out var overlay)) body.DrawOverlay(spriteBatch, overlay.Edge, Color.White * (EdgeOpacity * opacity), flip, offset);
        }

        /// <summary>The eyes, over the body. They glow, so the light there doesn't matter.</summary>
        public void DrawEyes(SpriteBatch spriteBatch, AnimationManager body, SpriteEffects flip, Vector2 offset, float opacity)
        {
            if (Strength > 0f && _overlays.TryGetValue(body.CurrentAnimation, out var overlay)) body.DrawOverlay(spriteBatch, overlay.Eyes, Color.White * (Strength * opacity), flip, offset);
        }
    }
}
