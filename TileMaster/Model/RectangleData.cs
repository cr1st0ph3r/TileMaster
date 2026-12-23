using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace TileMaster.Model
{
    public class RectangleData
    {
        public int TextureId { get; set; }
        public Rectangle Rectangle { get; set; }
        public List<Rectangle> AlternativeRectangles { get; set; }
        public bool HaveAlternativeData => AlternativeRectangles != null && AlternativeRectangles.Count > 0;

        /// <summary>
        /// The variant to draw at a map position. It depends only on the position, so a tile looks the same after its
        /// chunk is reloaded, and chunks can choose their textures on several threads at once.
        /// </summary>
        public Rectangle GetVariant(int x, int y)
        {
            if (!HaveAlternativeData) return Rectangle;

            uint hash = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663));
            // mix the bits, or neighbouring tiles would form visible patterns
            hash = unchecked((hash ^ (hash >> 16)) * 0x85ebca6b);
            hash = unchecked((hash ^ (hash >> 13)) * 0xc2b2ae35);
            hash ^= hash >> 16;
            return AlternativeRectangles[(int)(hash % (uint)AlternativeRectangles.Count)];
        }

        /// <summary>
        /// The texture of a slope. Slopes are drawn turned clockwise once per rotation, so a pattern with a direction
        /// needs one texture for each of them, in the alternatives. The others use the same one for all.
        /// </summary>
        public Rectangle GetSlope(int rotation) => HaveAlternativeData ? AlternativeRectangles[rotation] : Rectangle;
    }
}
