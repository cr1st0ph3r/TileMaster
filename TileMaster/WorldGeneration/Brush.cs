using System;
using TileMaster.Util.Noise;

namespace TileMaster.WorldGeneration
{
    /// <summary>Shapes shared by the passes. They call <c>paint</c> for each tile, which may lie outside the map.</summary>
    public static class Brush
    {
        public static void Disc(float centerX, float centerY, float radius, Action<int, int> paint)
        {
            for (int x = (int)Math.Floor(centerX - radius); x <= (int)Math.Ceiling(centerX + radius); x++)
            {
                for (int y = (int)Math.Floor(centerY - radius); y <= (int)Math.Ceiling(centerY + radius); y++)
                {
                    float dx = x - centerX, dy = y - centerY;
                    if (dx * dx + dy * dy <= radius * radius) paint(x, y);
                }
            }
        }

        /// <summary>An ellipse with an uneven edge.</summary>
        /// <param name="roughness">How far the edge strays, as a fraction of the radius.</param>
        /// <param name="floor">Height of the lower half as a fraction of <paramref name="radiusY"/>; less than 1 gives a flatter floor.</param>
        public static void Blob(float centerX, float centerY, float radiusX, float radiusY, float roughness, int seed, Action<int, int> paint, float floor = 1f)
        {
            float reach = 1 + roughness;
            for (int x = (int)(centerX - radiusX * reach); x <= (int)(centerX + radiusX * reach) + 1; x++)
            {
                for (int y = (int)(centerY - radiusY * reach); y <= (int)(centerY + radiusY * reach) + 1; y++)
                {
                    float dx = (x - centerX) / radiusX;
                    float dy = (y - centerY) / (y > centerY ? radiusY * floor : radiusY);
                    float edge = 1 + Noise.PerlinNoise2D(x * 0.12f, y * 0.12f, seed, 3) * 2 * roughness;
                    if (edge > 0 && dx * dx + dy * dy <= edge * edge) paint(x, y);
                }
            }
        }

        /// <summary>
        /// Winds from one point to another with a changing thickness. Always arrives: it never turns
        /// more than <see cref="MaxDetour"/> away from the target, and less the closer it gets.
        /// It also stays inside the border of the map, where a stretch that can't be carved would cut it in two.
        /// </summary>
        /// <param name="aroundEnclaves">Whether it goes around the geodes and dungeons in its way, and ends next to the one its target is in.</param>
        public static void Tunnel(WorldGenContext context, float x, float y, float targetX, float targetY, float minRadius, float maxRadius, int seed, Action<int, int> paint, bool aroundEnclaves = true)
        {
            const int Margin = WorldGenContext.Border + 2;
            targetX = Math.Clamp(targetX, Margin, context.Width - 1 - Margin);
            targetY = Math.Clamp(targetY, 0, context.Height - 1 - Margin);
            if (aroundEnclaves)
            {
                foreach (var enclave in context.Enclaves)
                {
                    enclave.PushOut(ref x, ref y);
                    enclave.PushOut(ref targetX, ref targetY);
                }
            }

            for (int step = 0; ; step++)
            {
                float thickness = Math.Clamp(Noise.PerlinNoise2D(step * 0.07f, 0.5f, seed, 2) + 0.5f, 0f, 1f);
                Disc(x, y, minRadius + (maxRadius - minRadius) * thickness, paint);

                float dx = targetX - x, dy = targetY - y;
                float distance = MathF.Sqrt(dx * dx + dy * dy);
                if (distance <= 1) return;

                float detour = Math.Clamp(Noise.PerlinNoise2D(step * 0.035f, 7.5f, seed, 3) * 3.5f, -MaxDetour, MaxDetour);
                float angle = MathF.Atan2(dy, dx) + detour * Math.Min(1, distance / 25);
                x += MathF.Cos(angle);
                y += MathF.Sin(angle);
                if (aroundEnclaves)
                {
                    foreach (var enclave in context.Enclaves) enclave.GoAround(ref x, ref y, targetX, targetY);
                }

                // the target is inside as well, so this never moves away from it
                x = Math.Clamp(x, Margin, context.Width - 1 - Margin);
                y = Math.Clamp(y, 0, context.Height - 1 - Margin);
            }
        }

        private const float MaxDetour = 1.2f;
    }
}
