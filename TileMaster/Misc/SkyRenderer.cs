using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using TileMaster.Entity.Enums;
using TileMaster.Manager;

namespace TileMaster.Misc
{
    /// <summary>
    /// Draws the sky behind the surface scenery: gradient, stars, sun and moon. All of its art is made in
    /// code, because the colours change with the time of the day and the weather.
    /// </summary>
    public class SkyRenderer
    {
        /// <summary>Screen pixels per texture pixel, the same as the rest of the surface art.</summary>
        private const int Scale = 2;

        private const int GradientSteps = 14;
        private const int GradientWidth = 64;
        private const int StarCount = 140;

        /// <summary>Height of the centre of the sun and moon wheel, as a fraction of the screen.</summary>
        private const float WheelCenterY = 0.3f;
        private const float WheelRadiusX = 0.38f;
        private const float WheelRadiusY = 0.2f;

        /// <summary>Where the gradient ends when the horizon glows, as a fraction of the screen: just above the hills.</summary>
        private const float GlowHorizonY = 0.42f;

        /// <summary>Vertical parallax of the wheel. Matches the mountains, so the sun sets behind them at any height.</summary>
        private const float WheelParallax = 0.05f;

        private static readonly Color HighSun = new Color(255, 246, 196);
        private static readonly Color LowSun = new Color(255, 150, 62);

        private static readonly int[,] Bayer =
        {
            { 0, 8, 2, 10 },
            { 12, 4, 14, 6 },
            { 3, 11, 1, 9 },
            { 15, 7, 13, 5 },
        };

        /// <summary>A star. X and Y are fractions of the screen.</summary>
        private readonly record struct Star(float X, float Y, float Brightness, float Phase, int Size);

        private readonly DayNightCycle _cycle;
        private readonly WeatherCycle _weather;
        private readonly WorldEventManager _events;
        private readonly GraphicsDevice _device;
        private readonly Texture2D _pixel;
        private Texture2D _gradient;
        private Texture2D _glowGradient;
        /// <summary>The height of the screen the gradients were made for.</summary>
        private int _gradientScreenHeight;
        private readonly Texture2D _sun;
        private readonly Texture2D _moon;
        private readonly Texture2D _nightmareMoon;
        private readonly Texture2D _glow;
        private readonly Star[] _stars;

        /// <param name="events">Some change the moon. Null for a sky without them, like that of the menu.</param>
        public SkyRenderer(GraphicsDevice device, DayNightCycle cycle, WeatherCycle weather, WorldEventManager events = null)
        {
            _device = device;
            _cycle = cycle;
            _weather = weather;
            _events = events;
            _pixel = CreateTexture(1, 1, (x, y) => Color.White);
            CreateGradients(device.Viewport.Height);
            _sun = CreateTexture(28, 28, (x, y) => Distance(x, y, 28) <= 13.5f ? Color.White : Color.Transparent);
            _moon = CreateTexture(24, 24, MoonPixel);
            _nightmareMoon = CreateTexture(NightmareMoon.Size, NightmareMoon.Size, NightmareMoon.GetPixel);
            _glow = CreateTexture(96, 96, GlowPixel);
            _stars = CreateStars();
        }

        /// <summary>Frees the textures, which are made here and not loaded from the content.</summary>
        public void Dispose()
        {
            foreach (var texture in new[] { _pixel, _gradient, _glowGradient, _sun, _moon, _nightmareMoon, _glow }) texture?.Dispose();
        }

        /// <summary>Draws the sky over the whole screen, in its own sprite batches.</summary>
        public void Draw(GameTime gameTime, SpriteBatch spriteBatch, float cameraY)
        {
            int width = _device.Viewport.Width;
            int height = _device.Viewport.Height;
            if (height != _gradientScreenHeight) CreateGradients(height);

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
            spriteBatch.Draw(_pixel, new Rectangle(0, 0, width, height), _weather.SkyHorizon);
            spriteBatch.End();

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            DrawGradient(spriteBatch, _gradient, width, 1f - _cycle.HorizonGlow);
            DrawGradient(spriteBatch, _glowGradient, width, _cycle.HorizonGlow);

            if (_weather.Stars > 0f)
            {
                DrawStars(spriteBatch, width, height, gameTime.TotalGameTime.TotalSeconds);
            }

            float centerY = ScrollingBackground.GetAnchoredScreenY(WheelCenterY, WheelParallax, cameraY, height, Global.GroundLevel * Global.TileSize);
            var center = new Vector2(width * 0.5f, centerY);
            var radius = new Vector2(width * WheelRadiusX, height * WheelRadiusY);
            Vector2 sun = _cycle.SunDirection;

            // Orange close to the horizon, pale when high
            Color sunColor = Color.Lerp(LowSun, HighSun, MathHelper.Clamp(sun.Y * 2.5f, 0f, 1f));
            // The glow goes away while the sun sinks behind the mountains
            float sunGlow = MathHelper.Clamp(1f + sun.Y * 2.5f, 0f, 1f);
            DrawBody(spriteBatch, _sun, center + new Vector2(sun.X, -sun.Y) * radius, sunColor * _weather.SunOpacity, sunColor * (_weather.SunOpacity * MathHelper.Lerp(0.5f, 0.2f, MathHelper.Clamp(sun.Y * 2f, 0f, 1f)) * sunGlow));
            bool isNightmare = _events?.Current == WorldEvent.Nightmare;
            Color moonGlow = isNightmare ? new Color(230, 50, 40) * 0.6f : new Color(120, 140, 200) * 0.4f;
            DrawBody(spriteBatch, isNightmare ? _nightmareMoon : _moon, center + new Vector2(-sun.X, sun.Y) * radius, Color.White * _weather.SunOpacity, moonGlow * _weather.Stars);
            spriteBatch.End();
        }

