using Microsoft.Xna.Framework;
using System;

namespace TileMaster.Model
{
    /// <summary>Makes the ores around a tile give off a faint light, also those inside the rock.</summary>
    /// <param name="X">Column of the tile in the middle.</param>
    /// <param name="Y">Row of the tile in the middle.</param>
    /// <param name="Radius">How far it reaches, in tiles.</param>
    public readonly record struct OreGlow(int X, int Y, int Radius)
    {
        /// <summary>The light of the ores that are near. Enough to see them, but not to find the way.</summary>
        public static readonly Vector3 Light = new Vector3(0.45f, 0.41f, 0.3f);

        /// <summary>The light gets weaker over this many tiles at the edge, so that ores don't light up all of a sudden.</summary>
        private const float FadeTiles = 5f;

        /// <summary>The light of an ore on a tile, zero out of reach.</summary>
        public Vector3 GetLight(int x, int y)
        {
            float distance = MathF.Sqrt((x - X) * (x - X) + (y - Y) * (y - Y));
            return Light * MathHelper.Clamp((Radius - distance) / FadeTiles, 0f, 1f);
        }
    }
}
