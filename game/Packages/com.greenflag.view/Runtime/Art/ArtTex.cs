using System;

namespace GreenFlag.View
{
    /// <summary>
    /// A small RGBA image the art code paints into (roadmap step 45). Row 0 is the bottom row, as in the engine's textures, so
    /// the engine uploads the bytes as they are. Everything is drawn in code, so the art needs no image files and the harness can
    /// render exactly what the engine shows.
    /// </summary>
    public sealed class ArtTex
    {
        public readonly int W, H;
        public readonly byte[] Px;
        /// <summary>Smooth (bilinear) or blocky (point) sampling, and whether it repeats past 0-1.</summary>
        public bool Smooth = true, Repeat = true;
        /// <summary>True when some pixels are cut out (alpha below half): the engine draws it alpha-tested.</summary>
        public bool Cutout;
        public string Name;

        public ArtTex(string name, int w, int h, Rgb fill)
        {
            Name = name; W = w; H = h; Px = new byte[w * h * 4];
            Fill(fill);
        }

        static byte B(float f) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(f * 255)));

        public void Fill(Rgb c) => Rect(0, 0, W, H, c);

        public void Set(int x, int y, Rgb c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int i = (y * W + x) * 4;
            if (c.A >= 0.999f) { Px[i] = B(c.R); Px[i + 1] = B(c.G); Px[i + 2] = B(c.B); Px[i + 3] = 255; return; }
            float a = c.A, ia = 1 - a;
            Px[i] = B(Px[i] / 255f * ia + c.R * a); Px[i + 1] = B(Px[i + 1] / 255f * ia + c.G * a); Px[i + 2] = B(Px[i + 2] / 255f * ia + c.B * a);
            Px[i + 3] = B(Math.Max(Px[i + 3] / 255f, a));
        }

        /// <summary>Replaces the pixel, alpha included (for cut-out holes).</summary>
        public void Put(int x, int y, Rgb c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int i = (y * W + x) * 4;
            Px[i] = B(c.R); Px[i + 1] = B(c.G); Px[i + 2] = B(c.B); Px[i + 3] = B(c.A);
        }

        public Rgb Get(int x, int y)
        {
            x = Math.Max(0, Math.Min(W - 1, x)); y = Math.Max(0, Math.Min(H - 1, y));
            int i = (y * W + x) * 4;
            return new Rgb(Px[i] / 255f, Px[i + 1] / 255f, Px[i + 2] / 255f, Px[i + 3] / 255f);
        }

        /// <summary>A filled rectangle; x, y is the bottom-left corner.</summary>
        public void Rect(int x, int y, int w, int h, Rgb c)
        {
            for (int j = Math.Max(0, y); j < Math.Min(H, y + h); j++)
                for (int i = Math.Max(0, x); i < Math.Min(W, x + w); i++) Set(i, j, c);
        }

        /// <summary>A rectangle outline t pixels thick.</summary>
        public void Frame(int x, int y, int w, int h, int t, Rgb c)
        {
            Rect(x, y, w, t, c); Rect(x, y + h - t, w, t, c); Rect(x, y, t, h, c); Rect(x + w - t, y, t, h, c);
        }

        /// <summary>A filled convex or concave polygon (even-odd), points in pixels.</summary>
        public void Poly(Rgb c, params (double x, double y)[] pts)
        {
            double y0 = double.MaxValue, y1 = double.MinValue;
            foreach (var p in pts) { y0 = Math.Min(y0, p.y); y1 = Math.Max(y1, p.y); }
            var xs = new System.Collections.Generic.List<double>();
            for (int y = Math.Max(0, (int)Math.Floor(y0)); y <= Math.Min(H - 1, (int)Math.Ceiling(y1)); y++)
            {
                double sy = y + 0.5; xs.Clear();
                for (int i = 0; i < pts.Length; i++)
                {
                    var a = pts[i]; var b = pts[(i + 1) % pts.Length];
                    if ((a.y <= sy && b.y > sy) || (b.y <= sy && a.y > sy)) xs.Add(a.x + (sy - a.y) / (b.y - a.y) * (b.x - a.x));
                }
                xs.Sort();
                for (int k = 0; k + 1 < xs.Count; k += 2)
                    for (int x = Math.Max(0, (int)Math.Round(xs[k])); x < Math.Min(W, (int)Math.Round(xs[k + 1])); x++) Set(x, y, c);
            }
        }

        public void Disc(double cx, double cy, double r, Rgb c)
        {
            for (int y = (int)(cy - r - 1); y <= (int)(cy + r + 1); y++)
                for (int x = (int)(cx - r - 1); x <= (int)(cx + r + 1); x++)
                {
                    double dx = x + 0.5 - cx, dy = y + 0.5 - cy;
                    if (dx * dx + dy * dy <= r * r) Set(x, y, c);
                }
        }

        /// <summary>Adds value noise: each pixel moves toward black or white by up to amt (seeded, so the art never changes).</summary>
        public void Grain(float amt, uint seed, int x0 = 0, int y0 = 0, int w = -1, int h = -1)
        {
            if (w < 0) w = W; if (h < 0) h = H;
            uint s = seed * 2654435761u + 1;
            for (int y = y0; y < Math.Min(H, y0 + h); y++)
                for (int x = x0; x < Math.Min(W, x0 + w); x++)
                {
                    s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                    float f = ((s & 0xffff) / 65535f * 2 - 1) * amt;
                    Set(x, y, Get(x, y).Shade(f));
                }
        }

        /// <summary>Copies another image in at x, y (alpha blended), optionally scaled by an integer.</summary>
        public void Blit(ArtTex src, int x, int y, int scale = 1)
        {
            for (int j = 0; j < src.H * scale; j++)
                for (int i = 0; i < src.W * scale; i++)
                {
                    var c = src.Get(i / scale, j / scale);
                    if (c.A > 0) Set(x + i, y + j, c);
                }
        }

        /// <summary>The colour at a texture coordinate, sampled the way the engine will (point or bilinear, repeat or clamp).</summary>
        public Rgb Sample(double u, double v)
        {
            if (Repeat) { u -= Math.Floor(u); v -= Math.Floor(v); }
            else { u = Math.Max(0, Math.Min(1, u)); v = Math.Max(0, Math.Min(1, v)); }
            if (!Smooth) return Get((int)(u * W), (int)(v * H));
            double fx = u * W - 0.5, fy = v * H - 0.5;
            int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
            float tx = (float)(fx - x0), ty = (float)(fy - y0);
            Rgb a = Wrap(x0, y0), b = Wrap(x0 + 1, y0), c = Wrap(x0, y0 + 1), d = Wrap(x0 + 1, y0 + 1);
            Rgb Lerp(Rgb p, Rgb q, float t) => new Rgb(p.R + (q.R - p.R) * t, p.G + (q.G - p.G) * t, p.B + (q.B - p.B) * t, p.A + (q.A - p.A) * t);
            return Lerp(Lerp(a, b, tx), Lerp(c, d, tx), ty);
        }

        Rgb Wrap(int x, int y)
        {
            if (Repeat) { x = ((x % W) + W) % W; y = ((y % H) + H) % H; }
            return Get(x, y);
        }

        // ---- text: a 5x7 pixel font, enough for car numbers, sponsor boards and the broadcast bug ----

        /// <summary>Draws text with its bottom-left at x, y; each font pixel is scale pixels. Returns the width drawn.</summary>
        public int Text(string s, int x, int y, int scale, Rgb c, bool italic = false)
        {
            int cx = x;
            foreach (char ch0 in s.ToUpperInvariant())
            {
                var g = Font.Glyph(ch0);
                for (int row = 0; row < 7; row++)
                {
                    int shear = italic ? (row * scale) / 3 : 0;
                    for (int col = 0; col < 5; col++)
                        if (g[row][col] == '#') Rect(cx + col * scale + shear, y + (6 - row) * scale, scale, scale, c);
                }
                cx += 6 * scale;
            }
            return cx - x - scale;
        }

        public static int TextWidth(string s, int scale) => Math.Max(0, s.Length * 6 * scale - scale);

        /// <summary>Text centred in a box, scaled as large as fits (at most maxScale).</summary>
        public void TextFit(string s, int x, int y, int w, int h, Rgb c, int maxScale = 8, bool italic = false)
        {
            int sc = maxScale;
            while (sc > 1 && (TextWidth(s, sc) + (italic ? 7 * sc / 3 : 0) > w || 7 * sc > h)) sc--;
            Text(s, x + (w - TextWidth(s, sc)) / 2, y + (h - 7 * sc) / 2, sc, c, italic);
        }

        /// <summary>Text with a one-pixel-per-scale outline, for numbers that must read on any paint.</summary>
        public void TextOutlined(string s, int x, int y, int scale, Rgb fill, Rgb edge, bool italic = false)
        {
            int o = Math.Max(1, scale / 2);
            for (int dy = -o; dy <= o; dy += o)
                for (int dx = -o; dx <= o; dx += o)
                    if (dx != 0 || dy != 0) Text(s, x + dx, y + dy, scale, edge, italic);
            Text(s, x, y, scale, fill, italic);
        }

        static class Font
        {
            static readonly System.Collections.Generic.Dictionary<char, string[]> G = new System.Collections.Generic.Dictionary<char, string[]>();
            static readonly string[] Blank = { ".....", ".....", ".....", ".....", ".....", ".....", "....." };

            public static string[] Glyph(char c) => G.TryGetValue(c, out var g) ? g : Blank;

            static void D(char c, string rows) => G[c] = rows.Split('|');

            static Font()
            {
                D('0', ".###.|#...#|#..##|#.#.#|##..#|#...#|.###."); D('1', "..#..|.##..|..#..|..#..|..#..|..#..|.###.");
                D('2', ".###.|#...#|....#|..##.|.#...|#....|#####"); D('3', "####.|....#|....#|.###.|....#|....#|####.");
                D('4', "...#.|..##.|.#.#.|#..#.|#####|...#.|...#."); D('5', "#####|#....|####.|....#|....#|#...#|.###.");
                D('6', "..##.|.#...|#....|####.|#...#|#...#|.###."); D('7', "#####|....#|...#.|..#..|.#...|.#...|.#...");
                D('8', ".###.|#...#|#...#|.###.|#...#|#...#|.###."); D('9', ".###.|#...#|#...#|.####|....#|...#.|.##..");
                D('A', ".###.|#...#|#...#|#####|#...#|#...#|#...#"); D('B', "####.|#...#|#...#|####.|#...#|#...#|####.");
                D('C', ".###.|#...#|#....|#....|#....|#...#|.###."); D('D', "####.|#...#|#...#|#...#|#...#|#...#|####.");
                D('E', "#####|#....|#....|####.|#....|#....|#####"); D('F', "#####|#....|#....|####.|#....|#....|#....");
                D('G', ".###.|#...#|#....|#.###|#...#|#...#|.####"); D('H', "#...#|#...#|#...#|#####|#...#|#...#|#...#");
                D('I', ".###.|..#..|..#..|..#..|..#..|..#..|.###."); D('J', "..###|...#.|...#.|...#.|...#.|#..#.|.##..");
                D('K', "#...#|#..#.|#.#..|##...|#.#..|#..#.|#...#"); D('L', "#....|#....|#....|#....|#....|#....|#####");
                D('M', "#...#|##.##|#.#.#|#.#.#|#...#|#...#|#...#"); D('N', "#...#|#...#|##..#|#.#.#|#..##|#...#|#...#");
                D('O', ".###.|#...#|#...#|#...#|#...#|#...#|.###."); D('P', "####.|#...#|#...#|####.|#....|#....|#....");
                D('Q', ".###.|#...#|#...#|#...#|#.#.#|#..#.|.##.#"); D('R', "####.|#...#|#...#|####.|#.#..|#..#.|#...#");
                D('S', ".####|#....|#....|.###.|....#|....#|####."); D('T', "#####|..#..|..#..|..#..|..#..|..#..|..#..");
                D('U', "#...#|#...#|#...#|#...#|#...#|#...#|.###."); D('V', "#...#|#...#|#...#|#...#|#...#|.#.#.|..#..");
                D('W', "#...#|#...#|#...#|#.#.#|#.#.#|#.#.#|.#.#."); D('X', "#...#|#...#|.#.#.|..#..|.#.#.|#...#|#...#");
                D('Y', "#...#|#...#|.#.#.|..#..|..#..|..#..|..#.."); D('Z', "#####|....#|...#.|..#..|.#...|#....|#####");
                D('-', ".....|.....|.....|.###.|.....|.....|....."); D('.', ".....|.....|.....|.....|.....|.##..|.##..");
                D('&', ".##..|#..#.|#.#..|.#...|#.#.#|#..#.|.##.#"); D('\'', "..#..|..#..|.#...|.....|.....|.....|.....");
                D('!', "..#..|..#..|..#..|..#..|..#..|.....|..#.."); D('/', "....#|....#|...#.|..#..|.#...|#....|#....");
                D('#', ".#.#.|.#.#.|#####|.#.#.|#####|.#.#.|.#.#."); D('*', ".....|..#..|#.#.#|.###.|#.#.#|..#..|.....");
                D(':', ".....|.##..|.##..|.....|.##..|.##..|.....");
            }
        }
    }
}