        private void DrawGradient(SpriteBatch spriteBatch, Texture2D gradient, int width, float opacity)
        {
            if (opacity <= 0f) return;
            for (int x = 0; x < width; x += GradientWidth * Scale)
            {
                spriteBatch.Draw(gradient, new Vector2(x, 0), null, _weather.SkyTop * opacity, 0f, Vector2.Zero, Scale, SpriteEffects.None, 0f);
            }
        }

        private void DrawBody(SpriteBatch spriteBatch, Texture2D texture, Vector2 position, Color color, Color glow)
        {
            // Whole art pixels, so it lines up with the rest of the background
            position = new Vector2(MathF.Round(position.X / Scale), MathF.Round(position.Y / Scale)) * Scale;

            // No alpha makes the glow additive
            glow.A = 0;
            spriteBatch.Draw(_glow, position, null, glow, 0f, new Vector2(_glow.Width / 2, _glow.Height / 2), Scale * 2, SpriteEffects.None, 0f);
            spriteBatch.Draw(texture, position, null, color, 0f, new Vector2(texture.Width / 2, texture.Height / 2), Scale, SpriteEffects.None, 0f);
        }

        private void DrawStars(SpriteBatch spriteBatch, int width, int height, double seconds)
        {
            foreach (var star in _stars)
            {
                float twinkle = 0.8f + 0.2f * (float)Math.Sin(seconds * 1.5 + star.Phase);
                var position = new Rectangle((int)(star.X * width) / Scale * Scale, (int)(star.Y * height) / Scale * Scale, star.Size, star.Size);
                spriteBatch.Draw(_pixel, position, Color.White * (star.Brightness * twinkle * _weather.Stars));
            }
        }

        private static Star[] CreateStars()
        {
            // Fixed seed: the same sky every night
            var random = new Random(1234);
            var stars = new Star[StarCount];
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i] = new Star(
                    random.NextSingle(),
                    random.NextSingle() * 0.6f,
                    0.3f + 0.7f * random.NextSingle(),
                    random.NextSingle() * MathHelper.TwoPi,
                    random.Next(8) == 0 ? Scale * 2 : Scale);
            }
            return stars;
        }

        private void CreateGradients(int screenHeight)
        {
            _gradient?.Dispose();
            _glowGradient?.Dispose();
            _gradientScreenHeight = screenHeight;
            int height = (screenHeight + Scale - 1) / Scale;
            _gradient = CreateGradient(height);
            _glowGradient = CreateGradient((int)(height * GlowHorizonY));
        }

        /// <summary>White that fades out from top to bottom in dithered steps. Tinted with the colour of the top of the sky.</summary>
        private Texture2D CreateGradient(int height)
        {
            return CreateTexture(GradientWidth, height, (x, y) =>
            {
                float level = (1f - y / (float)Math.Max(1, height - 1)) * (GradientSteps - 1);
                float threshold = (Bayer[y % 4, x % 4] + 0.5f) / 16f;
                int step = Math.Min(GradientSteps - 1, (int)(level + threshold));
                return Color.White * (step / (float)(GradientSteps - 1));
            });
        }

        private static Color MoonPixel(int x, int y)
        {
            const int size = 24;
            if (Distance(x, y, size) > 11.5f) return Color.Transparent;

            bool crater = InCircle(x, y, 8, 8, 3) || InCircle(x, y, 15, 13, 2.3f) || InCircle(x, y, 9, 17, 2) || InCircle(x, y, 16, 6, 1.3f);
            if (crater) return new Color(176, 186, 212);

            // Shaded lower right edge
            return InCircle(x, y, 10, 10, 11.5f) ? new Color(232, 236, 248) : new Color(200, 208, 230);
        }

        private static Color GlowPixel(int x, int y)
        {
            const int size = 96;
            const int steps = 10;
            float strength = MathHelper.Clamp(1f - Distance(x, y, size) / (size / 2f), 0f, 1f);
            float threshold = (Bayer[y % 4, x % 4] + 0.5f) / 16f;
            return Color.White * ((int)(strength * strength * steps + threshold) / (float)steps);
        }

        private static float Distance(int x, int y, int size)
        {
            float dx = x + 0.5f - size / 2f;
            float dy = y + 0.5f - size / 2f;
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        private static bool InCircle(int x, int y, float cx, float cy, float radius)
        {
            return (x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius;
        }

        private Texture2D CreateTexture(int width, int height, Func<int, int, Color> pixel)
        {
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = pixel(x, y);
                }
            }
            var texture = new Texture2D(_device, width, height);
            texture.SetData(pixels);
            return texture;
        }
    }
}
