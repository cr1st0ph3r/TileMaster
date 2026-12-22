using Microsoft.Xna.Framework;
using System;
using System.Globalization;

namespace TileMaster.Manager
{
    /// <summary>
    /// The world clock, and the colours of the sky and the sunlight at each time of the day.
    /// </summary>
    /// <remarks>
    /// Times go from 0 to 1: 0 is midnight, 0.25 sunrise (06:00), 0.5 noon and 0.75 sunset (18:00).
    /// The clock runs slower while the sun is up, so days last longer than nights.
    /// </remarks>
    public class DayNightCycle
    {
        /// <summary>Real seconds between sunrise and sunset.</summary>
        public const float DaySeconds = 750f;

        /// <summary>Real seconds between sunset and sunrise.</summary>
        public const float NightSeconds = 450f;

        public const float Sunrise = 0.25f;
        public const float Sunset = 0.75f;

        /// <summary>Time at which new worlds start: a bit after dawn.</summary>
        public const float StartTime = 0.3f;

        /// <summary>The colours at one moment of the day. Moments in between are blended.</summary>
        /// <param name="Sunlight">Light that reaches the tiles from the sky.</param>
        /// <param name="Haze">Tint of the clouds and the farthest scenery.</param>
        /// <param name="HorizonGlow">How far the horizon colour rises, from 0 to 1. Lets it show above the hills at dawn and dusk.</param>
        private readonly record struct Key(float Time, Color Sunlight, Color Haze, Color SkyTop, Color SkyHorizon, float Stars, float HorizonGlow);

        private static readonly Color NightLight = new Color(64, 76, 122);
        private static readonly Color NightHaze = new Color(48, 60, 106);
        private static readonly Color NightTop = new Color(8, 10, 30);
        private static readonly Color NightHorizon = new Color(32, 44, 84);
        private static readonly Color DayTop = new Color(0x5A, 0xD2, 0xD2);
        private static readonly Color DayHorizon = new Color(0xC4, 0xF5, 0xE8);

        // Sorted by time. The first and last must match, because midnight is both.
        private static readonly Key[] Keys =
        {
            new Key(0.000f, NightLight, NightHaze, NightTop, NightHorizon, 1f, 1f),
            new Key(0.200f, NightLight, NightHaze, NightTop, NightHorizon, 1f, 1f),
            new Key(0.228f, new Color(122, 96, 124), new Color(134, 96, 136), new Color(44, 44, 96), new Color(214, 122, 138), 0.45f, 1f),
            new Key(0.250f, new Color(236, 164, 134), new Color(244, 170, 156), new Color(92, 122, 172), new Color(255, 184, 140), 0f, 1f),
            new Key(0.285f, Color.White, Color.White, DayTop, DayHorizon, 0f, 0f),
            new Key(0.710f, Color.White, Color.White, DayTop, DayHorizon, 0f, 0f),
            new Key(0.745f, new Color(255, 158, 86), new Color(255, 162, 112), new Color(104, 92, 154), new Color(255, 152, 72), 0f, 1f),
            new Key(0.770f, new Color(150, 90, 104), new Color(156, 88, 122), new Color(48, 36, 92), new Color(222, 92, 84), 0.4f, 1f),
            new Key(0.800f, NightLight, NightHaze, NightTop, NightHorizon, 1f, 1f),
            new Key(1.000f, NightLight, NightHaze, NightTop, NightHorizon, 1f, 1f),
        };

        private float _timeOfDay;

        public DayNightCycle()
        {
            TimeOfDay = StartTime;
        }

        /// <summary>Current time, from 0 (midnight) up to but not including 1. Values outside wrap around.</summary>
        public float TimeOfDay
        {
            get => _timeOfDay;
            set
            {
                float wrapped = float.IsFinite(value) ? value - MathF.Floor(value) : StartTime;
                _timeOfDay = wrapped >= 1f ? 0f : wrapped;
                ApplyColors();
            }
        }

        public bool IsSunUp => _timeOfDay >= Sunrise && _timeOfDay < Sunset;

        /// <summary>Light that reaches the tiles from the sky. White during the day.</summary>
        public Color Sunlight { get; private set; }

        /// <summary>Tint of the clouds and the farthest scenery. White during the day.</summary>
        public Color Haze { get; private set; }

        public Color SkyTop { get; private set; }
        public Color SkyHorizon { get; private set; }

        /// <summary>Opacity of the stars, from 0 to 1.</summary>
        public float Stars { get; private set; }

        /// <summary>How far the horizon colour rises in the sky, from 0 to 1.</summary>
        public float HorizonGlow { get; private set; }

        /// <summary>
        /// Position of the sun on its wheel, relative to the centre: X goes from -1 (sunrise) to 1 (sunset)
        /// and Y is the height, 1 at noon and negative while it is below the horizon. The moon is on the opposite side.
        /// </summary>
        public Vector2 SunDirection
        {
            get
            {
                float angle = (_timeOfDay - Sunrise) * MathHelper.TwoPi;
                return new Vector2(-MathF.Cos(angle), MathF.Sin(angle));
            }
        }

        public void Update(GameTime gameTime)
        {
            Advance((float)gameTime.ElapsedGameTime.TotalSeconds);
        }

        /// <summary>Moves the clock forward by an amount of real time.</summary>
        public void Advance(float seconds)
        {
            float halfCycleSeconds = IsSunUp ? DaySeconds : NightSeconds;
            TimeOfDay = _timeOfDay + seconds * 0.5f / halfCycleSeconds;
        }

        /// <summary>
        /// Reads a time written as a name (dawn, day, noon, dusk, night, midnight) or as an hour ("18" or "18:30").
        /// </summary>
        public static bool TryParseTime(string text, out float timeOfDay)
        {
            switch (text?.Trim().ToLowerInvariant())
            {
                case "dawn": timeOfDay = 0.235f; return true;
                case "day": timeOfDay = StartTime; return true;
                case "noon": timeOfDay = 0.5f; return true;
                case "dusk": timeOfDay = 0.735f; return true;
                case "night": timeOfDay = 0.81f; return true;
                case "midnight": timeOfDay = 0f; return true;
            }

            timeOfDay = 0f;
            var parts = (text ?? string.Empty).Trim().Split(':');
            int minutes = 0;
            if (parts.Length > 2
                || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int hours) || hours > 23
                || (parts.Length == 2 && (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out minutes) || minutes > 59)))
            {
                return false;
            }
            timeOfDay = (hours * 60 + minutes) / 1440f;
            return true;
        }

        public override string ToString()
        {
            int minutes = (int)(_timeOfDay * 1440f + 0.5f) % 1440;
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

        private void ApplyColors()
        {
            int next = 1;
            while (next < Keys.Length - 1 && Keys[next].Time <= _timeOfDay) next++;
            Key a = Keys[next - 1];
            Key b = Keys[next];
            float amount = (_timeOfDay - a.Time) / (b.Time - a.Time);

            Sunlight = Color.Lerp(a.Sunlight, b.Sunlight, amount);
            Haze = Color.Lerp(a.Haze, b.Haze, amount);
            SkyTop = Color.Lerp(a.SkyTop, b.SkyTop, amount);
            SkyHorizon = Color.Lerp(a.SkyHorizon, b.SkyHorizon, amount);
            Stars = MathHelper.Lerp(a.Stars, b.Stars, amount);
            HorizonGlow = MathHelper.Lerp(a.HorizonGlow, b.HorizonGlow, amount);
        }
    }
}
