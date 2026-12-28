# Generates the sprites of the decorations that are scattered over the world, like mossy rocks, bones and crystals.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateDecorationSprites.ps1
#
# atlas.png   gets two rows for each kind from its 24th row on, which are added if missing; nothing else in it changes.
#             Each kind has a sprite of 3x2 tiles, then two of 2x1, one over the other, and two of 1x1
#
# Give a path in -Preview to also get an enlarged image of only the decorations.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'),
    [string]$Preview = '')

$ErrorActionPreference = 'Stop'
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// A sprite, or a part of one. Everything stands on its bottom edge and is lit from the top left.
// The first color of a palette is the outline, and the rest go from the darkest to the lightest
public class Canvas
{
    public readonly int W, H;
    public readonly Color[,] Pixels;
    public readonly Random R;

    public Canvas(int w, int h, int seed) { W = w; H = h; Pixels = new Color[w, h]; R = new Random(seed); }

    public static Color[] P(params int[] rgb)
    {
        return Array.ConvertAll(rgb, delegate(int c) { return Color.FromArgb(255, (c >> 16) & 255, (c >> 8) & 255, c & 255); });
    }

    public bool IsEmpty(int x, int y) { return x < 0 || y < 0 || x >= W || y >= H || Pixels[x, y].A == 0; }
    public void Set(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < W && y < H) Pixels[x, y] = c; }
    static Color Pick(Color[] p, double t) { return p[1 + Math.Max(0, Math.Min(p.Length - 2, (int)(t * (p.Length - 1))))]; }

    // Fills what is inside, with an outline around it. The shade goes from 0 to 1
    public void Fill(Func<double, double, bool> inside, Func<double, double, double> shade, Color[] p)
    {
        for (int y = -1; y <= H; y++)
            for (int x = -1; x <= W; x++)
            {
                double cx = x + 0.5, cy = y + 0.5;
                if (inside(cx, cy)) { Set(x, y, Pick(p, shade(cx, cy))); continue; }
                if (inside(cx - 1, cy) || inside(cx + 1, cy) || inside(cx, cy - 1) || inside(cx, cy + 1)) Set(x, y, p[0]);
            }
    }

    // A stone with flat faces, each with its own shade
    public void Rock(double cx, double cy, double rx, double ry, Color[] p)
    {
        int corners = 7 + R.Next(3);
        double turn = R.NextDouble() * 6.28;
        double[] px = new double[corners], py = new double[corners];
        for (int i = 0; i < corners; i++)
        {
            double a = turn + (i + (R.NextDouble() - 0.5) * 0.6) * 6.2832 / corners, far = 0.88 + R.NextDouble() * 0.2;
            px[i] = cx + Math.Cos(a) * rx * far; py[i] = cy + Math.Sin(a) * ry * far;
        }
        int faces = Math.Max(4, (int)(rx * ry / 9));
        double[] fx = new double[faces], fy = new double[faces], tone = new double[faces];
        for (int i = 0; i < faces; i++)
        {
            double a = R.NextDouble() * 6.28, far = Math.Sqrt(R.NextDouble()) * 0.9;
            fx[i] = Math.Cos(a) * far; fy[i] = Math.Sin(a) * far;
            tone[i] = 0.5 - fx[i] * 0.3 - fy[i] * 0.5 + (R.NextDouble() - 0.5) * 0.2;
        }
        Fill(delegate(double x, double y) { return InPolygon(px, py, x, y); },
            delegate(double x, double y)
            {
                double u = (x - cx) / rx, v = (y - cy) / ry, best = 99, second = 99;
                int face = 0;
                for (int i = 0; i < faces; i++)
                {
                    double d = Math.Sqrt((u - fx[i]) * (u - fx[i]) + (v - fy[i]) * (v - fy[i]));
                    if (d < best) { second = best; best = d; face = i; }
                    else if (d < second) second = d;
                }
                // A thin dark crack where two faces meet, on the big ones
                return tone[face] - (second - best < 0.07 && rx > 6 ? 0.22 : 0);
            }, p);
    }

    public static bool InPolygon(double[] px, double[] py, double x, double y)
    {
        bool inside = false;
        for (int i = 0, j = px.Length - 1; i < px.Length; j = i++)
            if (py[i] > y != py[j] > y && x < (px[j] - px[i]) * (y - py[i]) / (py[j] - py[i]) + px[i]) inside = !inside;
        return inside;
    }

    // A flat shape given by its corners: x, y, x, y...
    public void Polygon(Color[] p, Func<double, double, double> shade, params double[] corners)
    {
        double[] px = new double[corners.Length / 2], py = new double[corners.Length / 2];
        for (int i = 0; i < px.Length; i++) { px[i] = corners[2 * i]; py[i] = corners[2 * i + 1]; }
        Fill(delegate(double x, double y) { return InPolygon(px, py, x, y); }, shade, p);
    }

    public void Ellipse(double cx, double cy, double rx, double ry, Color[] p)
    {
        Fill(delegate(double x, double y) { return Sq((x - cx) / rx) + Sq((y - cy) / ry) <= 1; },
            delegate(double x, double y) { return 0.55 - 0.35 * (x - cx) / rx - 0.45 * (y - cy) / ry; }, p);
    }
    static double Sq(double v) { return v * v; }

    // A prism with a point, from its base; it leans to the right with a positive angle, in degrees
    public void Crystal(double bx, double by, double degrees, double length, double half, Color[] p)
    {
        double a = degrees * Math.PI / 180, dx = Math.Sin(a), dy = -Math.Cos(a), tip = half * 2.2;
        Fill(delegate(double x, double y)
            {
                double along = (x - bx) * dx + (y - by) * dy, across = (x - bx) * -dy + (y - by) * dx;
                if (along < -3 || along > length) return false;
                return Math.Abs(across) <= half * Math.Min(1, (length - along) / tip);
            },
            delegate(double x, double y)
            {
                double along = (x - bx) * dx + (y - by) * dy, across = ((x - bx) * -dy + (y - by) * dx) / half;
                double shade = across < -0.35 ? 0.72 : across < 0.3 ? 0.5 : 0.2;
                if (along > length - tip) shade += 0.25; // the faces of the point catch more light
                return shade + 0.12 * (along / length - 0.5);
            }, p);
    }

    // A pillar worn by the wind, in layers
    public void Spire(double bx, double top, double half, Color[] p)
    {
        double height = H - top, phase = R.NextDouble() * 6;
        Fill(delegate(double x, double y)
            {
                if (y < top) return false;
                double t = (y - top) / height;
                return Math.Abs(x - bx - Math.Sin(y * 0.35 + phase) * 0.5) <= half * (0.22 + 0.78 * Math.Pow(t, 0.8)) + (Math.Sin(y * 1.3 + phase) > 0.4 ? 0.6 : 0);
            },
            delegate(double x, double y)
            {
                double t = (y - top) / height, across = (x - bx) / (half * (0.22 + 0.78 * t) + 0.5);
                return 0.58 - across * 0.4 - (Math.Sin(y * 1.3 + phase + x * 0.12) < -0.55 ? 0.24 : 0);
            }, p);
    }

    // A line with round ends through some points: x, y, x, y... It gets thinner from one end to the other
    public void Stroke(Color[] p, double from, double to, params double[] points)
    {
        int n = points.Length / 2;
        Func<double, double, double[]> nearest = delegate(double x, double y)
        {
            double best = 99, side = 0, at = 0;
            for (int i = 0; i + 1 < n; i++)
            {
                double ax = points[2 * i], ay = points[2 * i + 1], bx = points[2 * i + 2] - ax, by = points[2 * i + 3] - ay;
                double t = Math.Max(0, Math.Min(1, ((x - ax) * bx + (y - ay) * by) / (bx * bx + by * by)));
                double ox = x - ax - bx * t, oy = y - ay - by * t, d = Math.Sqrt(ox * ox + oy * oy);
                if (d < best) { best = d; side = ox * 0.5 + oy * 0.85; at = (i + t) / (n - 1); }
            }
            return new double[] { best, side, from + (to - from) * at };
        };
        Fill(delegate(double x, double y) { double[] d = nearest(x, y); return d[0] <= d[2]; },
            delegate(double x, double y) { double[] d = nearest(x, y); return 0.6 - 0.45 * d[1] / Math.Max(1, d[2]); }, p);
    }

    // Covers the tops of what is already drawn, with blades that stick out if there are any
    public void Cover(Color[] p, int least, int most, double blades, double chance)
    {
        int[] tops = new int[W];
        for (int x = 0; x < W; x++) { tops[x] = 0; while (tops[x] < H && Pixels[x, tops[x]].A == 0) tops[x]++; }
        double phase = R.NextDouble() * 6;
        for (int x = 0; x < W; x++)
        {
            if (tops[x] >= H - 1 || Math.Sin(x * 0.45 + phase) * 0.5 + 0.5 > chance) continue;
            int depth = least + R.Next(most - least + 1);
            for (int i = 0; i < depth && tops[x] + i < H; i++) Set(x, tops[x] + i, p[i == 0 ? p.Length - 1 : i == depth - 1 ? 1 : Math.Max(1, p.Length - 2)]);
            if (R.NextDouble() < blades)
            {
                Set(x, tops[x] - 1, p[p.Length - 1 - R.Next(2)]);
                if (R.Next(3) == 0) Set(x, tops[x] - 2, p[p.Length - 2]);
            }
        }
    }

    // Letters are colors, dots are left as they are
    public void Stamp(int left, int top, Dictionary<char, Color> colors, params string[] rows)
    {
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                if (rows[y][x] != '.') Set(left + x, top + y, colors[rows[y][x]]);
    }
}

