using System;
using Microsoft.Xna.Framework;

namespace TileMaster.Misc
{
    /// <summary>The moon of the nightmares: twice as large as the usual one, with a face that looks down at the player. Drawn by <see cref="SkyRenderer"/>.</summary>
    public static class NightmareMoon
    {
        /// <summary>Width and height, in pixels of the texture.</summary>
        public const int Size = 48;

        private const float Center = (Size - 1) / 2f;

        /// <summary>The stone, from the side in the light to the one in the shade.</summary>
        private static readonly Color[] Stone = { new Color(206, 212, 230), new Color(158, 162, 194), new Color(108, 106, 146), new Color(66, 60, 98), new Color(38, 32, 62) };
        private static readonly Color Dark = new Color(20, 10, 26);
        private static readonly Color Throat = new Color(96, 16, 26);
        private static readonly Color Tooth = new Color(232, 220, 184);
        private static readonly Color Eye = new Color(255, 70, 24);
        private static readonly Color Pupil = new Color(255, 232, 140);

        public static Color GetPixel(int x, int y)
        {
            if (Distance(x, y, Center, Center) > Center - 0.3f) return Color.Transparent;

            // Both halves of the face are the same: how far from its middle
            float side = Math.Abs(x - Center);
            return GetEye(side, y) ?? GetMouth(x, y, side) ?? GetStone(x, y, side);
        }

        /// <summary>Under a brow that comes down to the nose, or null beside it.</summary>
        private static Color? GetEye(float side, int y)
        {
            float brow = GetBrow(side);
            float dx = (side - 9f) / 6.5f, dy = (y - 20f) / 5.5f;
            if (y < brow || dx * dx + dy * dy > 1f) return null;

            float distance = Distance(side, y, 8.5f, 21f);
            return distance <= 1.2f ? Pupil : distance <= 2.7f ? Eye : Dark;
        }

        private static float GetBrow(float side) => 20.5f - side * 0.45f;

        /// <summary>A wide grin with pointed teeth, or null beside it.</summary>
        private static Color? GetMouth(int x, int y, float side)
        {
            float bend = side / 15f;
            if (bend > 1f) return null;

            bend *= bend;
            float top = 31.5f - 4f * bend, bottom = 41f - 12f * bend;
            if (y < top || y > bottom) return null;
            if (y < top + 1f || y > bottom - 1f) return Dark;

            // Pointed down and up, in turns
            float upper = 4f - Math.Abs(x % 6 - 2.5f) * 1.4f, lower = 3.5f - Math.Abs((x + 3) % 6 - 2.5f) * 1.4f;
            return y - top - 1f < upper || bottom - 1f - y < lower ? Tooth : Throat;
        }

        private static Color GetStone(int x, int y, float side)
        {
            // Nostrils
            if (y is >= 26 and <= 28 && Math.Abs(side - (y - 25) * 0.9f) < 0.8f) return Dark;

            float shade = Distance(x, y, 13f, 13f) / 9f;
            // The ridges over the eyes catch the light, and below the cheeks it gets darker
            float overBrow = GetBrow(side) - y;
            if (side is > 1.5f and < 16f && overBrow is > 0f and <= 2.2f) shade -= 1.2f;
            if (side is > 11f and < 17f && y is > 26 and < 32) shade += 0.9f;
            if (IsInCrater(x, y)) shade += 1f;
            return Stone[Math.Clamp((int)shade, 0, Stone.Length - 1)];
        }

        private static bool IsInCrater(int x, int y) =>
            Distance(x, y, 15, 6) <= 2.6f || Distance(x, y, 25, 5) <= 1.8f || Distance(x, y, 5, 22) <= 2.2f
            || Distance(x, y, 7, 31) <= 1.7f || Distance(x, y, 33, 8) <= 2.8f || Distance(x, y, 42, 27) <= 2f;

        private static float Distance(float x, float y, float centerX, float centerY) =>
            MathF.Sqrt((x - centerX) * (x - centerX) + (y - centerY) * (y - centerY));
    }
}
