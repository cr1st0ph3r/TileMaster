using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace TileMaster.WorldGeneration
{
    /// <summary>One of the huge caverns of the underworld: a wide box with round corners. All four sides are included.</summary>
    public sealed record UnderworldCavern(int Left, int Top, int Right, int Bottom)
    {
        /// <summary>The higher, the closer to a box. With 2 it would be an ellipse.</summary>
        private const float Squareness = 5;

        public float CenterX => (Left + Right) / 2f;
        public float CenterY => (Top + Bottom) / 2f;
        public int Width => Right - Left + 1;
        public Rectangle Bounds => new Rectangle(Left, Top, Width, Bottom - Top + 1);

        /// <summary>The middle of each hollow of its floor, and how deep it is. They are filled with lava.</summary>
        public List<(int X, int Depth)> Basins { get; } = new List<(int X, int Depth)>();

        /// <summary>Tiles from the middle to the ceiling, and to the floor, at a column, before they are made uneven. Negative outside of it.</summary>
        /// <param name="margin">Makes it this many tiles bigger to every side.</param>
        public float GetHalfHeight(float x, float margin = 0)
        {
            float across = Math.Abs(x - CenterX) / ((Right - Left) / 2f + margin);
            return across > 1 ? -1 : ((Bottom - Top) / 2f + margin) * MathF.Pow(1 - MathF.Pow(across, Squareness), 1 / Squareness);
        }

        /// <param name="margin">Tiles around it that also count, or that don't if it is negative.</param>
        public bool Contains(int x, int y, float margin = 0) => Math.Abs(y - CenterY) <= GetHalfHeight(x, margin);
    }
}