public static class DecorationArt
{
    static Color[] P(params int[] rgb) { return Canvas.P(rgb); }

    static readonly Color[] Stone = P(0x2b2b33, 0x4a4a52, 0x66666c, 0x838387, 0xa3a3a6, 0xc4c4c4);
    static readonly Color[] DarkStone = P(0x222229, 0x3a3a43, 0x52525a, 0x6c6c72, 0x87878b);
    static readonly Color[] Granite = P(0x33201f, 0x5a3a37, 0x7a504b, 0x9b6e67, 0xb98b82, 0xd3aba1);
    static readonly Color[] Moss = P(0x1f4a18, 0x2f6e1e, 0x4b9a28, 0x75c038, 0xa3dc55);
    static readonly Color[] Snow = P(0x7c9cc0, 0xa9c4de, 0xd3e4f2, 0xf6fbff);
    static readonly Color[] Ice = P(0x2c5580, 0x4a86b8, 0x72b0da, 0xa2d3ee, 0xd3effb, 0xf8ffff);
    static readonly Color[] Sandstone = P(0x54331a, 0x8a5a2c, 0xad7a3e, 0xcb9a55, 0xe2ba74, 0xf3d797);
    static readonly Color[] Bone = P(0x4a3d2e, 0x8d7c60, 0xb8a786, 0xdccfae, 0xf4ecd2);
    static readonly Color[] Bark = P(0x2e1b12, 0x553420, 0x75492c, 0x935f3b, 0xb07c50);
    static readonly Color[] Heartwood = P(0x553420, 0x9a6c40, 0xc09058, 0xdcb47c);
    static readonly Color[] Plank = P(0x35200f, 0x67421f, 0x87592c, 0xa5733c, 0xc08d50);
    static readonly Color[] Iron = P(0x1e2027, 0x3b3f4a, 0x575d6a, 0x787f8c, 0xa0a7b2);
    static readonly Color[] Rust = P(0x331a10, 0x67341c, 0x8e4c28, 0xb06a3a);
    static readonly Color[] Sapphire = P(0x101a52, 0x1f3496, 0x2f56cc, 0x4f86ee, 0x8bbcff, 0xdcf0ff);
    static readonly Color[] Amethyst = P(0x31104e, 0x5b2391, 0x8238c0, 0xab61e2, 0xd29cf8, 0xf6e4ff);
    static readonly Color[] Earth = P(0x2f2018, 0x4d3526, 0x694a34, 0x866146);
    static readonly Color[] MudRock = P(0x211815, 0x3a2b26, 0x54403a, 0x6d5750, 0x877069);
    static readonly Color[] Cap = P(0x0e242e, 0x10544e, 0x249e86, 0x68daaa, 0xb4f6d0);
    static readonly Color[] Stalk = P(0x3a4a42, 0x8e9684, 0xd6dac2, 0xf0f4e0);
    static readonly Color[] RedCap = P(0x4a1410, 0x8c2a1e, 0xc04a30, 0xe07a50);

