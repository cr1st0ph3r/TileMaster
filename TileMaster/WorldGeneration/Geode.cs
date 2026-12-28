using System;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration
{
    /// <summary>A hollow ellipse of quartz, sealed in the rock.</summary>
    /// <param name="RadiusX">To the outer side of the shell, like <paramref name="RadiusY"/>.</param>
    /// <param name="Block">The color of its quartz, one of <see cref="Colors"/>.</param>
    public sealed record Geode(int X, int Y, int RadiusX, int RadiusY, TileType Block)
    {
        /// <summary>The colors of quartz. The geodes of a world take turns, so that it has all of them.</summary>
        public static readonly TileType[] Colors = { TileType.Quartz, TileType.Amethyst, TileType.Citrine };

        /// <summary>Tiles of rock around the shell that no cave opens.</summary>
        public const int Rind = 6;

        /// <summary>How far from the shell the middle of a tunnel stays, so that it fits outside the rind.</summary>
        private const int TunnelDistance = Rind + 5;

        public static bool IsQuartz(int tileId) => Array.IndexOf(Colors, (TileType)tileId) >= 0;

        /// <summary>Whether a tile is inside the ellipse, or no further than some tiles from it.</summary>
        public bool Contains(float x, float y, float margin = 0)
        {
            float dx = (x - X) / (RadiusX + margin), dy = (y - Y) / (RadiusY + margin);
            return dx * dx + dy * dy < 1;
        }

        /// <summary>
        /// Takes a tunnel that runs into the geode around it, one tile at a time and by the shortest side. Does nothing outside.
        /// </summary>
        public void GoAround(ref float x, ref float y, float targetX, float targetY)
        {
            if (!Contains(x, y, TunnelDistance)) return;

            // Seen as a circle, where getting closer to the angle of the target always leads there
            float radiusX = RadiusX + TunnelDistance, radiusY = RadiusY + TunnelDistance;
            float angle = MathF.Atan2((y - Y) / radiusY, (x - X) / radiusX);
            float turn = MathF.IEEERemainder(MathF.Atan2((targetY - Y) / radiusY, (targetX - X) / radiusX) - angle, MathF.Tau);
            float step = 1f / Math.Max(radiusX, radiusY);
            angle += Math.Clamp(turn, -step, step);
            x = X + MathF.Cos(angle) * radiusX;
            y = Y + MathF.Sin(angle) * radiusY;
        }

        /// <summary>Moves a point out of the geode and its rind, if it is inside.</summary>
        public void PushOut(ref float x, ref float y) => GoAround(ref x, ref y, x, y);
    }
}
