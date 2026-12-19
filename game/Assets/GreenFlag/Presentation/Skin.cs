using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using GreenFlag.View;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// The browser slice's look, painted on a UI Toolkit PaintSurface (board Q174; it was OnGUI before), for the race HUD,
    /// qualifying and the tips (MenuView styles the menus with the same colours and fonts): its four fonts (Saira
    /// Condensed for headings and buttons, IBM Plex Sans for text, IBM Plex Mono for numbers and small labels, VT323 for the
    /// dash LCDs), its colours, rounded panels and outlines, the dash modules with their yellow plates and bevel, LCD readouts,
    /// the 8x8 pixel icons and the dark buttons and chips. Everything is drawn from code: the only assets are the fonts under
    /// Resources/GreenFlag/Fonts. Sizes are pixels already multiplied by the caller's scale.
    /// </summary>
    public static class Skin
    {
        public enum F { Display, DisplayBold, DisplaySemi, Body, BodyBold, Mono, MonoMed, Lcd }

        // ------------------------------------------------------------------ colours (the slice's :root)

        public static readonly Color Bg = Hex("#0a0e18"), Panel2 = Hex("#121a2c"), Panel3 = Hex("#1a2440"), LineC = Hex("#26304a"),
            Ink = Hex("#eef1f7"), Muted = Hex("#98a2b8"), Accent = Hex("#6ea8ff"), Amber = Hex("#e9b52f"), Green = Hex("#2fb36a"),
            Red = Hex("#e5484d"), Orange = Hex("#f08a24"), ComboBlue = Hex("#36c5ff"), FocusBlue = Hex("#7fd4ff"),
            Card = Hex("#f4f5f8"), CardInk = Hex("#121722"), CardMuted = Hex("#5b6476"), CardChip = Hex("#e3e6ee"), CardChipInk = Hex("#3a4152"),
            OddsHi = Hex("#178a4c"), OddsMid = Hex("#a37800"), OddsLo = Hex("#c62b2b"),
            Dash = Hex("#161b26"), Dash2 = Hex("#1d2432"), ModEdge = Hex("#2c3546"), Bevel = new Color(1, 1, 1, 0.13f),
            Lcd = Hex("#0d1a12"), LcdInk = Hex("#a6ff6b"), LcdGhost = new Color(0.65f, 1f, 0.42f, 0.09f),
            Plate = Hex("#e9b52f"), PlateInk = Hex("#1a1300"), PlateShadow = Hex("#6b4d00"), GreenInk = Hex("#04150b");

        public static Color Hex(string h, float a = 1)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            c.a = a;
            return c;
        }

        public static Color A(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);
        public static Color C(GreenFlag.View.Rgb c) => new Color(c.R, c.G, c.B, c.A);
        public static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);

        // ------------------------------------------------------------------ fonts and text

        static readonly string[] FontFiles = { "Saira-ExtraBold", "Saira-Bold", "Saira-SemiBold", "PlexSans-Regular", "PlexSans-SemiBold", "PlexMono-Regular", "PlexMono-Medium", "VT323-Regular" };
        static readonly UnityEngine.Font[] fonts = new UnityEngine.Font[FontFiles.Length];
        static readonly StyleFontDefinition[] fontDefs = new StyleFontDefinition[FontFiles.Length];
        static readonly float[] lineK = new float[FontFiles.Length];
        static readonly bool[] defMade = new bool[FontFiles.Length];
        static bool fontsTried;

        public static UnityEngine.Font FontOf(F f)
        {
            if (!fontsTried)
            {
                fontsTried = true;
                for (int i = 0; i < FontFiles.Length; i++) fonts[i] = Resources.Load<UnityEngine.Font>("GreenFlag/Fonts/" + FontFiles[i]);
            }
            return fonts[(int)f];
        }

        static UnityEngine.Font Face(F f) => FontOf(f) ?? UiRoot.Fallback;

        static StyleFontDefinition Def(F f)
        {
            int i = (int)f;
            if (!defMade[i]) { fontDefs[i] = UiRoot.FontDef(f); defMade[i] = true; }
            return fontDefs[i];
        }

        // Text is measured from the font's own advances (asked once per character at 64 px and scaled, as TextCore scales its
        // glyphs), so the HUD's boxes fit the words the Labels draw, and wrapped text is broken into lines here, so Height and
        // Text agree on where the lines break.
        const int MeasurePx = 64;
        static readonly Dictionary<int, float> advance = new Dictionary<int, float>();

        static float Advance(F f, char ch)
        {
            int key = ((int)f << 16) | ch;
            if (advance.TryGetValue(key, out var a)) return a;
            var font = Face(f);
            a = MeasurePx * 0.55f;
            if (font != null)
            {
                font.RequestCharactersInTexture(ch.ToString(), MeasurePx, FontStyle.Normal);
                if (font.GetCharacterInfo(ch, out var ci, MeasurePx, FontStyle.Normal)) a = ci.advance;
                else if (ch == ' ') a = MeasurePx * 0.25f;
            }
            advance[key] = a;
            return a;
        }

        /// <summary>One line's height as a share of the font size (from the font's own line height, about 1.3).</summary>
        static float LineK(F f)
        {
            int i = (int)f;
            if (lineK[i] > 0) return lineK[i];
            var font = Face(f);
            float k = 1.3f;
            if (font != null && font.fontSize > 0 && font.lineHeight > 0) k = Mathf.Clamp(font.lineHeight / (float)font.fontSize, 1.0f, 1.6f);
            return lineK[i] = k;
        }

        /// <summary>Multiplies the alpha of everything drawn (a faded or dragged card). Reset it to 1 after use.</summary>
        public static float Fade = 1;

        /// <summary>Draws text. Display faces are upper case as on the slice. With wrap, the text breaks into lines across the box.</summary>
        public static void Text(Rect r, string s, F f, float px, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool wrap = false)
        {
            c.a *= Fade;
            var p = PaintSurface.Current;
            if (p == null || string.IsNullOrEmpty(s) || c.a <= 0.001f || r.width <= 0 || r.height <= 0) return;
            px = Mathf.Max(7, Mathf.Round(px));
            s = Up(s, f);
            if (wrap) s = Wrap(s, f, px, r.width);
            p.Text(r, s, Face(f), Def(f), px, c, a);
        }

        /// <summary>
        /// Wrapped text that must stay inside r (a card's rules text above its footer): the size steps down by half a pixel to
        /// minPx until it fits, then the last line that fits ends in an ellipsis.
        /// </summary>
        public static void TextFit(Rect r, string s, F f, float px, float minPx, Color c, TextAnchor a = TextAnchor.UpperCenter)
        {
            if (string.IsNullOrEmpty(s) || r.height <= 0) return;
            float p = px;
            while (p > minPx && Height(s, f, p, r.width) > r.height + 0.5f) p -= 0.5f;
            if (Height(s, f, p, r.width) > r.height + 0.5f)
            {
                // drop words from the end until the rest and an ellipsis fit
                var words = s.Split(' ');
                int n = words.Length;
                string t = s;
                while (n > 1)
                {
                    n--;
                    t = string.Join(" ", words, 0, n).TrimEnd(',', '.', ';', ':') + "…";
                    if (Height(t, f, p, r.width) <= r.height + 0.5f) break;
                }
                s = t;
            }
            Text(r, s, f, p, c, a, true);
        }

        public static string Up(string s, F f) => f <= F.DisplaySemi && s != null ? s.ToUpperInvariant() : s;

        static float LineWidth(string s, int from, int to, F f, float px)
        {
            float w = 0;
            for (int i = from; i < to; i++) w += Advance(f, s[i]);
            return w * px / MeasurePx;
        }

        public static float Width(string s, F f, float px)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            px = Mathf.Max(7, Mathf.Round(px));
            s = Up(s, f);
            float best = 0;
            int start = 0;
            for (int i = 0; i <= s.Length; i++)
                if (i == s.Length || s[i] == '\n') { best = Mathf.Max(best, LineWidth(s, start, i, f, px)); start = i + 1; }
            return Mathf.Ceil(best) + 1;
        }

        public static float Height(string s, F f, float px, float w)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            px = Mathf.Max(7, Mathf.Round(px));
            int lines = 1;
            string wrapped = Wrap(Up(s, f), f, px, w);
            for (int i = 0; i < wrapped.Length; i++) if (wrapped[i] == '\n') lines++;
            return Mathf.Ceil(lines * px * LineK(f));
        }

        static readonly System.Text.StringBuilder wrapSb = new System.Text.StringBuilder();
        static string wrapIn, wrapOut;
        static F wrapF;
        static float wrapPx, wrapW;

        /// <summary>Breaks text into lines no wider than w at the spaces (a word longer than a line stays whole).</summary>
        static string Wrap(string s, F f, float px, float w)
        {
            if (ReferenceEquals(s, wrapIn) && f == wrapF && px == wrapPx && w == wrapW) return wrapOut;
            var sb = wrapSb;
            sb.Clear();
            int lineStart = 0;      // where the current output line starts in sb
            float lineW = 0, space = Advance(f, ' ') * px / MeasurePx;
            int i = 0;
            while (i < s.Length)
            {
                if (s[i] == '\n') { sb.Append('\n'); lineStart = sb.Length; lineW = 0; i++; continue; }
                int j = i;
                while (j < s.Length && s[j] != ' ' && s[j] != '\n') j++;
                float ww = LineWidth(s, i, j, f, px);
                if (sb.Length > lineStart && lineW + space + ww > w) { sb.Append('\n'); lineStart = sb.Length; lineW = 0; }
                else if (sb.Length > lineStart) { sb.Append(' '); lineW += space; }
                sb.Append(s, i, j - i);
                lineW += ww;
                i = j;
                while (i < s.Length && s[i] == ' ') i++;
            }
            wrapIn = s; wrapF = f; wrapPx = px; wrapW = w;
            return wrapOut = sb.ToString();
        }

        // ------------------------------------------------------------------ shapes (built as meshes on the PaintSurface)

        static readonly List<Vector2> pts = new List<Vector2>(), pts2 = new List<Vector2>();
        static readonly List<Color> cols = new List<Color>();

        /// <summary>The outline of a rounded rectangle, clockwise from the top left corner's start.</summary>
        static void RoundRect(List<Vector2> into, Rect r, float radius)
        {
            into.Clear();
            radius = Mathf.Clamp(radius, 0, Mathf.Min(r.width, r.height) / 2);
            if (radius <= 0.5f)
            {
                into.Add(new Vector2(r.xMin, r.yMin)); into.Add(new Vector2(r.xMax, r.yMin));
                into.Add(new Vector2(r.xMax, r.yMax)); into.Add(new Vector2(r.xMin, r.yMax));
                return;
            }
            int seg = Mathf.Clamp(Mathf.CeilToInt(radius / 2.5f), 3, 10);
            // corner centres and the angle each corner's arc starts at (y down: 180 = left, 270 = up)
            Corner(into, new Vector2(r.xMin + radius, r.yMin + radius), radius, 180, seg);
            Corner(into, new Vector2(r.xMax - radius, r.yMin + radius), radius, 270, seg);
            Corner(into, new Vector2(r.xMax - radius, r.yMax - radius), radius, 0, seg);
            Corner(into, new Vector2(r.xMin + radius, r.yMax - radius), radius, 90, seg);
        }

        static void Corner(List<Vector2> into, Vector2 c, float radius, float startDeg, int seg)
        {
            for (int i = 0; i <= seg; i++)
            {
                float a = (startDeg + 90f * i / seg) * Mathf.Deg2Rad;
                into.Add(new Vector2(c.x + Mathf.Cos(a) * radius, c.y + Mathf.Sin(a) * radius));
            }
        }

        /// <summary>A filled rectangle, rounded when radius is above zero.</summary>
        public static void Fill(Rect r, Color c, float radius = 0)
        {
            c.a *= Fade;
            var p = PaintSurface.Current;
            if (p == null || c.a <= 0.001f || r.width <= 0 || r.height <= 0) return;
            RoundRect(pts, r, radius);
            cols.Clear();
            for (int i = 0; i < pts.Count; i++) cols.Add(c);
            p.Poly(pts, cols);
        }

        /// <summary>An outline inside the rectangle, rounded when radius is above zero.</summary>
        public static void Stroke(Rect r, Color c, float width, float radius = 0)
        {
            c.a *= Fade;
            var p = PaintSurface.Current;
            if (p == null || c.a <= 0.001f || width <= 0 || r.width <= 0 || r.height <= 0) return;
            width = Mathf.Min(width, Mathf.Min(r.width, r.height) / 2);
            RoundRect(pts, r, radius);
            var inner = new Rect(r.x + width, r.y + width, r.width - 2 * width, r.height - 2 * width);
            float ir = Mathf.Max(0, Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2) - width);
            // the inner outline needs as many points as the outer one: same corner steps, smaller radius
            if (radius > 0.5f && ir <= 0.01f) ir = 0.01f;
            if (pts.Count > 4) RoundRectSame(pts2, inner, ir, pts.Count);
            else RoundRect(pts2, inner, 0);
            if (pts2.Count != pts.Count) return;
            p.Band(pts, pts2, c);
        }

        /// <summary>A rounded rectangle outline with exactly n points (n from an outer RoundRect), for strokes.</summary>
        static void RoundRectSame(List<Vector2> into, Rect r, float radius, int n)
        {
            into.Clear();
            int seg = n / 4 - 1;
            if (seg < 1) return;
            Corner(into, new Vector2(r.xMin + radius, r.yMin + radius), radius, 180, seg);
            Corner(into, new Vector2(r.xMax - radius, r.yMin + radius), radius, 270, seg);
            Corner(into, new Vector2(r.xMax - radius, r.yMax - radius), radius, 0, seg);
            Corner(into, new Vector2(r.xMin + radius, r.yMax - radius), radius, 90, seg);
        }

        /// <summary>A vertical gradient from top to bottom colour (bottom reached at 'at' of the height), rounded.</summary>
        public static void Grad(Rect r, Color top, Color bottom, float radius = 0, float at = 1)
        {
            var p = PaintSurface.Current;
            if (p == null || r.width <= 0 || r.height <= 0) return;
            top.a *= Fade; bottom.a *= Fade;
            RoundRect(pts, r, radius);
            float span = Mathf.Max(0.01f, at) * r.height;
            // a gradient that ends part way down needs points where it ends, on both sides, or it would stretch to the bottom
            if (at < 0.99f) SplitAt(pts, r.y + span);
            cols.Clear();
            for (int i = 0; i < pts.Count; i++) cols.Add(Color.Lerp(top, bottom, Mathf.Clamp01((pts[i].y - r.y) / span)));
            p.Poly(pts, cols);
        }

        /// <summary>Adds a point wherever the outline crosses the line y (the outline stays convex).</summary>
        static void SplitAt(List<Vector2> poly, float y)
        {
            pts2.Clear();
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                pts2.Add(a);
                if ((a.y < y && b.y > y) || (a.y > y && b.y < y)) pts2.Add(Vector2.Lerp(a, b, (y - a.y) / (b.y - a.y)));
            }
            poly.Clear();
            poly.AddRange(pts2);
        }

        /// <summary>A soft drop shadow under a rounded box (a few widening translucent layers).</summary>
        public static void Shadow(Rect r, float radius, float s, float alpha = 0.45f, float dy = 4)
        {
            for (int i = 3; i >= 1; i--)
            {
                float g = i * 3 * s;
                Fill(new Rect(r.x - g, r.y - g + dy * s, r.width + 2 * g, r.height + 2 * g), new Color(0, 0, 0, alpha / (i * 2.2f)), radius + g);
            }
        }

        /// <summary>A line from a to b, for needles and ticks.</summary>
        public static void LineSeg(Vector2 a, Vector2 b, float width, Color c)
        {
            var p = PaintSurface.Current;
            var d = b - a;
            float len = d.magnitude;
            if (p == null || len < 0.01f) return;
            c.a *= Fade;
            var n = new Vector2(-d.y, d.x) / len * (width / 2);
            p.Quad(a + n, b + n, b - n, a - n, c, c, c, c);
        }

        /// <summary>A texture over a rectangle (uv: the part shown, 0..1 with y up), tinted.</summary>
        public static void Image(Rect r, Texture tex, Color tint, Rect? uv = null)
        {
            tint.a *= Fade;
            PaintSurface.Current?.Image(r, tex, uv ?? new Rect(0, 0, 1, 1), tint);
        }

        // ------------------------------------------------------------------ arcs (the live odds gauge, the beat clock dial)

        /// <summary>The live odds gauge's half ring: red on the left, amber, green on the right (40% and 70% breaks).</summary>
        public static void GaugeArc(Rect r)
        {
            var p = PaintSurface.Current;
            if (p == null) return;
            // as the old 256 x 136 texture: centre 8/136 above the bottom edge, outer radius 126/256 of the width, inner 80% of it
            var c = new Vector2(r.center.x, r.yMax - r.height * 8f / 136f);
            float ro = r.width * 126f / 256f, ri = ro * 0.8f, k = r.height / 136f / (r.width / 256f);
            ArcBand(c, ro, ri, k, 0f, 0.4f, Red);
            ArcBand(c, ro, ri, k, 0.4f, 0.7f, Amber);
            ArcBand(c, ro, ri, k, 0.7f, 1f, Green);
        }

        /// <summary>A piece of the upper half ring from t0 to t1 (0 = left end, 1 = right end); k squashes it vertically.</summary>
        static void ArcBand(Vector2 c, float ro, float ri, float k, float t0, float t1, Color col)
        {
            col.a *= Fade;
            int n = Mathf.Max(2, Mathf.CeilToInt((t1 - t0) * 40));
            pts.Clear(); pts2.Clear();
            for (int i = 0; i <= n; i++)
            {
                float t = Mathf.Lerp(t0, t1, i / (float)n), ang = Mathf.PI * (1 - t);
                pts.Add(new Vector2(c.x + Mathf.Cos(ang) * ro, c.y - Mathf.Sin(ang) * ro * k));
                pts2.Add(new Vector2(c.x + Mathf.Cos(ang) * ri, c.y - Mathf.Sin(ang) * ri * k));
            }
            PaintSurface.Current.Band(pts, pts2, col, false);
        }

        /// <summary>A thin ring (tinted with c) inside the rectangle.</summary>
        public static void Ring(Rect r, Color c)
        {
            var p = PaintSurface.Current;
            if (p == null) return;
            c.a *= Fade;
            if (c.a <= 0.001f) return;
            float rx = r.width / 2 * 63f / 64f, ry = r.height / 2 * 63f / 64f, w = 7f / 128f;
            var cen = r.center;
            const int n = 48;
            pts.Clear(); pts2.Clear();
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                pts.Add(new Vector2(cen.x + Mathf.Cos(a) * rx, cen.y + Mathf.Sin(a) * ry));
                pts2.Add(new Vector2(cen.x + Mathf.Cos(a) * (rx - w * r.width), cen.y + Mathf.Sin(a) * (ry - w * r.height)));
            }
            p.Band(pts, pts2, c);
        }
        // ------------------------------------------------------------------ the slice's 8x8 pixel icons (PX)

        static readonly Dictionary<string, string[]> Px = new Dictionary<string, string[]>
        {
            ["shape"] = new[] { "##......", ".##.....", "..##....", "...##...", "..##....", ".##.....", "##......", "........" },
            ["draft"] = new[] { ".######.", "........", "..######", "........", "#######.", "........", "...#####", "........" },
            ["pass"] = new[] { "#...#...", "##..##..", ".##..##.", "..##..##", "..##..##", ".##..##.", "##..##..", "#...#..." },
            ["defend"] = new[] { "########", "#......#", "#.####.#", "#.####.#", "#.####.#", ".#.##.#.", "..#..#..", "...##..." },
            ["car"] = new[] { "........", "..####..", ".#..#.#.", "########", "########", ".##..##.", ".##..##.", "........" },
            ["restart"] = new[] { "##......", "#######.", "#######.", "#######.", "##......", "#.......", "#.......", "#......." },
            ["pit"] = new[] { "...##...", "...##...", "..####..", "..#..#..", ".##..##.", ".######.", "##.##.##", "########" },
            ["crew"] = new[] { "..####..", ".#....#.", "#......#", "#......#", "##....##", "##....##", "##...#..", ".....##." },
            ["risk"] = new[] { ".######.", "########", "#..##..#", "#..##..#", "########", ".##..##.", ".######.", ".#.##.#." },
            ["combo"] = new[] { ".##.....", "#..#....", "#..###..", ".##..#..", "..#..##.", "..###..#", "....#..#", ".....##." },
            ["boost"] = new[] { "....###.", "...###..", "..###...", ".######.", "...###..", "..###...", ".##.....", "#......." },
            ["mom"] = new[] { "...##...", "..####..", ".##..##.", "##....##", "...##...", "..####..", ".##..##.", "##....##" },
            ["setup"] = new[] { ".....##.", "....#..#", "....#.##", "...###..", "..###...", ".###....", "###.....", "##......" },
            ["tune"] = new[] { ".#......", ".#...#..", "###..#..", ".#..###.", ".#...#..", ".#...#..", ".#...#..", "........" },
            ["heat"] = new[] { "...#....", "..##....", "..###.#.", ".#####..", ".######.", "###..###", "##....##", ".######." },
            ["tire"] = new[] { "..####..", ".#....#.", "#..##..#", "#.#..#.#", "#.#..#.#", "#..##..#", ".#....#.", "..####.." },
            ["wreck"] = new[] { "#..#..#.", ".#.#.#..", "..###...", "###.####", "..###...", ".#.#.#..", "#..#..#.", "........" },
            ["focus"] = new[] { "........", "..####..", ".#....#.", "#..##..#", "#..##..#", ".#....#.", "..####..", "........" },
            ["draw"] = new[] { ".####...", ".#..#...", ".#..#.#.", ".#..####", ".#..#.#.", ".####...", "........", "........" },
            ["charge"] = new[] { "...##...", "..####..", ".######.", "########", "########", ".######.", "..####..", "...##..." },
            ["cool"] = new[] { "...#....", ".#.#.#..", "..###...", "#######.", "..###...", ".#.#.#..", "...#....", "........" },
            ["speed"] = new[] { "........", "....#...", "....##..", "#######.", "#######.", "....##..", "....#...", "........" },
            ["slow"] = new[] { "...##...", "...##...", "...##...", "...##...", "########", ".######.", "..####..", "...##..." },
            ["pos"] = new[] { "...##...", "..####..", ".######.", "########", "...##...", "...##...", "...##...", "...##..." },
            ["clock"] = new[] { "..####..", ".#.#..#.", "#..#...#", "#..###.#", "#......#", "#......#", ".#....#.", "..####.." },
            ["shield"] = new[] { "########", "#......#", "#.####.#", "#.####.#", "#.####.#", ".#.##.#.", "..#..#..", "...##..." },
            // board Q189 art: the odds changers that had no icon (track rules, rival, stance, gear, difficulty)
            ["rules"] = new[] { "#.#.#...", ".#.#.#..", "#.#.#...", ".#.#.#..", "#.......", "#.......", "#.......", "#......." },
            ["rival"] = new[] { "#......#", "##....##", ".######.", "#.####.#", "#..##..#", "########", ".#.##.#.", "..####.." },
            ["stance"] = new[] { "...##...", "...##...", "########", ".######.", "..####..", ".##..##.", ".#....#.", "........" },
            ["gear"] = new[] { "..#..#..", ".######.", "###..###", ".#....#.", ".#....#.", "###..###", ".######.", "..#..#.." },
            ["diff"] = new[] { "........", "......#.", "......#.", "....#.#.", "....#.#.", "..#.#.#.", "..#.#.#.", "#.#.#.#." },
            ["lock"] = new[] { "..####..", ".#....#.", ".#....#.", "########", "###..###", "###..###", "########", "########" },
        };

        /// <summary>The icon names the slice uses for odds changers (MOD_INFO) where they differ from the key.</summary>
        public static string IconFor(string kind)
        {
            switch (kind)
            {
                case "dmg": return "wreck";
                case "block": return "shield";
                case "field": return "pos";
                case "drv": return "crew";
                default: return kind;
            }
        }

        /// <summary>Draws a pixel icon in colour c: one sharp square per lit pixel (runs merged), fitted square in r.</summary>
        public static void Icon(Rect r, string name, Color c)
        {
            var p = PaintSurface.Current;
            if (p == null || name == null || !Px.TryGetValue(name, out var rows)) return;
            c.a *= Fade;
            if (c.a <= 0.001f) return;
            float size = Mathf.Min(r.width, r.height), cell = size / 8, x0 = r.x + (r.width - size) / 2, y0 = r.y + (r.height - size) / 2;
            for (int y = 0; y < 8; y++)
            {
                string row = rows[y];
                int x = 0;
                while (x < 8)
                {
                    if (row[x] != '#') { x++; continue; }
                    int e = x;
                    while (e < 8 && row[e] == '#') e++;
                    float l = x0 + x * cell, t = y0 + y * cell, rr = x0 + e * cell, bb = t + cell;
                    p.Quad(new Vector2(l, t), new Vector2(rr, t), new Vector2(rr, bb), new Vector2(l, bb), c, c, c, c);
                    x = e;
                }
            }
        }

        // ------------------------------------------------------------------ dash pieces

        /// <summary>
        /// The 90s TV broadcast layer is on (board Q38): dash modules are glossy blue with a light edge and the plates turn red
        /// with white text, as the slice's look-tv. The race HUD sets it every frame; the menus leave it off.
        /// </summary>
        public static bool Glossy;

        /// <summary>The look the HUD art is painted in: the broadcast while the TV layer is on, Clean otherwise.</summary>
        public static UiTheme Theme => Glossy ? UiTheme.Broadcast : UiTheme.Clean;

        /// <summary>
        /// Draws a 9-slice image from UiArt over r (board Q189 art batch 2): the corners at their size times the HUD scale s, the
        /// edges and middle stretched. 'margin' (design pixels) is the image's transparent border for its shadow or glow: r is
        /// grown by it, so r itself is the box the piece frames.
        /// </summary>
        public static void Slice(Rect r, Slice9 s9, float s, float margin = 0, Color? tint = null)
        {
            if (s9 == null || PaintSurface.Current == null) return;
            if (margin > 0) r = r.Expand(margin * s);
            if (r.width <= 0 || r.height <= 0) return;
            var tex = Kit.Tex(s9.Tex);
            float k = s / s9.Density, W = s9.Tex.W, H = s9.Tex.H;
            float l = s9.L * k, rr = s9.R * k, t = s9.T * k, b = s9.B * k;
            // a box smaller than its corners squeezes them (the texture still maps edge to edge)
            if (l + rr > r.width) { float f = r.width / (l + rr); l *= f; rr *= f; }
            if (t + b > r.height) { float f = r.height / (t + b); t *= f; b *= f; }
            float x0 = r.xMin, x1 = r.xMin + l, x2 = r.xMax - rr, x3 = r.xMax;
            float y0 = r.yMin, y1 = r.yMin + t, y2 = r.yMax - b, y3 = r.yMax;
            float u1 = s9.L / W, u2 = 1 - s9.R / W, v1 = 1 - s9.T / H, v2 = s9.B / H;   // v is up: the top row is v = 1
            var tc = tint ?? Color.white;
            Part(x0, y0, x1, y1, 0, v1, u1, 1); Part(x1, y0, x2, y1, u1, v1, u2, 1); Part(x2, y0, x3, y1, u2, v1, 1, 1);
            Part(x0, y1, x1, y2, 0, v2, u1, v1); Part(x1, y1, x2, y2, u1, v2, u2, v1); Part(x2, y1, x3, y2, u2, v2, 1, v1);
            Part(x0, y2, x1, y3, 0, 0, u1, v2); Part(x1, y2, x2, y3, u1, 0, u2, v2); Part(x2, y2, x3, y3, u2, 0, 1, v2);

            void Part(float ax, float ay, float bx, float by, float ua, float va, float ub, float vb)
            {
                if (bx - ax <= 0.01f || by - ay <= 0.01f || ub - ua <= 0 || vb - va <= 0) return;
                Image(new Rect(ax, ay, bx - ax, by - ay), tex, tc, new Rect(ua, va, ub - ua, vb - va));
            }
        }

        /// <summary>A whole image over r (an ArtTex from UiArt or the art kit), tinted.</summary>
        public static void Art(Rect r, ArtTex t, Color? tint = null) { if (t != null) Image(r, Kit.Tex(t), tint ?? Color.white); }

        /// <summary>
        /// A dash module (board Q189 art): a UiArt panel, glossy blue glass with a light edge and cut corners on the broadcast,
        /// the slice's dark dash in Clean, with its label plate on the top edge. 'edge' recolours the edge (a warning) and 'glow'
        /// adds a halo of it.
        /// </summary>
        public static void Module(Rect r, float s, string plate = null, string icon = null, Color? edge = null, bool glow = false)
        {
            Rgb? e = edge.HasValue ? new Rgb(edge.Value.r, edge.Value.g, edge.Value.b, 1) : (Rgb?)null;
            Slice(r, UiArt.Panel(Theme, e, glow, r.height > 130 * s), s, UiArt.PanelMargin);
            if (plate != null) PlateTab(r.x + 9 * s, r.y - 8 * s, plate, icon, s);
        }

        /// <summary>The label plate (eyebrow): slanted like a score bug, red with white text on the broadcast, the slice's yellow
        /// in Clean, or bg; an optional icon. Returns its width.</summary>
        public static float PlateTab(float x, float y, string text, string icon, float s, Color? bg = null, Color? ink = null)
        {
            float px = 12 * s, h = 17 * s, lean = 5 * s;
            float w = Width(text, F.Display, px) + (icon != null ? 14 * s : 0) + 12 * s + lean;
            var r = new Rect(x, y, w, h);
            Rgb? fill = bg.HasValue ? new Rgb(bg.Value.r, bg.Value.g, bg.Value.b, 1) : (Rgb?)null;
            Slice(r, UiArt.Plate(Theme, fill), s, UiArt.PlateMargin);
            var k = ink ?? (Glossy && !bg.HasValue ? Color.white : PlateInk);
            float tx = r.x + 6 * s + lean * 0.5f;
            if (icon != null) { Icon(new Rect(tx, r.y + 3.5f * s, 10 * s, 10 * s), icon, k); tx += 14 * s; }
            if (Glossy && !bg.HasValue) Text(new Rect(tx + 1 * s, r.y + 1 * s, r.xMax - tx, h), text, F.Display, px, new Color(0, 0, 0, 0.45f));
            Text(new Rect(tx, r.y, r.xMax - tx, h), text, F.Display, px, k);
            return w;
        }

        /// <summary>An LCD readout: dark green glass, faint 8s behind and bright green digits.</summary>
        public static void LcdBox(Rect r, string text, float px, float s, Color? ink = null, TextAnchor a = TextAnchor.MiddleCenter, string ghost = null)
        {
            Slice(r, UiArt.Lcd(Theme), s, UiArt.LcdMargin);
            var tr = new Rect(r.x + 6 * s, r.y, r.width - 12 * s, r.height);
            if (ghost == null && text != null) { var g = new char[text.Length]; for (int i = 0; i < g.Length; i++) g[i] = char.IsWhiteSpace(text[i]) ? ' ' : '8'; ghost = new string(g); }
            // shrink the digits until they fit the glass (a word like DRAW in a two-digit window)
            float fit = px;
            while (fit > 10 && Width(text ?? "", F.Lcd, fit) > tr.width) fit -= 2;
            if (Width(ghost, F.Lcd, fit) <= tr.width) Text(tr, ghost, F.Lcd, fit, LcdGhost, a);
            Text(tr, text, F.Lcd, fit, ink ?? LcdInk, a);
        }

        /// <summary>Segmented bar (Focus, Momentum, Heat): n cells, the first 'on' lit in c, a fraction of the next one too.</summary>
        public static void Cells(Rect r, int n, float filled, Color c, float s, Color? off = null)
        {
            float gap = 3 * s, w = (r.width - gap * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                var cr = new Rect(r.x + i * (w + gap), r.y, w, r.height);
                Fill(cr, off ?? new Color(1, 1, 1, 0.08f), 2 * s);
                float k = Mathf.Clamp01(filled - i);
                if (k > 0) Fill(new Rect(cr.x, cr.y, cr.width * k, cr.height), k < 1 ? A(c, 0.45f) : c, 2 * s);
                Fill(new Rect(cr.x, cr.y, cr.width, 1), new Color(0, 0, 0, 0.35f));
            }
        }

        // ------------------------------------------------------------------ buttons

        public enum B { Normal, Primary, On, Chip, ChipOn, Ghost, Danger, Dash }

        /// <summary>The pointer is over r (and the controller is not in charge of the screen).</summary>
        public static bool Hover(Rect r) => PaintSurface.Current != null && r.Contains(PaintSurface.Current.Mouse);

        /// <summary>Paints a button face without handling input (for buttons the HUD hit-tests itself).</summary>
        public static void ButtonFace(Rect r, string label, float s, B kind, bool enabled = true, string icon = null, Color? tint = null, bool hover = false, float px = 0)
        {
            bool tv = Glossy;
            Color ink;
            switch (kind)
            {
                case B.Primary: ink = GreenInk; break;
                case B.On: ink = Bg; break;
                case B.ChipOn: ink = tint.HasValue ? Ink : Bg; break;
                case B.Ghost: ink = Muted; break;
                case B.Chip: ink = tv ? Hex("#dce6ff") : Ink; break;
                default: ink = Ink; break;
            }
            Rgb? t = tint.HasValue ? new Rgb(tint.Value.r, tint.Value.g, tint.Value.b, 1) : (Rgb?)null;
            int cut = kind == B.Chip || kind == B.ChipOn ? 4 : 5;
            float fade0 = Fade;
            if (!enabled) Fade = fade0 * 0.5f;
            Slice(r, UiArt.Button(Theme, (UiButton)(int)kind, t, enabled && hover, cut), s, UiArt.ButtonMargin);
            Fade = fade0;
            if (!enabled) ink = A(ink, 0.45f);
            if (px <= 0) px = (kind == B.Chip || kind == B.ChipOn ? 13 : kind == B.Primary ? 18 : 15) * s;
            float tw = Width(label, F.DisplayBold, px), iw = icon != null ? px * 0.8f + 5 * s : 0;
            float x = r.x + (r.width - tw - iw) / 2;
            if (x < r.x + 6 * s) x = r.x + 6 * s;
            if (icon != null) { Icon(new Rect(x, r.center.y - px * 0.4f, px * 0.8f, px * 0.8f), icon, ink); x += iw; }
            Text(new Rect(x, r.y, r.xMax - x - 4 * s, r.height), label, F.DisplayBold, px, ink);
        }

        /// <summary>A clickable button in the slice's style; true on click.</summary>
        public static bool Button(Rect r, string label, float s, B kind = B.Normal, bool enabled = true, string icon = null, Color? tint = null, float px = 0)
        {
            ButtonFace(r, label, s, kind, enabled, icon, tint, enabled && Hover(r), px);
            return enabled && PaintSurface.Current != null && PaintSurface.Current.Clicked(r);
        }

        /// <summary>A panel as on the menus: #121a2c, a 1px #26304a edge, 6px corners (edge colour optional).</summary>
        public static void PanelBox(Rect r, float s, Color? edge = null, Color? fill = null)
        {
            if (fill.HasValue) { Fill(r, fill.Value, 6 * s); Stroke(r, edge ?? LineC, Mathf.Max(1, s), 6 * s); return; }
            Rgb? e = edge.HasValue ? new Rgb(edge.Value.r, edge.Value.g, edge.Value.b, 1) : (Rgb?)null;
            Slice(r, UiArt.Panel(Theme, e), s, UiArt.PanelMargin);
        }

        /// <summary>A small coloured tag (rung, sponsor ask, rival...) with dark or white text; returns its width.</summary>
        public static float Tag(float x, float y, string text, Color bg, Color ink, float s, float px = 11)
        {
            float w = Width(text, F.Display, px * s) + 12 * s, h = (px + 6) * s;
            Fill(new Rect(x, y, w, h), bg, 2 * s);
            Text(new Rect(x + 6 * s, y, w - 6 * s, h), text, F.Display, px * s, ink);
            return w;
        }
    }

    public static class RectExt
    {
        /// <summary>The rectangle grown by d on every side.</summary>
        public static Rect Expand(this Rect r, float d) => new Rect(r.x - d, r.y - d, r.width + 2 * d, r.height + 2 * d);
    }
}