    static Dictionary<char, Color> Letters(Color[] p)
    {
        // o for the outline, then 1 to 5
        Dictionary<char, Color> letters = new Dictionary<char, Color>();
        letters['o'] = p[0];
        for (int i = 1; i < p.Length; i++) letters[(char)('0' + i)] = p[i];
        return letters;
    }

    // Heaps of rocks, the big ones at the back
    static void Rocks(Canvas c, int size, Color[] p)
    {
        if (size == 0)
        {
            c.Rock(16, 19, 11, 11, p); c.Rock(32, 21, 10, 9, p); c.Rock(8, 27, 8, 7, p);
            c.Rock(41, 28, 7, 6, p); c.Rock(24, 28, 10, 7, p);
        }
        else if (size == 1) { c.Rock(20, 9, 9, 7, p); c.Rock(9, 11, 7, 6, p); c.Rock(27, 13, 5, 4, p); }
        else if (size == 2) { c.Rock(10, 10, 8, 7, p); c.Rock(23, 11, 7, 6, p); c.Rock(16, 14, 5, 3.5, p); }
        else if (size == 3) { c.Rock(8, 11, 6.5, 6, p); }
        else { c.Rock(5, 13, 4.5, 4, p); c.Rock(11, 13, 4, 3, p); }
    }

