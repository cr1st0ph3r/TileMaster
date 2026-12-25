using Microsoft.Xna.Framework;
using System;

namespace TileMaster.Helper
{
    /// <summary>
    /// Turns the time between frames, which can be anything, into steps that always take the same. The logic of the game only
    /// runs in these steps, so it does exactly the same at any framerate.
    /// </summary>
    public class FixedStepClock
    {
        public const int StepsPerSecond = 60;
        public static readonly TimeSpan Step = TimeSpan.FromSeconds(1.0 / StepsPerSecond);

        private TimeSpan _pending;
        private TimeSpan _total;

        /// <summary>
        /// How much of the next step has already passed, from 0 to 1. What moves is drawn this far between where it was before
        /// the last step and where it is now, so it looks smooth at framerates above the one of the steps.
        /// </summary>
        public float Alpha => (float)(_pending / Step);

        /// <param name="elapsed">The time since the last frame.</param>
        public void Add(TimeSpan elapsed) => _pending += elapsed;

        /// <summary>Call until it returns false, and run one step of the game each time it doesn't.</summary>
        public bool TryStep(out GameTime time)
        {
            time = null;
            if (_pending < Step) return false;

            _pending -= Step;
            _total += Step;
            time = new GameTime(_total, Step);
            return true;
        }

        public void Reset() => _pending = TimeSpan.Zero;
    }
}
