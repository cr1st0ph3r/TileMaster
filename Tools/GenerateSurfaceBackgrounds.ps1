# Generates the low-res, horizontally tiling pixel art of the surface background.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateSurfaceBackgrounds.ps1
# The images are drawn at 2x by BackgroundManager. Tweak the palettes, seeds and sizes in Generate() below.
param([string]$OutDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Layers\Surface'))

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public static class SurfaceArt
{
    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static double Dither(int x, int y) { return (Bayer[(y & 3) * 4 + (x & 3)] + 0.5) / 16.0; }
    static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
    static int Mod(int a, int m) { return ((a % m) + m) % m; }

    // Everything is written through here, so shapes crossing the right edge continue on the left one
    static void Put(Bitmap b, int x, int y, Color c)
    {
        if (y >= 0 && y < b.Height) b.SetPixel(Mod(x, b.Width), y, c);
    }

    // Picks a shade from a palette; t goes from 0 (first) to 1 (last), dithering between neighbours
    static Color Shade(Color[] p, double t, int x, int y)
    {
        double v = Math.Max(0, Math.Min(1, t)) * (p.Length - 1);
        int i = (int)v;
        // keep most of each band flat and dither only around the transition
        double f = ((v - i) - 0.5) * 2.5 + 0.5;
        if (i < p.Length - 1 && f > Dither(x, y)) i++;
        return p[i];
    }

    // Smooth noise from 0 to 1 that repeats every `cells` cells
    class Noise
    {
        readonly double[] v;
        public Noise(Random r, int cells) { v = new double[cells]; for (int i = 0; i < cells; i++) v[i] = r.NextDouble(); }
        public double At(double u) // u from 0 to 1 across the texture
        {
            double p = u * v.Length; int i = (int)Math.Floor(p); double f = p - i; f = f * f * (3 - 2 * f);
            return v[Mod(i, v.Length)] * (1 - f) + v[Mod(i + 1, v.Length)] * f;
        }
    }

    static Bitmap Sky(int w, int h, int top, int bottom, int steps)
    {
        Color a = C(top), z = C(bottom);
        Color[] p = new Color[steps];
        for (int i = 0; i < steps; i++)
        {
            double t = i / (steps - 1.0);
            p[i] = Color.FromArgb(255, (int)(a.R + (z.R - a.R) * t), (int)(a.G + (z.G - a.G) * t), (int)(a.B + (z.B - a.B) * t));
        }
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) b.SetPixel(x, y, Shade(p, y / (h - 1.0), x, y));
        return b;
    }

    static void Cloud(Bitmap b, Random r, int cx, int baseY, int width, Color[] p)
    {
        int n = 4 + width / 14;
        double[] px = new double[n], py = new double[n], pr = new double[n];
        for (int i = 0; i < n; i++)
        {
            double u = (i + 0.5) / n * 2 - 1;
            pr[i] = width * (0.10 + 0.11 * (1 - u * u)) + r.NextDouble() * 3;
            px[i] = u * (width / 2.0 - pr[i]);
            py[i] = -pr[i] * (0.35 + 0.75 * (1 - u * u) * r.NextDouble());
        }
        for (int y = -width; y <= 0; y++) for (int x = -width; x <= width; x++)
        {
            double light = -9;
            for (int i = 0; i < n; i++)
            {
                double dx = (x - px[i]) / pr[i], dy = (y - py[i]) / pr[i];
                if (dx * dx + dy * dy > 1) continue;
                light = Math.Max(light, -dx * 0.35 - dy * 0.8); // lit from the top left
            }
            if (light < -8) continue;
            double t = 0.45 - light * 0.55;
            if (y > -3) t = 1;
            Put(b, cx + x, baseY + y, Shade(p, t, x + 64, y + 256));
        }
    }

    static Bitmap Clouds(int seed, int w, int h, int count, int minW, int maxW, Color[] p)
    {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        Random r = new Random(seed);
        for (int i = 0; i < count; i++)
        {
            int cw = r.Next(minW, maxW);
            Cloud(b, r, (int)((i + 0.25 + r.NextDouble() * 0.5) * w / count), r.Next(cw / 2 + 2, h - 1), cw, p);
        }
        return b;
    }

    static Bitmap Mountains(int seed, int w, int h, int peaks, Color[] light, Color[] dark, Color snowLight, Color snowDark, Color mist)
    {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        Random r = new Random(seed);
        Noise rough = new Noise(r, w / 7), fine = new Noise(r, w / 3), wob = new Noise(r, 15);
        double[] cx = new double[peaks], top = new double[peaks], sl = new double[peaks], sr = new double[peaks];
        for (int i = 0; i < peaks; i++)
        {
            cx[i] = (i + r.NextDouble() * 0.7) * w / peaks;
            top[i] = 4 + r.NextDouble() * h * 0.38;
            sl[i] = 0.75 + r.NextDouble() * 0.45;
            sr[i] = 0.75 + r.NextDouble() * 0.45;
        }
        for (int x = 0; x < w; x++)
        {
            double bump = (rough.At(x / (double)w) - 0.5) * 9 + (fine.At(x / (double)w) - 0.5) * 4;
            for (int y = 0; y < h; y++)
            {
                // the peak whose face is nearest the viewer here: the one with the lowest summit wins
                int own = -1; double ownDx = 0;
                for (int i = 0; i < peaks; i++)
                {
                    double dx = x - cx[i];
                    if (dx > w / 2.0) dx -= w; if (dx < -w / 2.0) dx += w;
                    double edge = top[i] + Math.Abs(dx) * (dx < 0 ? sl[i] : sr[i]) + bump * Math.Min(1, Math.Abs(dx) / 6);
                    if (y >= edge && (own < 0 || top[i] > top[own])) { own = i; ownDx = dx; }
                }
                if (own < 0) continue;
                double depth = y - top[own];
                double ridge = (wob.At(depth / 90.0 + own * 0.37) - 0.5) * Math.Min(26, depth * 0.7);
                bool lit = ownDx < ridge;
                double haze = Math.Pow(y / (h - 1.0), 1.6);
                Color c = Shade(lit ? light : dark, haze, x, y);
                double snow = 15 + (h * 0.42 - top[own]) * 0.22 + 3 * Math.Sin(ownDx * 0.5 + own) + (rough.At(x / (double)w) - 0.5) * 12;
                if (depth < snow) c = lit ? snowLight : snowDark;
                if (y > h - 14 && (y - (h - 14)) / 12.0 > Dither(x, y)) c = mist;
                b.SetPixel(x, y, c);
            }
        }
        return b;
    }

    // A ridge line made of a few octaves of repeating noise
    static int[] Ridge(Random r, int w, int top, int range, int cells)
    {
        Noise a = new Noise(r, cells), c = new Noise(r, cells * 3), d = new Noise(r, cells * 11);
        int[] y = new int[w];
        for (int x = 0; x < w; x++)
        {
            double u = x / (double)w;
            y[x] = top + (int)((a.At(u) * 0.72 + c.At(u) * 0.22 + d.At(u) * 0.06) * range);
        }
        return y;
    }

    // p runs from the lit crest down to the solid colour of the bottom row
    static void FillHill(Bitmap b, int[] ridge, Color[] p, int fade, Color crest)
    {
        for (int x = 0; x < b.Width; x++) for (int y = ridge[x]; y < b.Height; y++)
        {
            int d = y - ridge[x];
            // follow the slope loosely, and end in one flat colour before the bottom edge
            double t = Math.Max(d / (double)fade, 1 - (b.Height - 1 - y) / 24.0);
            b.SetPixel(x, y, d < 2 ? crest : Shade(p, t, x, y));
        }
    }

    static void RoundTree(Bitmap b, Random r, int cx, int ground, int rad, Color[] p, Color trunk)
    {
        for (int y = -rad / 2; y <= 1; y++) for (int x = 0; x < Math.Max(1, rad / 4); x++) Put(b, cx + x, ground + y, trunk);
        int cy = ground - rad - rad / 3;
        for (int y = -rad; y <= rad; y++) for (int x = -rad - 1; x <= rad + 1; x++)
        {
            double d = Math.Sqrt(x * x * 0.85 + y * y) / rad + (r.NextDouble() - 0.5) * 0.16;
            if (d > 1) continue;
            double t = 0.5 + (x * 0.35 + y * 0.75) / rad * 0.7 + (r.NextDouble() - 0.5) * 0.35;
            Put(b, cx + x, cy + y, Shade(p, t, x + 64, y + 64));
        }
    }

    static void Pine(Bitmap b, Random r, int cx, int ground, int height, Color[] p, Color trunk)
    {
        for (int y = -3; y <= 1; y++) Put(b, cx, ground + y, trunk);
        int tier = Math.Max(4, height / 4);
        for (int y = 0; y < height - 2; y++)
        {
            double half = 0.5 + (y % tier) * 0.55 + (y / tier) * tier * 0.24;
            int l = (int)(half + r.NextDouble() * 0.8), rr = (int)(half + r.NextDouble() * 0.8);
            for (int x = -l; x <= rr; x++)
            {
                double t = 0.4 + x / (half + 1) * 0.4 + (y % tier) / (double)tier * 0.35;
                Put(b, cx + x, ground - height + y, Shade(p, t, x + 64, y));
            }
        }
    }

    static void Trees(Bitmap b, Random r, int[] ridge, int minGap, int maxGap, int minSize, int maxSize, double pines, int sink, Color[] p, Color trunk)
    {
        for (int x = 0; x < b.Width - minGap; x += r.Next(minGap, maxGap))
        {
            int s = r.Next(minSize, maxSize + 1), g = ridge[x] + sink;
            if (r.NextDouble() < pines) Pine(b, r, x, g, s * 3, p, trunk); else RoundTree(b, r, x, g, s, p, trunk);
        }
    }

    static Color[] P(params int[] rgb) { return Array.ConvertAll(rgb, new Converter<int, Color>(C)); }
    static void Save(Bitmap b, string dir, string name) { b.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png); b.Dispose(); }

    public static void Generate(string dir)
    {
        Save(Sky(64, 540, 0x5AD2D2, 0xC4F5E8, 14), dir, "Background");

        Color[] cloud = P(0xFFFFFF, 0xEFFBFA, 0xD3EFF0, 0xB2DFE4);
        Save(Clouds(11, 800, 130, 6, 40, 85, P(0xF4FEFC, 0xDDF7F4, 0xC3ECEC, 0xACE0E3)), dir, "Clouds_Slow");
        Save(Clouds(5, 1000, 170, 4, 85, 135, cloud), dir, "Clouds_Fast");

        Color mist = C(0xA9D9CF);
        Save(Mountains(23, 960, 220, 11, P(0x8FC3CB, 0x96CBCD, 0xA0D3CE, 0xA9D9CF), P(0x74AEBD, 0x80BAC2, 0x92CAC9, 0xA9D9CF),
            C(0xEAFBF8), C(0xBFE3E8), mist), dir, "Hills_Back");

        // Middle: muted green hills with small, distant woods
        Random r = new Random(7);
        Bitmap b = new Bitmap(1120, 190, PixelFormat.Format32bppArgb);
        Color[] midTree = P(0x86BC80, 0x73AC75, 0x619A6B, 0x528A63);
        int[] far = Ridge(r, b.Width, 12, 80, 7);
        FillHill(b, far, P(0x98CB96, 0x8DC28F, 0x82B988), 70, C(0xACDA9F));
        Trees(b, r, far, 7, 34, 3, 5, 0.4, 2, P(0x90C592, 0x82B98A, 0x75AD82), C(0x75AD82));
        int[] near = Ridge(r, b.Width, 50, 85, 9);
        FillHill(b, near, P(0x82BC74, 0x75B06D, 0x69A467, 0x5F9A63), 75, C(0x98CC7F));
        Trees(b, r, near, 6, 30, 4, 7, 0.35, 3, midTree, C(0x4F7D5A));
        Save(b, dir, "Hills_Middle");

        // Front: dense forest edge, three overlapping rows
        r = new Random(31);
        b = new Bitmap(1280, 170, PixelFormat.Format32bppArgb);
        int[] ridge = Ridge(r, b.Width, 34, 46, 8);
        Color[] body = P(0x467F4B, 0x3E7547, 0x376C43);
        FillHill(b, ridge, body, 60, C(0x4C874E));
        Trees(b, r, ridge, 7, 13, 6, 9, 0.35, 3, P(0x67A35F, 0x589557, 0x4A8450, 0x3F774A), C(0x4A5A3E));
        int[] row2 = Array.ConvertAll(ridge, new Converter<int, int>(delegate(int v) { return v + 15; }));
        Trees(b, r, row2, 8, 15, 7, 10, 0.25, 3, P(0x5A9853, 0x4C894D, 0x417A48, 0x376C43), C(0x3F4F38));
        Save(b, dir, "Hills_Front");
    }
}
'@

[SurfaceArt]::Generate((Resolve-Path $OutDir).Path)
