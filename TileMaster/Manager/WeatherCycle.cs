using Microsoft.Xna.Framework;
using System;
using TileMaster.Entity.Enums;

namespace TileMaster.Manager
{
    /// <summary>
    /// The weather of the world, and the colours of the sky and the sunlight once they went through the clouds.
    /// </summary>
    /// <remarks>
    /// There is one weather for the whole world, which goes on day and night. It only rains in the forest: in the
    /// tundra forest it snows instead, and in the desert and the void a rainy world is overcast. Clouds always come before the rain,
    /// and each change fades in. Some rains, and snowfalls, come with fog. The void also takes most of the light away, whatever the weather,
    /// and the dense trees of the dark forest some of it.
    /// </remarks>
    public class WeatherCycle
    {
        /// <summary>Seconds a sunny sky takes to become a rainy one, or the other way around.</summary>
        public const float FadeSeconds = 10f;

        /// <summary>Light on the surface during the day, compared with a sunny one.</summary>
        public const float OvercastBrightness = 0.75f;

        /// <summary>
        /// The same while it rains or snows. Mobs whose <see cref="Model.MobSpawnRule.MaxLight"/> is at least this, like zombies,
        /// can appear on the surface then.
        /// </summary>
        public const float RainBrightness = 0.5f;

        /// <summary>Part of the light of the day that reaches the void.</summary>
        public const float VoidDaylight = 0.2f;

        /// <summary>The same at night, which is dim already. It leaves about as little as the day.</summary>
        public const float VoidMoonlight = 0.4f;

        /// <summary>Part of the light that gets through the trees of the dark forest, day and night, whatever the weather.</summary>
        public const float DarkForestLight = 0.8f;

        private const float OvercastCloudCover = 0.85f;

        /// <summary>One of this many rains is foggy.</summary>
        private const int FoggyRainOdds = 3;

        private readonly DayNightCycle dayNight;
        private readonly Random random;
        /// <summary>The last biome the player was in, or null when none was found since the weather was set.</summary>
        private Biome? biome;

        public WeatherCycle(DayNightCycle dayNight, Random random = null)
        {
            this.dayNight = dayNight;
            this.random = random ?? new Random();
            Restore(Weather.Sunny, 0f);
        }

        /// <summary>The weather of the world. Where the player is it can be another, see <see cref="Local"/>.</summary>
        public Weather Current { get; private set; }

        /// <summary>Seconds until the weather changes.</summary>
        public float TimeLeft { get; private set; }

        /// <summary>The weather where the player is. In the tundra forest, the rain is snow.</summary>
        public Weather Local => Current is (Weather.Rainy or Weather.FoggyRain) && biome is not (null or Biome.Forest or Biome.DarkForest or Biome.TundraForest) ? Weather.Overcast : Current;

        /// <summary>How much of the sunlight gets through the clouds during the day, from 0 to 1.</summary>
        public float Brightness { get; private set; }

        /// <summary>How much of the sky is covered, from 0 to 1.</summary>
        public float CloudCover { get; private set; }

        /// <summary>How hard it rains where the player is, from 0 to 1.</summary>
        public float RainAmount { get; private set; }

        /// <summary>How hard it snows where the player is, from 0 to 1.</summary>
        public float SnowAmount { get; private set; }

        /// <summary>How thick the fog is where the player is, from 0 to 1.</summary>
        public float FogAmount { get; private set; }

        /// <summary>How much the void darkens the sky where the player is, from 0 to 1.</summary>
        public float Gloom { get; private set; }

        /// <summary>How much the trees of the dark forest shade the place where the player is, from 0 to 1.</summary>
        public float Shade { get; private set; }

        /// <summary>Whether it rains where the player is. Changes halfway through the fade.</summary>
        public bool IsRaining => RainAmount > 0.5f;

        /// <summary>Whether clouds hide the sun, with or without rain. Changes around halfway through the fade.</summary>
        public bool IsCloudy => CloudCover > 0.5f;

        /// <summary>Light that reaches the tiles from the sky.</summary>
        public Color Sunlight => Dim(dayNight.Sunlight);

        /// <summary>Tint of the clouds and the farthest scenery.</summary>
        public Color Haze => Dim(dayNight.Haze);

        public Color SkyTop => Dim(Gray(dayNight.SkyTop));
        public Color SkyHorizon => Dim(Gray(dayNight.SkyHorizon));

        /// <summary>Opacity of the stars, from 0 to 1.</summary>
        public float Stars => dayNight.Stars * SunOpacity;

