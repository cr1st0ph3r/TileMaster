# Generates the low-res, horizontally tiling pixel art of the surface background, and the landscapes that replace it in the tundra, the desert and the void.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateSurfaceBackgrounds.ps1
# The images are drawn at 2x by BackgroundManager. Tweak the palettes, seeds and sizes in Generate(), GenerateTundra(), GenerateDesert() and GenerateVoid() below.
param(
    [string]$OutDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Layers\Surface'),
    [string]$TundraOutDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Layers\Tundra'),
    [string]$DesertOutDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Layers\Desert'),
    [string]$VoidOutDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Layers\Void')
)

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

    static Bitmap Mountains(int seed, int w, int h, int peaks, Color[] light, Color[] dark, Color snowLight, Color snowDark, Color mist, double snowDepth)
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
                double snow = snowDepth + (h * 0.42 - top[own]) * 0.22 + 3 * Math.Sin(ownDx * 0.5 + own) + (rough.At(x / (double)w) - 0.5) * 12;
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

    // A pine with snow on the top of each tier. p is the green, from lit to dark
    static void SnowyPine(Bitmap b, Random r, int cx, int ground, int height, Color[] p, Color[] snow, Color trunk)
    {
        for (int y = -4; y <= 1; y++) Put(b, cx, ground + y, trunk);
        int tier = Math.Max(4, height / 5);
        for (int y = 0; y < height - 3; y++)
        {
            int step = y % tier;
            double inner = 0.4 + (y / tier) * tier * 0.2, half = inner + step * 0.6;
            int l = (int)(half + r.NextDouble() * 0.9), rr = (int)(half + r.NextDouble() * 0.9);
            for (int x = -l; x <= rr; x++)
            {
                // snow lies along the upper edge of the branches, thinner on the shaded side. The tier above shelters the middle
                double edge = (Math.Abs(x) - inner) / 0.6;
                bool snowy = y < 3 || (edge > -1.5 && step - edge < (x > 0 ? 1.3 : 2.3) + (r.NextDouble() - 0.5) * 1.4);
                double side = 0.4 + x / (half + 1) * 0.5;
                Color c = snowy ? Shade(snow, side, x + 64, y) : Shade(p, side + step / (double)tier * 0.3, x + 64, y);
                Put(b, cx + x, ground - height + y, c);
            }
        }
    }

    static void SnowyPines(Bitmap b, Random r, int[] ridge, int minGap, int maxGap, int minHeight, int maxHeight, int sink, Color[] p, Color[] snow, Color trunk)
    {
        for (int x = 0; x < b.Width - minGap; x += r.Next(minGap, maxGap))
            SnowyPine(b, r, x, ridge[x] + sink, r.Next(minHeight, maxHeight + 1), p, snow, trunk);
    }

    // Flat-topped rocks with a cliff in bands of colour, over a slope of rubble. The later ones are lower and in front
    static Bitmap Mesas(int seed, int w, int h, int count, Color[] light, Color[] dark, Color[] rubble, Color rim, Color mist)
    {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        Random r = new Random(seed);
        Noise rough = new Noise(r, w / 4), wide = new Noise(r, w / 17), floor = new Noise(r, 9);
        for (int i = 0; i < count; i++)
        {
            double back = 1 - i / (count - 1.0);
            // 7 and the count have no common divisor, so neighbours are at different depths
            double cx = (i * 7 % count + 0.2 + r.NextDouble() * 0.6) * w / count;
            double top = 6 + (1 - back) * h * 0.26 + r.NextDouble() * h * 0.13;
            double half = r.NextDouble() < 0.35 ? 7 + r.NextDouble() * 7 : 22 + r.NextDouble() * 38;
            double cliff = 34 + r.NextDouble() * 22, lightEdge = half * (0.1 + r.NextDouble() * 0.5);
            int reach = (int)(half + (h - top) * 1.3) + 8;
            for (int dx = -reach; dx <= reach; dx++)
            {
                double u = Mod((int)cx + dx, w) / (double)w;
                double jag = (rough.At(u) - 0.5) * 5 + (wide.At(u) - 0.5) * 7;
                for (int y = (int)top; y < h; y++)
                {
                    double d = y - top;
                    // the cliff goes out in steps, and the rubble below in a slope that flattens
                    double under = Math.Max(0, d - cliff);
                    double width = half + Math.Floor(d / 13) * 1.8 + under * (0.7 + under * 0.006);
                    if (Math.Abs(dx) > width + (d < cliff ? jag * 0.5 : jag * 0.2)) continue;
                    bool lit = dx < lightEdge + jag * 1.5 + under * 0.25;
                    Color c;
                    if (d < 2) c = rim;
                    else if (d < cliff + jag)
                    {
                        Color[] p = lit ? light : dark;
                        int band = (int)((d + (wide.At(u) - 0.5) * 3) / 6);
                        c = p[(band * 5 + i) % 3 == 0 ? 1 : (band % 4 == 3 ? 2 : 0)];
                        // cracks down the cliff
                        if (rough.At(u) < 0.16 && d > 5) c = p[2];
                    }
                    else c = Shade(rubble, (lit ? 0.0 : 0.45) + under / 90.0, (int)cx + dx + w, y);
                    double haze = (y - h * 0.45) / (h * 0.45);
                    if (haze > Dither(Mod((int)cx + dx, w), y)) c = mist;
                    Put(b, (int)cx + dx, y, c);
                }
            }
        }
        // Flat ground between them
        for (int x = 0; x < w; x++) for (int y = (int)(h * 0.62 + floor.At(x / (double)w) * 10); y < h; y++) b.SetPixel(x, y, mist);
        return b;
    }

    // Overlapping dunes with a sharp crest: a long side in the light and a steep one in the shade. Gives back the outline
    static int[] Dunes(Bitmap b, Random r, int count, int floor, int minHeight, int maxHeight, Color[] lit, Color[] shade, Color crest)
    {
        int w = b.Width;
        int[] outline = new int[w];
        for (int x = 0; x < w; x++) outline[x] = b.Height;
        Noise wob = new Noise(r, 13);
        for (int i = 0; i < count; i++)
        {
            double cx = (i * 5 % count + r.NextDouble() * 0.8) * w / count;
            double height = r.Next(minHeight, maxHeight), foot = floor + i * 14.0 / count;
            double left = height * (3.2 + r.NextDouble() * 1.4), right = height * (1.7 + r.NextDouble() * 0.6);
            for (int dx = -w / 2; dx < w - w / 2; dx++)
            {
                double u = Math.Abs(dx) / (dx < 0 ? left : right);
                int edge = (int)(foot - height * Math.Exp(-u * 1.3 - u * u * 0.5));
                int px = Mod((int)cx + dx, w);
                outline[px] = Math.Min(outline[px], edge);
                for (int y = Math.Max(0, edge); y < b.Height; y++)
                {
                    double depth = y - (foot - height);
                    // the crest winds down towards the viewer
                    double line = depth * 0.55 + (wob.At(depth / 70.0 + i * 0.31) - 0.5) * Math.Min(34, depth * 0.9);
                    // the shadow and the crest fade out where the dune flattens
                    double fade = 1 - Math.Max(u / 2.4, depth / (height + 26));
                    bool dark = dx > line && fade * 3 > Dither(px, y);
                    // both sides end in the same flat colour
                    double t = Math.Max(depth / (height + 42.0), 1 - (b.Height - 1 - y) / 24.0);
                    Color c = Shade(dark ? shade : lit, t, px, y);
                    if (y - edge < 2 && dx <= line && (1 - u / 1.9) * 2.5 > Dither(px, y)) c = crest;
                    b.SetPixel(px, y, c);
                }
            }
        }
        return outline;
    }

    // p runs from the lit left side to the shaded right one
    static void Saguaro(Bitmap b, Random r, int cx, int ground, int height, Color[] p)
    {
        int thick = Math.Max(1, (height + 2) / 7);
        Limb(b, cx, ground - height, ground + 1, thick, p);
        int first = r.Next(2) * 2 - 1, arms = height < 9 ? r.Next(2) : r.Next(1, 3);
        for (int i = 0; i < arms; i++)
        {
            int side = i == 0 ? first : -first;
            int arm = Math.Max(1, thick - 1), gap = thick / 2 + 2 + height / 14;
            int joint = ground - (int)(height * (0.35 + r.NextDouble() * 0.25));
            int ax = side < 0 ? cx - gap - arm / 2 : cx + thick + gap - 1;
            for (int x = Math.Min(ax, cx); x <= Math.Max(ax, cx); x++) for (int y = 0; y < arm; y++) Put(b, x, joint - y, p[side < 0 ? 0 : p.Length - 1]);
            Limb(b, ax, joint - (int)(height * (0.2 + r.NextDouble() * 0.2)) - 1, joint, arm, p);
        }
    }

    static void Limb(Bitmap b, int x, int top, int bottom, int thick, Color[] p)
    {
        for (int y = top; y <= bottom; y++) for (int i = 0; i < thick; i++)
        {
            // rounded tip
            if (y == top && thick > 2 && (i == 0 || i == thick - 1)) continue;
            Put(b, x + i, y, p[thick == 1 ? 1 : i * (p.Length - 1) / (thick - 1)]);
        }
    }

    static void Shrub(Bitmap b, Random r, int cx, int ground, int size, Color[] p)
    {
        for (int i = -size; i <= size; i++)
        {
            int up = r.Next(1, size + 2 - Math.Abs(i) / 2);
            for (int y = 0; y < up; y++) Put(b, cx + i * (y + size) / (size * 2), ground - y, p[(i > 0 ? 1 : 0) + (y == 0 ? 1 : 0)]);
        }
    }

    static void Cacti(Bitmap b, Random r, int[] ridge, int minGap, int maxGap, int minHeight, int maxHeight, int maxSink, double shrubs, Color[] p, Color[] shrub)
    {
        for (int x = r.Next(maxGap); x < b.Width - minGap; x += r.Next(minGap, maxGap))
        {
            int ground = ridge[x] + 2 + r.Next(maxSink);
            if (r.NextDouble() < shrubs) Shrub(b, r, x, ground, r.Next(minHeight, maxHeight + 1) / 5 + 1, shrub);
            else Saguaro(b, r, x, ground, r.Next(minHeight, maxHeight + 1), p);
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

    // A branch of a dead tree, which splits in two until it is too short
    static void DeadBranch(Bitmap b, Random r, double x, double y, double angle, double length, double thick, Color c)
    {
        for (double i = 0; i < length; i += 0.5)
        {
            x += Math.Cos(angle) * 0.5; y -= Math.Sin(angle) * 0.5;
            angle += (r.NextDouble() - 0.5) * 0.16;
            for (int t = 0; t < Math.Max(1, (int)Math.Round(thick)); t++) Put(b, (int)x + t, (int)y, c);
        }
        if (length < 3) return;
        DeadBranch(b, r, x, y, angle + 0.3 + r.NextDouble() * 0.5, length * (0.55 + r.NextDouble() * 0.2), thick * 0.6, c);
        DeadBranch(b, r, x, y, angle - 0.3 - r.NextDouble() * 0.5, length * (0.55 + r.NextDouble() * 0.2), thick * 0.6, c);
    }

    static void DeadTrees(Bitmap b, Random r, int[] ridge, int minGap, int maxGap, int minHeight, int maxHeight, int sink, Color c)
    {
        for (int x = r.Next(maxGap); x < b.Width - minGap; x += r.Next(minGap, maxGap))
        {
            int height = r.Next(minHeight, maxHeight + 1);
            DeadBranch(b, r, x, ridge[x] + sink, Math.PI / 2 + (r.NextDouble() - 0.5) * 0.4, height * 0.45, height / 9.0, c);
        }
    }

    // Leaning spikes of rock, lit on one side
    static void Spikes(Bitmap b, Random r, int[] ridge, int minGap, int maxGap, int minHeight, int maxHeight, int sink, Color light, Color dark)
    {
        for (int x = r.Next(maxGap); x < b.Width - minGap; x += r.Next(minGap, maxGap))
        {
            int height = r.Next(minHeight, maxHeight + 1), ground = ridge[x] + sink;
            double lean = (r.NextDouble() - 0.5) * 0.7, half = height * (0.12 + r.NextDouble() * 0.08);
            for (int y = 0; y <= height; y++)
            {
                double reach = half * (1 - y / (double)height), middle = x + lean * y;
                for (int px = (int)(middle - reach); px <= (int)(middle + reach); px++) Put(b, px, ground - y, px < middle - reach * 0.2 ? light : dark);
            }
        }
    }

    static Color[] P(params int[] rgb) { return Array.ConvertAll(rgb, new Converter<int, Color>(C)); }
    static void Save(Bitmap b, string dir, string name) { b.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png); b.Dispose(); }

    public static void Generate(string dir)
    {
        Color[] cloud = P(0xFFFFFF, 0xEFFBFA, 0xD3EFF0, 0xB2DFE4);
        Save(Clouds(11, 800, 130, 6, 40, 85, P(0xF4FEFC, 0xDDF7F4, 0xC3ECEC, 0xACE0E3)), dir, "Clouds_Slow");
        Save(Clouds(5, 1000, 170, 4, 85, 135, cloud), dir, "Clouds_Fast");

        Color mist = C(0xA9D9CF);
        Save(Mountains(23, 960, 220, 11, P(0x8FC3CB, 0x96CBCD, 0xA0D3CE, 0xA9D9CF), P(0x74AEBD, 0x80BAC2, 0x92CAC9, 0xA9D9CF),
            C(0xEAFBF8), C(0xBFE3E8), mist, 15), dir, "Hills_Back");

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

    // The same three depths as the landscape above, so they fade into each other in place
    public static void GenerateTundra(string dir)
    {
        // Back: jagged mountains with snow far down their sides
        Save(Mountains(58, 960, 220, 13, P(0x86A9C6, 0x94B7D0, 0xA5C7DA, 0xB6D6E3), P(0x6488AE, 0x769BBC, 0x90B4CD, 0xB6D6E3),
            C(0xF1F9FE), C(0xB4D0E6), C(0xB6D6E3), 48), dir, "Hills_Back");

        // Middle: open snowfields with thin woods
        Random r = new Random(19);
        Bitmap b = new Bitmap(1120, 190, PixelFormat.Format32bppArgb);
        int[] far = Ridge(r, b.Width, 14, 80, 7);
        FillHill(b, far, P(0xD3E6F1, 0xC4DBEA, 0xB6D0E3), 60, C(0xE8F4FA));
        SnowyPines(b, r, far, 6, 38, 9, 15, 2, P(0x85A9B4, 0x769CAA, 0x688E9F), P(0xE4F1F8, 0xCBDFEC), C(0x7F98A8));
        int[] near = Ridge(r, b.Width, 52, 85, 9);
        FillHill(b, near, P(0xBDD5E6, 0xABC7DC, 0x9ABAD3), 65, C(0xDCECF6));
        SnowyPines(b, r, near, 6, 30, 13, 21, 3, P(0x5E8A94, 0x507A88, 0x456C7D), P(0xDDECF5, 0xBCD4E5), C(0x5C6F80));
        Save(b, dir, "Hills_Middle");

        // Front: dense pine forest, two overlapping rows. The ground is darker than the snow blocks, so they stand out
        r = new Random(43);
        b = new Bitmap(1280, 170, PixelFormat.Format32bppArgb);
        int[] ridge = Ridge(r, b.Width, 42, 40, 8);
        FillHill(b, ridge, P(0x9BB9D0, 0x86A7C2, 0x7596B4), 60, C(0xB9D1E2));
        SnowyPines(b, r, ridge, 7, 14, 22, 34, 3, P(0x427272, 0x376366, 0x2F565C), P(0xCFE1ED, 0xA6C2D6), C(0x4A4F58));
        int[] row2 = Array.ConvertAll(ridge, new Converter<int, int>(delegate(int v) { return v + 16; }));
        SnowyPines(b, r, row2, 9, 19, 24, 38, 3, P(0x33605F, 0x2A5254, 0x23464B), P(0xDCEAF3, 0xAFC9DB), C(0x3E434C));
        Save(b, dir, "Hills_Front");
    }

    public static void GenerateDesert(string dir)
    {
        // Back: mesas and buttes in the haze
        Save(Mesas(12, 960, 220, 13, P(0xDDA583, 0xD39673, 0xC58767), P(0xB98276, 0xAE766C, 0xA16B64), P(0xDDB08B, 0xD0A183, 0xDDBF9C),
            C(0xEFC7A2), C(0xE6CDA8)), dir, "Hills_Back");

        // Middle: two rows of dunes with a few cacti
        Random r = new Random(27);
        Bitmap b = new Bitmap(1120, 190, PixelFormat.Format32bppArgb);
        int[] far = Dunes(b, r, 7, 78, 26, 58, P(0xEDD6A2, 0xE6CC96, 0xDFC28C), P(0xD0AE80, 0xD6B684, 0xDFC28C), C(0xF6E5BC));
        Cacti(b, r, far, 14, 70, 6, 10, 4, 0.25, P(0x9DB182, 0x8AA276, 0x7B936D), P(0xB5AC7C, 0xA59A70, 0x958A66));
        int[] near = Dunes(b, r, 6, 122, 26, 54, P(0xE2C286, 0xDAB77B, 0xD1AC71), P(0xBE9462, 0xC79F68, 0xD1AC71), C(0xF0D8A4));
        Cacti(b, r, near, 14, 60, 9, 17, 6, 0.3, P(0x84A266, 0x6E8F59, 0x5D7D50), P(0xA39A60, 0x8F8554, 0x7D7349));
        Save(b, dir, "Hills_Middle");

        // Front: closer dunes with many cacti. The sand is darker than the sand blocks, so they stand out
        r = new Random(64);
        b = new Bitmap(1280, 170, PixelFormat.Format32bppArgb);
        int[] ridge = Dunes(b, r, 7, 84, 20, 46, P(0xCBA064, 0xBF9259, 0xB0834F), P(0x9F7146, 0xA77A4A, 0xB0834F), C(0xDDB87C));
        Cacti(b, r, ridge, 9, 40, 14, 25, 4, 0.35, P(0x6D9150, 0x537A45, 0x41643B), P(0x94864A, 0x7D7040, 0x685C36));
        Cacti(b, r, ridge, 14, 52, 20, 34, 24, 0.4, P(0x5F8A49, 0x47703E, 0x365834), P(0x8A7A42, 0x726438, 0x5D5030));
        Save(b, dir, "Hills_Front");
    }

    // Barren. Lighter than it looks in the game, where the sunlight of the void takes most of it away
    public static void GenerateVoid(string dir)
    {
        // Back: jagged mountains without snow
        Save(Mountains(91, 960, 220, 15, P(0x77689C, 0x7D6EA2, 0x8576AA, 0x8E80B2), P(0x55487A, 0x625488, 0x74669A, 0x8E80B2),
            C(0x77689C), C(0x55487A), C(0x8E80B2), -1000), dir, "Hills_Back");

        // Middle: bare hills with spikes of rock and a few dead trees
        Random r = new Random(37);
        Bitmap b = new Bitmap(1120, 190, PixelFormat.Format32bppArgb);
        int[] far = Ridge(r, b.Width, 26, 76, 9);
        Spikes(b, r, far, 14, 70, 10, 26, 4, C(0x7A6A9E), C(0x5C4D80));
        FillHill(b, far, P(0x6C5D92, 0x625388, 0x584A7C), 60, C(0x8474AC));
        DeadTrees(b, r, far, 18, 70, 9, 16, 2, C(0x4A3D6A));
        int[] near = Ridge(r, b.Width, 62, 76, 11);
        Spikes(b, r, near, 24, 90, 14, 34, 5, C(0x64558A), C(0x483B68));
        FillHill(b, near, P(0x564878, 0x4C3F6C, 0x433760), 65, C(0x6E5E96));
        DeadTrees(b, r, near, 20, 80, 14, 24, 3, C(0x362B50));
        Save(b, dir, "Hills_Middle");

        // Front: dead trees over dark ground
        r = new Random(74);
        b = new Bitmap(1280, 170, PixelFormat.Format32bppArgb);
        int[] ridge = Ridge(r, b.Width, 56, 40, 9);
        Spikes(b, r, ridge, 40, 150, 16, 34, 5, C(0x46395F), C(0x30264A));
        FillHill(b, ridge, P(0x3A2F54, 0x32284A, 0x2B2240), 60, C(0x52446F));
        DeadTrees(b, r, ridge, 16, 62, 26, 46, 3, C(0x261D3A));
        Save(b, dir, "Hills_Front");
    }
}
'@

[SurfaceArt]::Generate((Resolve-Path $OutDir).Path)
New-Item -ItemType Directory -Force $TundraOutDir | Out-Null
[SurfaceArt]::GenerateTundra((Resolve-Path $TundraOutDir).Path)
New-Item -ItemType Directory -Force $DesertOutDir | Out-Null
[SurfaceArt]::GenerateDesert((Resolve-Path $DesertOutDir).Path)
New-Item -ItemType Directory -Force $VoidOutDir | Out-Null
[SurfaceArt]::GenerateVoid((Resolve-Path $VoidOutDir).Path)
