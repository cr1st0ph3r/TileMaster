# Generates the low-res pixel art behind the caverns, the underground and the underworld. It tiles in both directions.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateCaveBackgrounds.ps1
# The images are drawn at 2x by BackgroundManager. Tweak the palettes, seeds and sizes in Generate() below.
param(
    [string]$OutDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Layers')
)

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public static class CaveArt
{
    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static double Dither(int x, int y) { return (Bayer[(y & 3) * 4 + (x & 3)] + 0.5) / 16.0; }
    static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
    static Color[] P(params int[] rgb) { return Array.ConvertAll(rgb, new Converter<int, Color>(C)); }
    static int Mod(int a, int m) { return ((a % m) + m) % m; }

    // Everything is written through here, so shapes crossing an edge continue on the opposite one
    static void Put(Bitmap b, int x, int y, Color c) { b.SetPixel(Mod(x, b.Width), Mod(y, b.Height), c); }

    // Picks a shade from a palette; t goes from 0 (first) to 1 (last), dithering between neighbours
    static Color Shade(Color[] p, double t, int x, int y)
    {
        double v = Math.Max(0, Math.Min(1, t)) * (p.Length - 1);
        int i = (int)v;
        double f = ((v - i) - 0.5) * 2.5 + 0.5;
        if (i < p.Length - 1 && f > Dither(x, y)) i++;
        return p[i];
    }

    // Smooth noise from 0 to 1 that repeats in both directions
    class Noise
    {
        readonly double[,] v; readonly int w, h, cx, cy;
        public Noise(Random r, int w, int h, int cell)
        {
            this.w = w; this.h = h; cx = Math.Max(2, w / cell); cy = Math.Max(2, h / cell);
            v = new double[cx, cy];
            for (int x = 0; x < cx; x++) for (int y = 0; y < cy; y++) v[x, y] = r.NextDouble();
        }
        public double At(double x, double y)
        {
            double px = x * cx / w, py = y * cy / h;
            int ix = (int)Math.Floor(px), iy = (int)Math.Floor(py);
            double fx = px - ix, fy = py - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int x0 = Mod(ix, cx), x1 = Mod(ix + 1, cx), y0 = Mod(iy, cy), y1 = Mod(iy + 1, cy);
            return (v[x0, y0] * (1 - fx) + v[x1, y0] * fx) * (1 - fy) + (v[x0, y1] * (1 - fx) + v[x1, y1] * fx) * fy;
        }
    }

    // Boulders packed together, with light from the top left. Returns a shade from 0 (lit) to 1 (dark) for each pixel
    static double[,] Boulders(Random r, int w, int h, int cell, double seam)
    {
        int cx = w / cell, cy = h / cell;
        double[,] px = new double[cx, cy], py = new double[cx, cy], tone = new double[cx, cy], result = new double[w, h];
        for (int i = 0; i < cx; i++) for (int j = 0; j < cy; j++)
        {
            px[i, j] = (i + r.NextDouble()) * w / cx; py[i, j] = (j + r.NextDouble()) * h / cy; tone[i, j] = r.NextDouble();
        }
        Noise wob = new Noise(r, w, h, 9);
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
        {
            double sx = x + (wob.At(x, y) - 0.5) * 9, sy = y + (wob.At(x + 37, y + 71) - 0.5) * 9;
            double d1 = 1e9, d2 = 1e9, ox = 0, oy = 0, t = 0;
            int gi = x * cx / w, gj = y * cy / h;
            for (int i = gi - 2; i <= gi + 2; i++) for (int j = gj - 2; j <= gj + 2; j++)
            {
                int mi = Mod(i, cx), mj = Mod(j, cy);
                double dx = sx - (px[mi, mj] + (i - mi) / cx * w), dy = (sy - (py[mi, mj] + (j - mj) / cy * h)) * 1.35;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d < d1) { d2 = d1; d1 = d; ox = dx; oy = dy; t = tone[mi, mj]; } else if (d < d2) d2 = d;
            }
            double shade = 0.42 + (t - 0.5) * 0.4 + (ox * 0.4 + oy * 0.8) / cell * 0.65;
            if (d2 - d1 < seam) shade = 1;
            result[x, y] = Math.Max(0, Math.Min(1, shade));
        }
        return result;
    }

    static Bitmap Wall(int seed, int w, int h, int cell, Color[] p)
    {
        Random r = new Random(seed);
        double[,] rock = Boulders(r, w, h, cell, 1.3);
        Noise wide = new Noise(r, w, h, 80);
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
            b.SetPixel(x, y, Shade(p, rock[x, y] * 0.65 + wide.At(x, y) * 0.6 - 0.12, x, y));
        return b;
    }

    // Rock with openings through it, as [x, y] = is rock. Openings are wider than high, with a flatter floor
    static bool[,] Openings(Random r, int w, int h, int cols, int rows, double sizeX, double sizeY)
    {
        double[,] f = new double[w, h];
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) f[x, y] = 9;
        for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++)
        {
            double cx = (i + (j % 2) * 0.5 + 0.2 + r.NextDouble() * 0.6) * w / cols, cy = (j + 0.25 + r.NextDouble() * 0.5) * h / rows;
            double rx = sizeX * (0.7 + r.NextDouble() * 0.6), up = sizeY * (0.75 + r.NextDouble() * 0.5), down = up * 0.62;
            for (int dx = -w / 2; dx < w / 2; dx++) for (int dy = -h / 2; dy < h / 2; dy++)
            {
                double ey = dy / (dy < 0 ? up : down), d = dx * dx / (rx * rx) + ey * ey;
                int x = Mod((int)cx + dx, w), y = Mod((int)cy + dy, h);
                if (d < f[x, y]) f[x, y] = d;
            }
        }
        Noise wide = new Noise(r, w, h, 26), rough = new Noise(r, w, h, 8), fine = new Noise(r, w, h, 3);
        bool[,] rock = new bool[w, h];
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
            rock[x, y] = f[x, y] + (wide.At(x, y) - 0.5) * 0.9 + (rough.At(x, y) - 0.5) * 0.4 + (fine.At(x, y) - 0.5) * 0.12 > 1;
        DropFloating(rock, 900);
        return rock;
    }

    // Removes the pieces of rock that hang in the air, those with fewer pixels than this
    static void DropFloating(bool[,] rock, int minPixels)
    {
        int w = rock.GetLength(0), h = rock.GetLength(1);
        bool[,] seen = new bool[w, h];
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
        {
            if (!rock[x, y] || seen[x, y]) continue;
            System.Collections.Generic.List<Point> piece = new System.Collections.Generic.List<Point>();
            piece.Add(new Point(x, y)); seen[x, y] = true;
            for (int i = 0; i < piece.Count; i++) for (int side = 0; side < 4; side++)
            {
                int nx = Mod(piece[i].X + (side == 0 ? 1 : side == 1 ? -1 : 0), w), ny = Mod(piece[i].Y + (side == 2 ? 1 : side == 3 ? -1 : 0), h);
                if (!rock[nx, ny] || seen[nx, ny]) continue;
                seen[nx, ny] = true; piece.Add(new Point(nx, ny));
            }
            if (piece.Count < minPixels) foreach (Point p in piece) rock[p.X, p.Y] = false;
        }
    }

    // Open pixels from here on, going up (step -1) or down (1), until the rock
    static int Gap(bool[,] rock, int x, int y, int step)
    {
        int h = rock.GetLength(1), n = 0;
        x = Mod(x, rock.GetLength(0));
        while (n < h && !rock[x, Mod(y + n * step, h)]) n++;
        return n;
    }

    // Stalactites (step 1) or stalagmites (step -1), made part of the rock
    static void Spikes(Random r, bool[,] rock, int step, double chance, int minLength, int maxLength)
    {
        int w = rock.GetLength(0), h = rock.GetLength(1);
        // They only grow from the rock that was there, not from each other
        bool[,] bare = (bool[,])rock.Clone();
        for (int x = 0; x < w; x += r.Next(3, 9)) for (int y = 0; y < h; y++)
        {
            if (!bare[x, y] || bare[x, Mod(y + step, h)] || r.NextDouble() > chance) continue;
            int gap = Gap(bare, x, y + step, step);
            // most are short
            int length = Math.Min(minLength + (int)((maxLength - minLength) * Math.Pow(r.NextDouble(), 1.7)), gap * 2 / 5);
            if (length < 4) continue;
            double half = 1 + length * (step > 0 ? 0.11 : 0.15), lean = (r.NextDouble() - 0.5) * 0.1;
            for (int i = -4; i < length; i++)
            {
                double k = half * Math.Pow(1 - Math.Max(0, i) / (double)length, 0.8);
                if (i < 2) k += (2 - i) * 0.6; // wider where it meets the rock
                for (int dx = (int)-k; dx <= (int)k; dx++) rock[Mod(x + dx + (int)(i * lean), w), Mod(y + step * (i + 1), h)] = true;
            }
        }
    }

    // p runs from lit to dark, and the last one is also the body of the rock
    static Bitmap Paint(Random r, bool[,] rock, int cell, Color[] p, Color crest)
    {
        int w = rock.GetLength(0), h = rock.GetLength(1);
        double[,] stones = Boulders(r, w, h, cell, 1.1);
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        const int Reach = 34;
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
        {
            if (!rock[x, y]) continue;
            int up = 0, down = 0, left = 0, right = 0;
            while (up < Reach && rock[x, Mod(y - up, h)]) up++;
            while (down < Reach && rock[x, Mod(y + down, h)]) down++;
            while (left < 8 && rock[Mod(x - left, w), y]) left++;
            while (right < 8 && rock[Mod(x + right, w), y]) right++;
            // the light falls on the floors and dies away inside of the rock
            double t = 0.35 + 0.65 * up / Reach + (stones[x, y] - 0.5) * 0.55;
            if (left < 3) t -= 0.35;
            if (right < 3) t += 0.3;
            if (down < 6) t += 0.35;
            b.SetPixel(x, y, up <= 1 || (up == 2 && left < 8 && right >= 3) ? crest : Shade(p, t, x, y));
        }
        return b;
    }

    delegate void Drawer(int x, int y);

    // Calls draw with the open pixel next to the rock, on random floors (step -1) or ceilings (step 1) with room for it
    static void Scatter(Random r, bool[,] rock, int step, int minGap, int count, Drawer draw)
    {
        int w = rock.GetLength(0), h = rock.GetLength(1);
        for (int tries = 0; count > 0 && tries < 200000; tries++)
        {
            int x = r.Next(w), y = r.Next(h);
            if (!rock[x, y] || rock[x, Mod(y + step, h)] || Gap(rock, x, y + step, step) < minGap) continue;
            draw(x, y + step);
            count--;
        }
    }

    static void Root(Bitmap b, Random r, int x, int y, int length, Color c)
    {
        double px = x;
        for (int i = -2; i < length; i++)
        {
            Put(b, (int)px, y + i, c);
            if (i < length / 3) Put(b, (int)px + 1, y + i, c);
            if (r.Next(3) == 0) px += r.Next(3) - 1;
            if (i > 3 && r.Next(7) == 0) { int s = r.Next(2) * 2 - 1; Put(b, (int)px + s, y + i, c); Put(b, (int)px + 2 * s, y + i + 1, c); }
        }
    }

    // cap runs from lit to dark
    static void Mushroom(Bitmap b, int x, int y, int size, Color[] cap, Color stem)
    {
        int tall = size + 1;
        for (int i = -1; i < tall; i++) { Put(b, x, y - i, stem); if (size > 4) Put(b, x + 1, y - i, stem); }
        for (int j = 0; j <= size / 2 + 1; j++)
        {
            int half = (int)Math.Round(size * Math.Sqrt(1 - Math.Pow(j / (size / 2.0 + 1.5), 2)));
            for (int i = -half; i <= half; i++) Put(b, x + i, y - tall - j, cap[j == 0 ? 2 : (i < half / 3 && j > size / 4 ? 0 : 1)]);
        }
    }

    // A cluster of crystals. p: edge, lit face, dark face
    static void Crystals(Bitmap b, Random r, int x, int y, int size, Color[] p)
    {
        int n = r.Next(3, 6);
        for (int k = 0; k < n; k++)
        {
            double side = n == 1 ? 0 : k / (n - 1.0) * 2 - 1;
            int length = (int)(size * (1.05 - Math.Abs(side) * 0.5) * (0.8 + r.NextDouble() * 0.3)), half = Math.Max(1, length / 7);
            for (int i = -3; i < length; i++)
            {
                int left = length - i, k2 = Math.Min(half, left / 2);
                int cx = x + (int)(side * (half + 1) + side * i * 0.55);
                for (int d = -k2; d <= k2; d++) Put(b, cx + d, y - i, p[d == -k2 ? 0 : d <= 0 ? 1 : 2]);
            }
        }
    }

    // Lava that falls from a ceiling into a pool. p: hottest to coolest
    static void LavaFall(Bitmap b, Random r, bool[,] rock, int x, int y, int half, Color[] p)
    {
        int w = b.Width, h = b.Height, bottom = 0;
        for (int d = -half; d <= half; d++)
        {
            int top = y; while (!rock[Mod(x + d, w), Mod(top - 1, h)] && y - top < 12) top--;
            int n = Gap(rock, x + d, y, 1);
            if (d == 0) bottom = y + n;
            int offset = r.Next(20);
            for (int yy = top - 1; yy < y + n + 1; yy++)
            {
                int c = Math.Abs(d) == half ? 2 : ((yy + offset) % 20 < 11 ? 0 : 1);
                Put(b, x + d, yy, p[c]);
            }
        }
        // The pool is as high as the rock around holds it, and there is none where it would spill
        int left = 0, right = 0, level = 0;
        for (int up = 1; up <= 5; up++)
        {
            int l = PoolReach(rock, x, bottom - up, -1), t = PoolReach(rock, x, bottom - up, 1);
            if (l < 0 || t < 0) break;
            level = up; left = l; right = t;
        }
        for (int d = -left; level > 0 && d <= right; d++)
        {
            int n = Gap(rock, x + d, bottom - level, 1);
            for (int i = 0; i < n; i++)
                Put(b, x + d, bottom - level + i, i == 0 ? p[0] : Shade(p, 0.35 + i / 12.0, x + d + w, Mod(bottom - level + i, h)));
        }
    }

    // How far a pool with its surface at y goes to a side until the rock, or -1 if it is too deep or too wide
    static int PoolReach(bool[,] rock, int x, int y, int side)
    {
        int w = rock.GetLength(0), h = rock.GetLength(1);
        for (int d = 0; d < 90; d++)
        {
            if (rock[Mod(x + side * d, w), Mod(y, h)]) return d - 1;
            if (Gap(rock, x + side * d, y, 1) > 14) return -1;
        }
        return -1;
    }

    static void Save(Bitmap b, string root, string place, string name)
    {
        string dir = Path.Combine(root, place);
        Directory.CreateDirectory(dir);
        b.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
        b.Dispose();
    }

    const int BackW = 320, BackH = 256, MiddleW = 560, MiddleH = 304, FrontW = 640, FrontH = 320;

    static bool[,] MiddleRock(Random r)
    {
        bool[,] rock = Openings(r, MiddleW, MiddleH, 4, 2, 66, 58);
        Spikes(r, rock, 1, 0.55, 5, 34);
        Spikes(r, rock, -1, 0.3, 4, 22);
        return rock;
    }

    static bool[,] FrontRock(Random r)
    {
        bool[,] rock = Openings(r, FrontW, FrontH, 3, 2, 116, 82);
        Spikes(r, rock, 1, 0.5, 8, 52);
        Spikes(r, rock, -1, 0.3, 6, 34);
        return rock;
    }

    // As on the surface, the farthest is the lightest. All are darker than the blocks, so these stand out
    public static void Generate(string root)
    {
        // Caverns: brown rock with roots and mushrooms
        Random r = new Random(14);
        Save(Wall(3, BackW, BackH, 26, P(0x6B5B4F, 0x625348, 0x584A41, 0x4E413A)), root, "Caverns", "Back");
        bool[,] rock = MiddleRock(r);
        Bitmap b = Paint(r, rock, 22, P(0x54463C, 0x493C35, 0x3F332E, 0x372C28), C(0x75624F));
        Scatter(r, rock, 1, 30, 26, delegate(int x, int y) { Root(b, r, x, y, r.Next(8, 24), C(0x54463C)); });
        Scatter(r, rock, -1, 24, 16, delegate(int x, int y) { Mushroom(b, x, y, r.Next(2, 5), P(0xA07A5A, 0x86634B, 0x5E463A), C(0x8A7762)); });
        Save(b, root, "Caverns", "Middle");
        rock = FrontRock(r);
        b = Paint(r, rock, 28, P(0x372D28, 0x2E2522, 0x261E1C, 0x201919), C(0x524338));
        Scatter(r, rock, 1, 40, 26, delegate(int x, int y) { Root(b, r, x, y, r.Next(14, 40), C(0x372D28)); });
        Scatter(r, rock, -1, 30, 12, delegate(int x, int y) { Mushroom(b, x, y, r.Next(3, 7), P(0x7A5240, 0x634235, 0x42302A), C(0x66574A)); });
        Save(b, root, "Caverns", "Front");

        // Underground: cold slate with crystals and glowing mushrooms
        r = new Random(29);
        Save(Wall(8, BackW, BackH, 32, P(0x4D5A6B, 0x455162, 0x3D4858, 0x353F4E)), root, "Underground", "Back");
        rock = MiddleRock(r);
        b = Paint(r, rock, 24, P(0x3A4456, 0x323A4B, 0x2A3141, 0x242A38), C(0x55657A));
        Scatter(r, rock, -1, 26, 13, delegate(int x, int y) { Crystals(b, r, x, y, r.Next(8, 17), P(0x9FC9DC, 0x6B9CBC, 0x4A7299)); });
        Scatter(r, rock, -1, 24, 13, delegate(int x, int y) { Mushroom(b, x, y, r.Next(2, 5), P(0x7FD0C0, 0x53A79F, 0x35736F), C(0x6F9A9A)); });
        Save(b, root, "Underground", "Middle");
        rock = FrontRock(r);
        b = Paint(r, rock, 30, P(0x262D3B, 0x1F2532, 0x191E2A, 0x151923), C(0x3B4759));
        Scatter(r, rock, -1, 40, 9, delegate(int x, int y) { Crystals(b, r, x, y, r.Next(14, 27), P(0x8E86C4, 0x5F599B, 0x413D73)); });
        Scatter(r, rock, -1, 30, 10, delegate(int x, int y) { Mushroom(b, x, y, r.Next(3, 7), P(0x5FB3A6, 0x3C8580, 0x265655), C(0x4F7475)); });
        Save(b, root, "Underground", "Front");

        // Underworld: charred rock, lit by the lava behind it
        r = new Random(52);
        Color[] lava = P(0xFFC24A, 0xF58A2C, 0xD9531E, 0xA83618);
        Save(Wall(21, BackW, BackH, 30, P(0x9A4426, 0x863823, 0x722D20, 0x5F251D)), root, "Underworld", "Back");
        rock = MiddleRock(r);
        b = Paint(r, rock, 24, P(0x5E2820, 0x4E211D, 0x411B1A, 0x361718), C(0xA84A26));
        Scatter(r, rock, 1, 50, 8, delegate(int x, int y) { LavaFall(b, r, rock, x, y, r.Next(2, 5), lava); });
        Save(b, root, "Underworld", "Middle");
        rock = FrontRock(r);
        b = Paint(r, rock, 30, P(0x3A1B1A, 0x2E1617, 0x241214, 0x1D1012), C(0x6E2E20));
        Save(b, root, "Underworld", "Front");
    }
}
'@

[CaveArt]::Generate((Resolve-Path $OutDir).Path)
