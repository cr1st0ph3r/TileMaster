using System;

namespace TileMaster.WorldGeneration
{
    /// <summary>An ellipse sealed in the rock, which no cave opens. The tunnels go around it.</summary>
    public abstract record Enclave(int X, int Y, int RadiusX, int RadiusY)
    {
        /// <summary>Tiles of rock around it that no cave opens.</summary>
        public const int Rind = 6;

        /// <summary>How far from it the middle of a tunnel stays, so that it fits outside the rind.</summary>
        private const int TunnelDistance = Rind + 5;

        /// <summary>
        /// The least distance between two of them. A tunnel that goes around one must not get into the other, or it would never arrive.
        /// </summary>
        public const int Spacing = 30;

        /// <summary>Whether a tile is inside the ellipse, or no further than some tiles from it.</summary>
        public bool Contains(float x, float y, float margin = 0)
        {
            float dx = (x - X) / (RadiusX + margin), dy = (y - Y) / (RadiusY + margin);
            return dx * dx + dy * dy < 1;
        }

        /// <summary>
        /// Takes a tunnel that runs into the ellipse around it, one tile at a time and by the shortest side. Does nothing outside.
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

        /// <summary>Moves a point out of the ellipse and its rind, if it is inside.</summary>
        public void PushOut(ref float x, ref float y) => GoAround(ref x, ref y, x, y);

        /// <summary>Whether the box around another ellipse is closer than some tiles to the box around this one.</summary>
        public bool IsClose(int x, int y, int radiusX, int radiusY, int gap) =>
            Math.Abs(x - X) < radiusX + RadiusX + gap && Math.Abs(y - Y) < radiusY + RadiusY + gap;
    }
}
