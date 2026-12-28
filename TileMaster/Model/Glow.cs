namespace TileMaster.Model
{
    /// <summary>How a glowstick shines after it is thrown. The color and strength are the light of the item. See <see cref="Entity.Glowstick"/>.</summary>
    public class Glow
    {
        /// <summary>Seconds from when it is thrown until it disappears.</summary>
        public float Seconds { get; set; }

        /// <summary>Whether it stays on the first surface it touches, instead of bouncing and falling.</summary>
        public bool Sticks { get; set; }
    }
}
