using System;

namespace TileMaster.Manager
{
    /// <summary>The moment after the player dies, in which the world stands still before they appear again.</summary>
    public class DeathPause
    {
        /// <summary>Seconds from dying to appearing again.</summary>
        public const float Seconds = 3f;

        private float _secondsLeft;

        /// <summary>Whether the player is dead, and the world waits.</summary>
        public bool IsActive => _secondsLeft > 0f;

        /// <summary>The experience that this death took, to tell the player.</summary>
        public int LostExperience { get; private set; }

        /// <param name="lostExperience">See <see cref="Entity.Player.LoseExperience"/>.</param>
        public void Start(int lostExperience)
        {
            _secondsLeft = Seconds;
            LostExperience = lostExperience;
        }

        /// <summary>Call every frame.</summary>
        /// <returns>True once, when it is time for the player to appear again.</returns>
        public bool Update(float seconds)
        {
            if (!IsActive) return false;
            _secondsLeft = Math.Max(0f, _secondsLeft - seconds);
            return !IsActive;
        }

        public void End() => _secondsLeft = 0f;
    }
}