    static void MossyRocks(Canvas c, int size)
    {
        Rocks(c, size, Stone);
        c.Cover(Moss, 2, 4, 0.45, 0.85);
    }

    static void Rubble(Canvas c, int size) { Rocks(c, size, size % 2 == 0 ? Stone : DarkStone); }
    static void GraniteRubble(Canvas c, int size) { Rocks(c, size, Granite); }

    static void IceRocks(Canvas c, int size)
    {
        if (size == 0)
        {
            c.Crystal(17, 32, -14, 27, 4.5, Ice); c.Crystal(31, 32, 12, 23, 4, Ice); c.Crystal(24, 32, 0, 29, 5, Ice);
            c.Crystal(9, 32, -24, 15, 3, Ice); c.Crystal(39, 32, 26, 14, 3, Ice);
            c.Rock(14, 30, 8, 5, Ice); c.Rock(34, 30, 9, 5, Ice);
        }
        else if (size == 1) { c.Crystal(12, 16, -16, 13, 3, Ice); c.Crystal(20, 16, 10, 14, 3, Ice); c.Rock(16, 14, 9, 4, Ice); }
        else if (size == 2) { Rocks(c, 2, Ice); }
        else if (size == 3) { c.Crystal(6, 16, -14, 11, 2.5, Ice); c.Crystal(10, 16, 14, 13, 2.5, Ice); }
        else { c.Rock(8, 12, 6, 5, Ice); }
        c.Cover(Snow, 1, 3, 0, size == 3 ? 0.25 : 0.6);
    }

