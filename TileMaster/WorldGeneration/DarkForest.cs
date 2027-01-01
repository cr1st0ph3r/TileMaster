using System;

namespace TileMaster.WorldGeneration
{
    /// <summary>
    /// The dark forest: a shaft that goes straight down from the surface and then narrows to a tip. It is as wide as the columns
    /// between both, included, at the surface.
    /// </summary>
    /// <param name="Level">Row where the depth starts to count: the lowest one of the surface over it.</param>
    /// <param name="Depth">Rows from there to its tip.</param>
    public sealed record DarkForest(int Left, int Right, int Level, int Depth)
    {
        /// <summary>The part of the depth where the sides are still straight.</summary>
        private const float StraightPart = 0.5f;
        /// <summary>Below 1, the sides of the lower part bend inwards.</summary>
        private const float Bend = 0.85f;

        public float Center => (Left + Right) / 2f;

        /// <summary>Tiles from the middle to the edge at a row, before the edge is made uneven. Negative below the tip.</summary>
        public float GetHalfWidth(int y)
        {
            float down = Math.Max(0, y - Level) / (float)Depth;
            if (down > 1) return -1;
            float narrowing = Math.Max(0, down - StraightPart) / (1 - StraightPart);
            return (Right - Left) / 2f * (1 - MathF.Pow(narrowing, Bend));
        }

        /// <summary>Whether a row is in the lower part, where the sides close in.</summary>
        public bool IsNarrow(int y) => y > Level + Depth * StraightPart;

        /// <param name="margin">Tiles around it that also count, to the sides.</param>
        public bool Contains(int x, int y, int margin = 0) => GetHalfWidth(y) is >= 0 and float halfWidth && Math.Abs(x - Center) <= halfWidth + margin;
    }
}
