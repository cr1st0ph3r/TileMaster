using System;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration
{
    /// <summary>A hollow ellipse of quartz, sealed in the rock.</summary>
    /// <param name="RadiusX">To the outer side of the shell, like <paramref name="RadiusY"/>.</param>
    /// <param name="Block">The color of its quartz, one of <see cref="Colors"/>.</param>
    public sealed record Geode(int X, int Y, int RadiusX, int RadiusY, TileType Block) : Enclave(X, Y, RadiusX, RadiusY)
    {
        /// <summary>The colors of quartz. The geodes of a world take turns, so that it has all of them.</summary>
        public static readonly TileType[] Colors = { TileType.Quartz, TileType.Amethyst, TileType.Citrine };

        public static bool IsQuartz(int tileId) => Array.IndexOf(Colors, (TileType)tileId) >= 0;
    }
}