    static void SandstoneRocks(Canvas c, int size)
    {
        if (size == 0)
        {
            c.Spire(14, 7, 7, Sandstone); c.Spire(34, 11, 7, Sandstone); c.Spire(24, 1.5, 8, Sandstone);
            c.Spire(6, 20, 4.5, Sandstone); c.Spire(42, 21, 4.5, Sandstone);
        }
        else if (size == 1) { c.Spire(20, 1.5, 6, Sandstone); c.Spire(9, 5, 6, Sandstone); c.Spire(27, 9, 3.5, Sandstone); }
        else if (size == 2) { Rocks(c, 2, Sandstone); }
        else if (size == 3) { c.Spire(9, 2, 5, Sandstone); c.Spire(4, 9, 2.5, Sandstone); }
        else { Rocks(c, 4, Sandstone); }
    }

    static void Crystals(Canvas c, int size)
    {
        Color[] p = size == 1 || size == 4 ? Amethyst : Sapphire;
        if (size == 0)
        {
            c.Crystal(15, 31, -24, 25, 4, p); c.Crystal(34, 31, 22, 24, 4, p); c.Crystal(20, 31, -8, 28, 4, p);
            c.Crystal(29, 31, 9, 26, 3.6, p); c.Crystal(24, 31, 1, 22, 3.4, p); c.Crystal(8, 31, -38, 13, 2.6, p); c.Crystal(40, 31, 38, 13, 2.6, p);
            c.Rock(12, 31, 9, 4.5, DarkStone); c.Rock(35, 31, 10, 4.5, DarkStone); c.Rock(24, 31, 8, 4, DarkStone);
        }
        else if (size == 1)
        {
            c.Crystal(9, 15, -28, 12, 2.5, p); c.Crystal(22, 15, 26, 12, 2.5, p); c.Crystal(14, 15, -6, 14, 3, p); c.Crystal(19, 15, 8, 11, 2.4, p);
            c.Rock(10, 15, 7, 3, DarkStone); c.Rock(22, 15, 7, 3, DarkStone);
        }
        else if (size == 2)
        {
            // A geode: a broken stone with the crystals inside
            c.Rock(16, 11, 13, 9, DarkStone);
            c.Ellipse(16, 10.5, 8.5, 5, P(0xb9bcc8, 0x101a52, 0x18266a, 0x1f3496));
            c.Crystal(11, 14, -12, 6, 1.6, p); c.Crystal(20, 14, 12, 6, 1.6, p); c.Crystal(15.5, 15, 0, 8, 2, p);
        }
        else if (size == 3) { c.Crystal(6, 15, -18, 11, 2.3, p); c.Crystal(10, 15, 12, 13, 2.4, p); c.Rock(8, 15, 6, 2.5, DarkStone); }
        else { c.Crystal(5, 15, -24, 8, 2, p); c.Crystal(9, 15, 4, 11, 2.3, p); c.Rock(8, 15, 5, 2, DarkStone); }
    }

    static readonly string[] Skull = {
        "...oooooo....",
        ".oo444443oo..",
        "o44444444331o",
        "o44444443332o",
        "o4ooo43ooo32o",
        "o4ooo43ooo32o",
        "o34o4oo4oo31o",
        ".o3443oo3321o",
        "..o33333321o.",
        "..o3o3o3o2o..",
        "..o2o2o2o1o..",
        "...ooooooo..." };

