
using Microsoft.Xna.Framework;

namespace TileMaster.Misc
{
    public class Message
    {
        public int Id { get; set; }
        public string Text { get; set; }
        public Color Color { get; set; }
        /// <summary>How much longer the message stays on screen.</summary>
        public float SecondsLeft { get; set; }
    }
}
