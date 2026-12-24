using System;

namespace TileMaster.WorldGeneration
{
    /// <summary>The tundra forest: a cone that points down, as wide as the columns between both, included, at the surface.</summary>
    /// <param name="Level">Row where it starts to get narrower: the lowest one of the surface over it.</param>
    /// <param name="Depth">Rows from there to its tip.</param>
    public sealed record Tundra(int Left, int Right, int Level, int Depth)
    {
        public int Center => (Left + Right) / 2;

        /// <summary>Tiles from the middle to the edge at a row, before the edge is made uneven. Negative below the tip.</summary>
        public float GetHalfWidth(int y) => (Right - Left) / 2f * (1 - Math.Max(0, y - Level) / (float)Depth);
    }
}