    static void Bones(Canvas c, int size)
    {
        Dictionary<char, Color> letters = Letters(Bone);
        if (size == 0)
        {
            // The ribs of a big animal, half buried, with its skull in front
            c.Stroke(Bone, 1.6, 1.1, 14, 9, 22, 6, 31, 6, 39, 9, 45, 15);
            for (int i = 0; i < 5; i++)
            {
                double x = 19 + i * 5.2, top = 7 + Math.Abs(i - 1.5) * 0.7;
                c.Stroke(Bone, 1.2, 0.8, x, top, x + 3.4, top + 7, x + 2.6, top + 15, x - 0.6, 32);
            }
            c.Ellipse(9, 19, 7, 6, Bone);
            c.Polygon(Bone, delegate(double x, double y) { return 0.95 - (y - 20) * 0.08; }, 2, 20, 10, 21, 9, 28, 1.5, 28.5);
            c.Stroke(Bone, 1.5, 0.6, 12, 14, 15, 9, 13, 4, 9, 2);
            c.Stamp(5, 17, letters, ".oo.", "oooo", "oooo", ".oo.");
            c.Stamp(1, 26, letters, "o.......", "o3o3o3oo", "o2o2o2o.", ".o.o.o..");
        }
        else if (size == 1)
        {
            c.Stroke(Bone, 1.2, 1.2, 15, 14, 28, 11);
            c.Stamp(27, 8, letters, ".oo.", "o44o", "o33o", "o32o", ".oo.");
            c.Stamp(2, 4, letters, Skull);
        }
        else if (size == 2)
        {
            c.Stroke(Bone, 1.1, 1.1, 6, 14, 26, 9);
            c.Stroke(Bone, 1.1, 1.1, 7, 9, 25, 14);
            foreach (int[] end in new int[][] { new int[] { 3, 12 }, new int[] { 25, 6 }, new int[] { 4, 6 }, new int[] { 24, 12 } })
                c.Stamp(end[0], end[1], letters, ".oo.", "o43o", "o32o", ".oo.");
        }
        else if (size == 3) { c.Stamp(1, 4, letters, Skull); }
        else
        {
            for (int i = 0; i < 3; i++) c.Stroke(Bone, 1.1, 0.7, 3 + i * 4, 6 + i, 6 + i * 4, 10, 4 + i * 4, 16);
            c.Stroke(Bone, 1, 1, 1.5, 6, 13, 8);
        }
    }

    // A log lying on the ground, with the rings of the cut at the left
    static void Log(Canvas c, double left, double right, double y, double half)
    {
        c.Fill(delegate(double x, double v) { return x > left && x < right + Math.Sin(v * 2.1) * 1.3 && Math.Abs(v - y) <= half; },
            delegate(double x, double v) { return 0.55 - 0.45 * (v - y) / half - (Math.Sin(v * 2.4 + Math.Sin(x * 0.25) * 1.2) < -0.6 ? 0.25 : 0); }, Bark);
        c.Ellipse(left, y, half * 0.55, half, Heartwood);
        c.Fill(delegate(double x, double v) { return Math.Pow((x - left) / (half * 0.2), 2) + Math.Pow((v - y) / (half * 0.42), 2) <= 1; },
            delegate(double x, double v) { return 0.9; }, Heartwood);
    }

    static void Mushroom(Canvas c, double x, double ground, double height, double cap, Color[] p)
    {
        c.Stroke(Stalk, Math.Max(0.8, cap * 0.28), Math.Max(0.6, cap * 0.22), x, ground, x + 0.4, ground - height);
        double y = ground - height;
        c.Fill(delegate(double u, double v) { return v <= y + 1 && Math.Pow((u - x - 0.4) / cap, 2) + Math.Pow((v - y - 1) / (cap * 0.85), 2) <= 1; },
            delegate(double u, double v) { return 0.62 - 0.4 * (u - x) / cap - 0.35 * (v - y + cap * 0.4) / cap; }, p);
    }

