using System;

namespace TileMaster.Misc
{
    /// <summary>Large text over the game for a few seconds, for what the player should not miss. It fades in and out.</summary>
    public class Banner
    {
        public const float Duration = 6f;
        public const float FadeTime = 0.6f;

        private float _time;

        public string Title { get; }
        public string Subtitle { get; }
        public bool IsOver => _time >= Duration;

        /// <summary>From 0, when it can't be seen, to 1.</summary>
        public float Opacity => Math.Clamp(Math.Min(_time, Duration - _time) / FadeTime, 0f, 1f);

        public Banner(string title, string subtitle)
        {
            Title = title;
            Subtitle = subtitle;
        }

        public void Update(float seconds) => _time += seconds;
    }
}
