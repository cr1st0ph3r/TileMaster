using System;

namespace TileMaster.WorldGeneration
{
    /// <summary>The void: a shaft with a round bottom, as wide as the columns between both, included, at the surface.</summary>
    /// <param name="Level">Row where the depth starts to count: the lowest one of the surface over it.</param>
    /// <param name="Depth">Rows from there to its bottom.</param>
    public sealed record VoidLand(int Left, int Right, int Level, int Depth)
    {
        /// <summary>The higher, the straighter the sides and the flatter the bottom. With 2 it would be half an ellipse.</summary>
        private const float Squareness = 5;

        public float Center => (Left + Right) / 2f;

        /// <summary>Tiles from the middle to the edge at a row, before the edge is made uneven. Negative below the bottom.</summary>
        public float GetHalfWidth(int y)
        {
            float down = Math.Max(0, y - Level) / (float)Depth;
            return down > 1 ? -1 : (Right - Left) / 2f * MathF.Pow(1 - MathF.Pow(down, Squareness), 1 / Squareness);
        }

        public bool Contains(int x, int y) => Math.Abs(x - Center) <= GetHalfWidth(y);
    }
}