        /// <summary>Opacity of the sun and the moon, from 0 to 1.</summary>
        public float SunOpacity => (1f - CloudCover) * MathHelper.Lerp(1f, VoidDaylight, Gloom);

        /// <summary>Starts another weather, which fades in.</summary>
        public void Set(Weather weather)
        {
            Current = Enum.IsDefined(weather) ? weather : Weather.Sunny;
            var (min, max) = Current switch
            {
                Weather.Sunny => (300, 600),
                Weather.Overcast => (120, 240),
                _ => (120, 300)
            };
            TimeLeft = random.Next(min, max);
        }

        /// <summary>Puts back the weather of a saved world, without a fade.</summary>
        /// <param name="timeLeft">See <see cref="TimeLeft"/>. When it is not above 0, a new one is picked.</param>
        public void Restore(Weather weather, float timeLeft)
        {
            Set(weather);
            if (float.IsFinite(timeLeft) && timeLeft > 0f) TimeLeft = timeLeft;
            biome = null;
            Fade(1f);
        }

        /// <param name="playerBiome">The biome the player is in, or null in caves, in the sky and so on, where the last one still counts.</param>
        public void Update(GameTime gameTime, Biome? playerBiome)
        {
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
            TimeLeft -= seconds;
            if (TimeLeft <= 0f) Set(PickNext());

            // Nothing to fade from the first time, right after loading
            bool isFirst = biome == null && playerBiome != null;
            biome = playerBiome ?? biome;
            Fade(isFirst ? 1f : seconds / FadeSeconds);
        }

        private Weather PickNext()
        {
            bool even = random.Next(2) == 0;
            return Current switch
            {
                Weather.Sunny => Weather.Overcast,
                Weather.Overcast => even ? PickRain() : Weather.Sunny,
                _ => even ? Weather.Overcast : Weather.Sunny
            };
        }

        private Weather PickRain() => random.Next(FoggyRainOdds) == 0 ? Weather.FoggyRain : Weather.Rainy;

        /// <param name="amount">Part of the way from sunny to rainy, or back, that is covered.</param>
        private void Fade(float amount)
        {
            var (brightness, cloudCover, rain) = Local switch
            {
                Weather.Sunny => (1f, 0f, 0f),
                Weather.Overcast => (OvercastBrightness, OvercastCloudCover, 0f),
                _ => (RainBrightness, 1f, 1f)
            };
            Brightness = MoveTowards(Brightness, brightness, amount * (1f - RainBrightness));
            CloudCover = MoveTowards(CloudCover, cloudCover, amount);
            Gloom = MoveTowards(Gloom, biome == Biome.Void ? 1f : 0f, amount);
            Shade = MoveTowards(Shade, biome == Biome.DarkForest ? 1f : 0f, amount);
            FogAmount = MoveTowards(FogAmount, Local == Weather.FoggyRain ? 1f : 0f, amount);
            bool isSnow = biome == Biome.TundraForest;
            RainAmount = MoveTowards(RainAmount, isSnow ? 0f : rain, amount);
            SnowAmount = MoveTowards(SnowAmount, isSnow ? rain : 0f, amount);
        }

        /// <summary>Darkens a colour of the day. Those of the night are dark enough already, and stay the same outside the void and the dark forest.</summary>
        private Color Dim(Color color)
        {
            // The stars come out as the daylight goes, and there are none while the sun is up
            float day = Brightness * MathHelper.Lerp(1f, VoidDaylight, Gloom), night = MathHelper.Lerp(1f, VoidMoonlight, Gloom);
            float brightness = MathHelper.Lerp(day, night, dayNight.Stars) * MathHelper.Lerp(1f, DarkForestLight, Shade);
            return new Color((int)(color.R * brightness), (int)(color.G * brightness), (int)(color.B * brightness), color.A);
        }

        /// <summary>Takes the colour out of the sky as the clouds cover it.</summary>
        private Color Gray(Color color)
        {
            float gray = color.R * 0.3f + color.G * 0.59f + color.B * 0.11f;
            return Color.Lerp(color, new Color((int)(gray * 0.94f), (int)gray, (int)Math.Min(255f, gray * 1.08f), color.A), CloudCover);
        }

        private static float MoveTowards(float value, float target, float step)
        {
            // Within reach, exactly the target
            return MathF.Abs(target - value) <= step ? target : value + MathF.Sign(target - value) * step;
        }
    }
}