    static void DeadWood(Canvas c, int size)
    {
        if (size == 0)
        {
            c.Stroke(Bark, 2.2, 0.8, 30, 20, 34, 11, 40, 7);
            c.Stroke(Bark, 1.1, 0.7, 34, 11, 32, 4);
            Log(c, 9, 45, 24, 7);
            Mushroom(c, 20, 18, 4, 3, RedCap); Mushroom(c, 25, 18, 2.5, 2.2, RedCap);
        }
        else if (size == 1) { c.Stroke(Bark, 1.2, 0.7, 20, 8, 24, 2); Log(c, 6, 29, 11, 4.4); }
        else if (size == 2)
        {
            c.Stroke(Bark, 1.7, 0.7, 2, 14, 11, 12, 20, 13, 30, 8);
            c.Stroke(Bark, 1.1, 0.6, 11, 12, 16, 5, 22, 3);
            c.Stroke(Bark, 0.9, 0.6, 20, 13, 27, 14);
        }
        else if (size == 3)
        {
            // A stump
            c.Polygon(Bark, delegate(double x, double y) { return 0.75 - (x - 3) * 0.05 - (Math.Sin(x * 2.2) < -0.5 ? 0.25 : 0); }, 3.5, 6, 12.5, 6, 13, 12, 15.5, 16.5, 0.5, 16.5, 3, 12);
            c.Ellipse(8, 6, 4.8, 2.2, Heartwood);
        }
        else { Mushroom(c, 6, 16, 7, 4.5, RedCap); Mushroom(c, 12, 16, 4, 2.6, RedCap); }
        if (size == 0 || size == 1) c.Cover(Moss, 1, 2, 0.15, 0.3);
    }

    static void Wheel(Canvas c, double x, double y, double radius)
    {
        c.Ellipse(x, y, radius, radius, Iron);
        c.Set((int)x, (int)y, Iron[0]);
        c.Set((int)x - 1, (int)y, Iron[4]);
    }

    static double Planks(double v, double width) { return v % width < 1 ? 0.05 : 0.6 + 0.25 * Math.Sin(Math.Floor(v / width) * 2.3); }

    static void MinerRelics(Canvas c, int size)
    {
        if (size == 0)
        {
            // A cart that was left full of stones
            c.Rock(17, 9, 7, 6, Stone); c.Rock(30, 9, 8, 6, Stone); c.Rock(24, 8, 6, 6, DarkStone);
            c.Polygon(Iron, delegate(double x, double y) { return 0.75 - (x - 5) * 0.014 - (y - 11) * 0.015 - ((int)x % 11 == 7 ? 0.3 : 0); }, 5, 12, 43, 12, 38, 27, 10, 27);
            c.Polygon(Rust, delegate(double x, double y) { return 0.8 - (y - 10) * 0.2; }, 3.5, 10, 44.5, 10, 44.5, 13, 3.5, 13);
            Wheel(c, 14, 27.5, 4); Wheel(c, 34, 27.5, 4);
        }
        else if (size == 1)
        {
            // A broken crate
            c.Polygon(Plank, delegate(double x, double y) { return Planks(y, 4); }, 3, 3, 17, 3, 17, 16.5, 3, 16.5);
            c.Stroke(Plank, 1.1, 1.1, 4, 15, 16, 4.5);
            c.Polygon(Plank, delegate(double x, double y) { return 0.7; }, 17, 13, 29, 10, 30, 12.5, 18, 16);
            c.Rock(24, 15, 4, 2.5, Stone);
        }
        else if (size == 2)
        {
            // A shovel in a heap of earth
            c.Stroke(Plank, 1, 1, 19, 11, 27, 1.5);
            c.Rock(14, 16, 12, 6, Earth); c.Rock(22, 16, 7, 4, Earth);
            c.Rock(8, 14, 3, 2.4, Stone);
        }
        else if (size == 3)
        {
            // A barrel
            c.Fill(delegate(double x, double y) { return y > 2.5 && Math.Abs(x - 8) <= 5 + 1.2 * Math.Sin((y - 2.5) / 13.5 * Math.PI); },
                delegate(double x, double y) { return Planks(x, 3) - (x - 8) * 0.04; }, Plank);
            for (int x = 2; x < 14; x++) foreach (int y in new int[] { 5, 12 }) if (!c.IsEmpty(x, y)) c.Set(x, y, x < 7 ? Iron[4] : Iron[2]);
        }
        else
        {
            // A pickaxe without an owner
            c.Stroke(Plank, 1, 1, 4, 15, 11, 5);
            c.Stroke(Iron, 1.2, 0.6, 10, 5, 5, 3, 1.5, 5);
            c.Stroke(Iron, 1.2, 0.6, 10, 5, 13.5, 8, 13.5, 12);
        }
    }

