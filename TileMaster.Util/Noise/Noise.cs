namespace TileMaster.Util.Noise
{

    public class Noise
    {
        public static int[,] RandomWalkTopSmoothed(int[,] map, float seed, int minSectionWidth, int maxSectionWidth, int groundLevel)
        {
            // Seed our random
            System.Random rand = new System.Random(seed.GetHashCode());

            // Determine the start position
            int lastHeight = Math.Clamp(groundLevel - 1, 0, map.GetLength(1) - 1);

            // Used to determine which direction to go
            int nextMove = 0;
            // Used to keep track of the current section's width
            int sectionWidth = 0;

            int width = map.GetLength(0);
            int height = map.GetLength(1);

            // Work through the array width (x axis)
            for (int x = 0; x < width; x++)
            {
                var sectionWidthRef = rand.Next(minSectionWidth, maxSectionWidth);
                // Determine the next move
                nextMove = rand.Next(2);

                // Only change the height if we have used the current height more than the minimum required section width
                if (nextMove == 0 && lastHeight > 0 && sectionWidth > sectionWidthRef)
                {
                    lastHeight = Math.Max(0, lastHeight - 1);
                    sectionWidth = 0;
                }
                else if (nextMove == 1 && lastHeight < height - 1 && sectionWidth > sectionWidthRef)
                {
                    lastHeight = Math.Min(height - 1, lastHeight + 1);
                    sectionWidth = 0;
                }
                // Increment the section width
                sectionWidth++;

                // Work our way from the height down to 0 and mark as "empty" (0)
                for (int y = lastHeight; y >= 0; y--)
                {
                    map[x, y] = 0;
                }
            }

            // Return the modified map
            return map;
        }

        #region Noise Generation

        /// <param name="seed">Shifts the noise by whole steps. An integer on purpose: a large seed added to a float
        /// position would round away its fraction and turn smooth noise into steps.</param>
        public static float PerlinNoise1D(float x, int seed, int octaves, float persistence = 0.5f, float lacunarity = 2.0f)
        {
            float total = 0;
            float frequency = 1;
            float amplitude = 1;
            float maxValue = 0;  // Used for normalizing result to 0.0 - 1.0

            for (int i = 0; i < octaves; i++)
            {
                total += InterpolatedNoise(x * frequency, seed) * amplitude;
                
                maxValue += amplitude;
                
                amplitude *= persistence;
                frequency *= lacunarity;
            }

            return total / maxValue;
        }

        private static float InterpolatedNoise(float x, int seed)
        {
            int intX = (int)Math.Floor(x);
            float fracX = x - intX;

            float v1 = SmoothNoise(intX + seed);
            float v2 = SmoothNoise(intX + seed + 1);

            return Interpolate(v1, v2, fracX);
        }

        private static float SmoothNoise(int x)
        {
            return Noise1D(x) / 2.0f + Noise1D(x - 1) / 4.0f + Noise1D(x + 1) / 4.0f;
        }

        private static float Noise1D(int x)
        {
            x = (x << 13) ^ x;
            return (1.0f - ((x * (x * x * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824.0f);
        }

        private static float Interpolate(float a, float b, float x)
        {
            float ft = x * 3.1415927f;
            float f = (1 - (float)Math.Cos(ft)) * 0.5f;
            return a * (1 - f) + b * f;
        }

        /// <summary>Smooth noise that rarely passes +-0.6, with an average of 0.</summary>
        public static float PerlinNoise2D(float x, float y, int seed, int octaves, float persistence = 0.5f, float lacunarity = 2.0f)
        {
            float total = 0, amplitude = 1, maxValue = 0;
            for (int i = 0; i < octaves; i++)
            {
                total += GradientNoise2D(x, y, unchecked(seed + i * 1013)) * amplitude;
                maxValue += amplitude;
                amplitude *= persistence;
                x *= lacunarity;
                y *= lacunarity;
            }
            return total / maxValue;
        }

        private static float GradientNoise2D(float x, float y, int seed)
        {
            int cellX = (int)MathF.Floor(x), cellY = (int)MathF.Floor(y);
            float fx = x - cellX, fy = y - cellY;
            float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10);
            float v = fy * fy * fy * (fy * (fy * 6 - 15) + 10);

            float top = float.Lerp(Gradient(cellX, cellY, fx, fy, seed), Gradient(cellX + 1, cellY, fx - 1, fy, seed), u);
            float bottom = float.Lerp(Gradient(cellX, cellY + 1, fx, fy - 1, seed), Gradient(cellX + 1, cellY + 1, fx - 1, fy - 1, seed), u);
            return float.Lerp(top, bottom, v);
        }

        /// <summary>Slope of the noise at a grid point, in one of 8 directions, times the distance to it.</summary>
        private static float Gradient(int cellX, int cellY, float dx, float dy, int seed)
        {
            unchecked
            {
                uint hash = (uint)seed * 374761393u + (uint)cellX * 668265263u + (uint)cellY * 2246822519u;
                hash = (hash ^ (hash >> 15)) * 2654435761u;
                hash = (hash ^ (hash >> 13)) * 3266489917u;
                hash ^= hash >> 16;
                const float Diagonal = 0.70710678f;
                return (hash & 7) switch
                {
                    0 => dx,
                    1 => -dx,
                    2 => dy,
                    3 => -dy,
                    4 => (dx + dy) * Diagonal,
                    5 => (dx - dy) * Diagonal,
                    6 => (dy - dx) * Diagonal,
                    _ => -(dx + dy) * Diagonal
                };
            }
        }

        #endregion
    }
}
