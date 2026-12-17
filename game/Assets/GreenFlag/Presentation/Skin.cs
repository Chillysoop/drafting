using System.Collections.Generic;
using UnityEngine;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// The browser slice's look for immediate-mode GUI, shared by the race HUD, the menus and qualifying: its four fonts (Saira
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

        static readonly Dictionary<long, GUIStyle> styles = new Dictionary<long, GUIStyle>();

        /// <summary>A label style for a font, size, alignment and wrap, shared and cached; the colour is set on every call.</summary>
        public static GUIStyle St(F f, float px, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool wrap = false)
        {
            int size = Mathf.Max(7, Mathf.RoundToInt(px));
            long key = (long)f | ((long)size << 4) | ((long)a << 16) | (wrap ? 1L << 24 : 0);
            if (!styles.TryGetValue(key, out var st))
            {
                st = new GUIStyle(GUI.skin.label)
                {
                    font = FontOf(f), fontSize = size, fontStyle = FontOf(f) == null && f <= F.DisplaySemi ? FontStyle.Bold : FontStyle.Normal,
                    alignment = a, wordWrap = wrap, richText = false, clipping = TextClipping.Clip,
                    padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0), border = new RectOffset(0, 0, 0, 0),
                };
                st.normal.background = null; st.hover.background = null;
                styles[key] = st;
            }
            st.normal.textColor = st.hover.textColor = st.active.textColor = c;
            return st;
        }

        /// <summary>Draws text. Display faces are upper case as on the slice.</summary>
        public static void Text(Rect r, string s, F f, float px, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool wrap = false)
        {
            c.a *= Fade;
            if (string.IsNullOrEmpty(s) || c.a <= 0.001f) return;
            GUI.Label(r, Up(s, f), St(f, px, c, a, wrap));
        }

        public static string Up(string s, F f) => f <= F.DisplaySemi && s != null ? s.ToUpperInvariant() : s;

        public static float Width(string s, F f, float px) => string.IsNullOrEmpty(s) ? 0 : St(f, px, Color.white).CalcSize(new GUIContent(Up(s, f))).x;
        public static float Height(string s, F f, float px, float w) => string.IsNullOrEmpty(s) ? 0 : St(f, px, Color.white, TextAnchor.UpperLeft, true).CalcHeight(new GUIContent(Up(s, f)), w);

        // ------------------------------------------------------------------ shapes

        static bool Paint => Event.current.type == EventType.Repaint;

        /// <summary>Multiplies the alpha of everything drawn (a faded or dragged card). Reset it to 1 after use.</summary>
        public static float Fade = 1;

        /// <summary>A filled rectangle, rounded when radius is above zero.</summary>
        public static void Fill(Rect r, Color c, float radius = 0)
        {
            c.a *= Fade;
            if (!Paint || c.a <= 0.001f || r.width <= 0 || r.height <= 0) return;
            var old = GUI.color; GUI.color = Color.white;
            if (radius <= 0.5f) { GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); }
            else GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2));
            GUI.color = old;
        }

        /// <summary>An outline inside the rectangle, rounded when radius is above zero.</summary>
        public static void Stroke(Rect r, Color c, float width, float radius = 0)
        {
            c.a *= Fade;
            if (!Paint || c.a <= 0.001f || width <= 0 || r.width <= 0 || r.height <= 0) return;
            var old = GUI.color; GUI.color = Color.white;
            if (radius <= 0.5f)
            {
                GUI.color = c;
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, width), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x, r.yMax - width, r.width, width), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x, r.y + width, width, r.height - 2 * width), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.xMax - width, r.y + width, width, r.height - 2 * width), Texture2D.whiteTexture);
            }
            else GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, width, Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2));
            GUI.color = old;
        }

        static readonly Dictionary<string, Texture2D> grads = new Dictionary<string, Texture2D>();

        /// <summary>A vertical gradient from top to bottom colour (bottom reached at 'at' of the height), rounded.</summary>
        public static void Grad(Rect r, Color top, Color bottom, float radius = 0, float at = 1)
        {
            if (!Paint || r.width <= 0 || r.height <= 0) return;
            string key = ColorUtility.ToHtmlStringRGBA(top) + ColorUtility.ToHtmlStringRGBA(bottom) + at.ToString("F2");
            if (!grads.TryGetValue(key, out var tex) || tex == null)
            {
                const int n = 32;
                tex = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                for (int i = 0; i < n; i++) tex.SetPixel(0, n - 1 - i, Color.Lerp(top, bottom, Mathf.Clamp01(i / (n - 1f) / Mathf.Max(0.01f, at))));
                tex.Apply();
                grads[key] = tex;
            }
            var old = GUI.color; GUI.color = Color.white;
            GUI.DrawTexture(r, tex, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, Fade), 0, Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2));
            GUI.color = old;
        }

        /// <summary>A soft drop shadow under a rounded box (a few widening translucent layers).</summary>
        public static void Shadow(Rect r, float radius, float s, float alpha = 0.45f, float dy = 4)
        {
            if (!Paint) return;
            for (int i = 3; i >= 1; i--)
            {
                float g = i * 3 * s;
                Fill(new Rect(r.x - g, r.y - g + dy * s, r.width + 2 * g, r.height + 2 * g), new Color(0, 0, 0, alpha / (i * 2.2f)), radius + g);
            }
        }

        /// <summary>A line from a to b (rotated quad), for needles and ticks.</summary>
        public static void LineSeg(Vector2 a, Vector2 b, float width, Color c)
        {
            if (!Paint) return;
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            c.a *= Fade;
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(a.x, a.y - width / 2, len, width), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.matrix = m;
        }

        // ------------------------------------------------------------------ arcs (the live odds gauge, the beat clock dial)

        static Texture2D gaugeArc, ring;

        /// <summary>The live odds gauge's half ring: red on the left, amber, green on the right (40% and 70% breaks).</summary>
        public static void GaugeArc(Rect r)
        {
            if (!Paint) return;
            if (gaugeArc == null)
            {
                const int w = 256, h = 136;
                gaugeArc = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                float cx = w / 2f, cy = 8, ro = w / 2f - 2, ri = ro * 0.8f;
                var px = new Color[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(Mathf.Min(ro - d, d - ri) + 0.5f) * Mathf.Clamp01(dy + 0.5f);
                        float t = 1 - Mathf.Atan2(dy, dx) / Mathf.PI;   // 0 at the left end, 1 at the right
                        var c = t < 0.4f ? Red : t < 0.7f ? Amber : Green;
                        c.a = a;
                        px[y * w + x] = c;
                    }
                gaugeArc.SetPixels(px);
                gaugeArc.Apply();
            }
            var o = GUI.color; GUI.color = new Color(1, 1, 1, Fade);
            GUI.DrawTexture(r, gaugeArc, ScaleMode.StretchToFill, true);
            GUI.color = o;
        }

        /// <summary>A thin white ring (tinted with c).</summary>
        public static void Ring(Rect r, Color c)
        {
            if (!Paint) return;
            if (ring == null)
            {
                const int n = 128;
                ring = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                float cx = n / 2f, ro = n / 2f - 1, ri = ro - 7;
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cx, d = Mathf.Sqrt(dx * dx + dy * dy);
                        px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(ro - d, d - ri) + 0.5f));
                    }
                ring.SetPixels(px);
                ring.Apply();
            }
            c.a *= Fade;
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, ring, ScaleMode.StretchToFill, true);
            GUI.color = old;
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
            ["lock"] = new[] { "..####..", ".#....#.", ".#....#.", "########", "###..###", "###..###", "########", "########" },
        };

        static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();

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

        /// <summary>Draws a pixel icon in colour c (point filtered, so it stays crisp at any size).</summary>
        public static void Icon(Rect r, string name, Color c)
        {
            if (!Paint || name == null) return;
            if (!icons.TryGetValue(name, out var tex))
            {
                tex = null;
                if (Px.TryGetValue(name, out var rows))
                {
                    tex = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                    for (int y = 0; y < 8; y++)
                        for (int x = 0; x < 8; x++)
                            tex.SetPixel(x, 7 - y, rows[y][x] == '#' ? Color.white : new Color(1, 1, 1, 0));
                    tex.Apply();
                }
                icons[name] = tex;
            }
            if (tex == null) return;
            c.a *= Fade;
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit, true);
            GUI.color = old;
        }

        // ------------------------------------------------------------------ dash pieces

        /// <summary>
        /// The 90s TV broadcast layer is on (board Q38): dash modules are glossy blue with a light edge and the plates turn red
        /// with white text, as the slice's look-tv. The race HUD sets it every frame; the menus leave it off.
        /// </summary>
        public static bool Glossy;

        /// <summary>A dash module: the dark gradient box with its 2px edge, top bevel and a yellow plate on the top edge.</summary>
        public static void Module(Rect r, float s, string plate = null, string icon = null, Color? edge = null, bool glow = false)
        {
            Shadow(r, 7 * s, s, 0.35f, 3);
            if (Glossy)
            {
                var top = new Rect(r.x, r.y, r.width, r.height * 0.5f);
                Grad(top, C(GreenFlag.View.Broadcast.PanelTop), C(GreenFlag.View.Broadcast.PanelUpper), 5 * s, 1);
                Grad(new Rect(r.x, top.yMax, r.width, r.height - top.height), C(GreenFlag.View.Broadcast.PanelLower), C(GreenFlag.View.Broadcast.PanelBottom), 5 * s, 1);
                Fill(new Rect(r.x + 5 * s, r.y + 1 * s, r.width - 10 * s, 1), new Color(1, 1, 1, 0.55f));
            }
            else
            {
                Grad(r, Dash2, Dash, 7 * s, 0.6f);
                Fill(new Rect(r.x + 6 * s, r.y + 2 * s, r.width - 12 * s, 1), Bevel);
            }
            var e = edge ?? (Glossy ? C(GreenFlag.View.Broadcast.PanelEdge) : ModEdge);
            if (glow) Stroke(new Rect(r.x - 3 * s, r.y - 3 * s, r.width + 6 * s, r.height + 6 * s), A(e, 0.25f), 3 * s, 9 * s);
            Stroke(r, e, 2 * s, 7 * s);
            if (plate != null) PlateTab(r.x + 9 * s, r.y - 8 * s, plate, icon, s);
        }

        /// <summary>The yellow label plate (eyebrow) with an optional icon; returns its width.</summary>
        public static float PlateTab(float x, float y, string text, string icon, float s, Color? bg = null, Color? ink = null)
        {
            float px = 12 * s, h = 17 * s;
            float w = Width(text, F.Display, px) + (icon != null ? 14 * s : 0) + 12 * s;
            var r = new Rect(x, y, w, h);
            if (Glossy && !bg.HasValue) { bg = C(GreenFlag.View.Broadcast.PlateBottom); ink = ink ?? Color.white; }
            Fill(new Rect(r.x, r.y + 2 * s, r.width, r.height), bg.HasValue ? A(bg.Value * 0.45f, 1) : PlateShadow, 2 * s);
            Fill(r, bg ?? Plate, 2 * s);
            if (Glossy) Fill(new Rect(r.x + 2 * s, r.y + 1 * s, r.width - 4 * s, r.height * 0.4f), new Color(1, 1, 1, 0.22f), 2 * s);
            float tx = r.x + 6 * s;
            if (icon != null) { Icon(new Rect(tx, r.y + 3.5f * s, 10 * s, 10 * s), icon, ink ?? PlateInk); tx += 14 * s; }
            Text(new Rect(tx, r.y, r.xMax - tx, h), text, F.Display, px, ink ?? PlateInk);
            return w;
        }

        /// <summary>An LCD readout: dark green glass, faint 8s behind and bright green digits.</summary>
        public static void LcdBox(Rect r, string text, float px, float s, Color? ink = null, TextAnchor a = TextAnchor.MiddleCenter, string ghost = null)
        {
            Fill(r, Lcd, 4 * s);
            Fill(new Rect(r.x, r.y, r.width, 3 * s), new Color(0, 0, 0, 0.35f), 4 * s);
            Stroke(new Rect(r.x, r.yMax - 1, r.width, 1), Bevel, 1);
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

        public static bool Hover(Rect r) => r.Contains(Event.current.mousePosition);

        /// <summary>Paints a button face without handling input (for buttons the HUD hit-tests itself).</summary>
        public static void ButtonFace(Rect r, string label, float s, B kind, bool enabled = true, string icon = null, Color? tint = null, bool hover = false, float px = 0)
        {
            Color bg, edge, ink;
            switch (kind)
            {
                case B.Primary: bg = Green; edge = Green; ink = GreenInk; break;
                case B.On: bg = Ink; edge = Ink; ink = Bg; break;
                case B.ChipOn: bg = tint.HasValue ? A(tint.Value, 0.3f) : Ink; edge = tint ?? Ink; ink = tint.HasValue ? Ink : Bg; break;
                case B.Ghost: bg = new Color(0, 0, 0, 0); edge = LineC; ink = Muted; break;
                case B.Danger: bg = A(Red, 0.18f); edge = Red; ink = Ink; break;
                case B.Dash: bg = Hex("#111725"); edge = ModEdge; ink = Ink; break;
                default: bg = Panel3; edge = LineC; ink = Ink; break;
            }
            if (!enabled) { bg = A(bg, 0.45f); edge = A(edge, 0.5f); ink = A(ink, 0.45f); }
            else if (hover) { bg = kind == B.Primary ? Hex("#3cc77a") : Color.Lerp(bg, Color.white, 0.07f); edge = kind == B.Primary ? edge : Color.Lerp(edge, Accent, 0.5f); }
            float rad = (kind == B.Chip || kind == B.ChipOn ? 3 : 4) * s;
            Fill(r, bg, rad);
            Stroke(r, edge, Mathf.Max(1, s), rad);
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
            var was = GUI.enabled; GUI.enabled = was && enabled;
            bool hit = GUI.Button(r, GUIContent.none, GUIStyle.none);
            GUI.enabled = was;
            return hit;
        }

        /// <summary>A panel as on the menus: #121a2c, a 1px #26304a edge, 6px corners (edge colour optional).</summary>
        public static void PanelBox(Rect r, float s, Color? edge = null, Color? fill = null)
        {
            Fill(r, fill ?? Panel2, 6 * s);
            Stroke(r, edge ?? LineC, Mathf.Max(1, s), 6 * s);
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