    static void FungalRocks(Canvas c, int size)
    {
        if (size == 0)
        {
            Mushroom(c, 15, 24, 14, 8, Cap); Mushroom(c, 33, 26, 10, 6.5, Cap);
            Rocks(c, 0, MudRock); Mushroom(c, 25, 28, 9, 6, Cap); Mushroom(c, 6, 32, 6, 4, Cap); Mushroom(c, 42, 32, 5, 3.4, Cap);
        }
        else if (size == 1) { Rocks(c, 1, MudRock); Mushroom(c, 8, 16, 8, 4.5, Cap); Mushroom(c, 24, 16, 6, 3.6, Cap); }
        else if (size == 2) { Mushroom(c, 7, 16, 7, 5, Cap); Mushroom(c, 25, 16, 8, 5, Cap); Mushroom(c, 16, 16, 5, 3.5, Cap); }
        else if (size == 3) { Mushroom(c, 6, 16, 9, 4.6, Cap); Mushroom(c, 12, 16, 4, 2.6, Cap); }
        else { c.Rock(8, 13, 6, 4.5, MudRock); Mushroom(c, 9, 13, 4, 3.4, Cap); }
    }

    // In the order of their rows in the atlas
    static readonly Action<Canvas, int>[] Kinds = { MossyRocks, DeadWood, Rubble, GraniteRubble, Bones, SandstoneRocks, IceRocks, Crystals, MinerRelics, FungalRocks };

    // Where each size goes within the rows of its kind, and how big it is, in tiles
    static readonly Rectangle[] Cells = { new Rectangle(0, 0, 3, 2), new Rectangle(3, 0, 2, 1), new Rectangle(3, 1, 2, 1), new Rectangle(5, 0, 1, 1), new Rectangle(5, 1, 1, 1) };

    public static void Generate(string atlasPath, int firstRow, string previewPath)
    {
        const int Tile = 16;
        Bitmap old = new Bitmap(new MemoryStream(File.ReadAllBytes(atlasPath))); // a bitmap opened by path would lock the file
        int top = firstRow * Tile, height = Math.Max(old.Height, top + Kinds.Length * 2 * Tile);
        Bitmap atlas = new Bitmap(old.Width, height, PixelFormat.Format32bppArgb);
        for (int y = 0; y < old.Height; y++) for (int x = 0; x < old.Width; x++) atlas.SetPixel(x, y, old.GetPixel(x, y));

        for (int kind = 0; kind < Kinds.Length; kind++)
            for (int size = 0; size < Cells.Length; size++)
            {
                Rectangle cell = Cells[size];
                Canvas canvas = new Canvas(cell.Width * Tile, cell.Height * Tile, 1000 + kind * 37 + size * 11);
                Kinds[kind](canvas, size);
                for (int y = 0; y < canvas.H; y++)
                    for (int x = 0; x < canvas.W; x++)
                        atlas.SetPixel(cell.X * Tile + x, top + (kind * 2 + cell.Y) * Tile + y, canvas.Pixels[x, y]);
            }
        atlas.Save(atlasPath, ImageFormat.Png);
        if (previewPath == "") return;

        // Two columns of kinds
        const int Scale = 5;
        int half = Kinds.Length / 2 * 2 * Tile;
        Bitmap preview = new Bitmap(atlas.Width * 2 * Scale, half * Scale);
        for (int y = 0; y < preview.Height; y++)
            for (int x = 0; x < preview.Width; x++)
            {
                int px = x / Scale, py = y / Scale;
                Color c = atlas.GetPixel(px % atlas.Width, top + py + (px >= atlas.Width ? half : 0));
                preview.SetPixel(x, y, c.A == 0 ? Color.FromArgb(120, 170, 205) : c);
            }
        preview.Save(previewPath, ImageFormat.Png);
    }
}
'@

$atlasPath = Join-Path (Resolve-Path $ContentDir).Path 'atlas.png'
[DecorationArt]::Generate($atlasPath, 23, $Preview)
