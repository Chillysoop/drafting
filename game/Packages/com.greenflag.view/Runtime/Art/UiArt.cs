using System;
using System.Collections.Generic;
using GreenFlag.Sim;

namespace GreenFlag.View
{
    /// <summary>
    /// A 9-slice image: the corners (L, T, R, B texels from the edges) are drawn at their size, the edges stretch one way and
    /// the middle both ways. Density is texels per screen pixel at scale 1 (2 for the HUD and the menus, so they stay sharp at
    /// 1440p and on a 4K screen at scale 2 they are drawn at one texel per pixel).
    /// </summary>
    public sealed class Slice9
    {
        public ArtTex Tex;
        public int L, T, R, B;
        public int Density = UiArt.D;
        public override string ToString() => $"{Tex.Name} {Tex.W}x{Tex.H} slices {L},{T},{R},{B} @{Density}x";
    }

    /// <summary>The two looks the screens are painted in: Clean (the slice's dark dash) and the 90s TV broadcast (board Q38).</summary>
    public enum UiTheme { Clean, Broadcast }

    /// <summary>Button faces, as Skin.B in the engine.</summary>
    public enum UiButton { Normal, Primary, On, Chip, ChipOn, Ghost, Danger, Dash }

    /// <summary>
    /// The art for the menus, the card faces and the HUD (board Q189 / Q218: art batch 2, on top of the UI Toolkit move). Every
    /// piece is painted here in code, anti-aliased, as a small image the engine stretches as a 9-slice: UI Toolkit uses them as
    /// element backgrounds in the menus and Skin draws them as nine quads in the HUD, so both look the same and the preview tool
    /// renders exactly what the engine shows. The shape language: corners cut at 45 degrees (top left and bottom right on
    /// panels, all four on keys), plates slanted like a TV score bug, glossy two-tone fills with a hard break at the middle in
    /// the broadcast look and the slice's flat dark dash in Clean. Images are cached by what they depend on.
    /// </summary>
    public static class UiArt
    {
        /// <summary>Texels per screen pixel at scale 1.</summary>
        public const int D = 2;

        static readonly Dictionary<string, object> cache = new Dictionary<string, object>();

        static T Cached<T>(string key, Func<T> make) where T : class
        {
            if (cache.TryGetValue(key, out var o)) return (T)o;
            var v = make();
            cache[key] = v;
            return v;
        }

        /// <summary>How many images are cached (tests and the preview tool).</summary>
        public static int CacheCount => cache.Count;
        public static void ClearCache() => cache.Clear();

        // ------------------------------------------------------------------ palette

        public static readonly Rgb Clear = new Rgb(0, 0, 0, 0), White = new Rgb(1, 1, 1), Black = new Rgb(0, 0, 0);

        // Clean: the slice's dash colours
        public static readonly Rgb CleanTop = Rgb.Hex("#202839"), CleanBottom = Rgb.Hex("#141924"), CleanEdge = Rgb.Hex("#2c3546"),
            CleanPlate = Rgb.Hex("#e9b52f"), CleanPlateDark = Rgb.Hex("#b8860b");

        // the broadcast: deep blue glass with a hard break at the middle, a light blue edge, red plates, gold trim
        public static readonly Rgb TvTop = Rgb.Hex("#4c78d0"), TvUpper = Rgb.Hex("#1f418f"), TvLower = Rgb.Hex("#0d2358"), TvBottom = Rgb.Hex("#183778"),
            TvEdge = Rgb.Hex("#9cbcff"), TvRim = Rgb.Hex("#050b1c"), TvRed = Rgb.Hex("#ff4a50"), TvRedDark = Rgb.Hex("#a8121a"),
            Gold = Rgb.Hex("#ffd36a"), GoldDark = Rgb.Hex("#a8741a");

        public static Rgb Mix(Rgb a, Rgb b, float t) => new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
        static string K(Rgb c) => c + ((int)Math.Round(c.A * 255)).ToString("x2");

        // ------------------------------------------------------------------ the painter

        /// <summary>
        /// A float canvas with y down, painted with shapes (an inside test) and a colour at each point; edges are anti-aliased
        /// by 4 x 4 samples a pixel. Colours are composited over what is there (premultiplied inside), so pieces can have soft
        /// shadows and see-through parts.
        /// </summary>
        public sealed class Canvas
        {
            public readonly int W, H;
            readonly float[] p;
            /// <summary>Design pixels to texels (the painters work in design pixels).</summary>
            public readonly float Sc;

            public Canvas(int w, int h, float sc = 1)
            {
                W = w; H = h; Sc = sc;
                p = new float[w * h * 4];
            }

            /// <summary>Paints where inside(x, y) holds (x, y in design pixels from the top left), in colour paint(x, y), at most
            /// over the box x0..x1, y0..y1 (design pixels; the whole canvas by default).</summary>
            public void Shape(Func<double, double, bool> inside, Func<double, double, Rgb> paint, double x0 = 0, double y0 = 0, double x1 = double.MaxValue, double y1 = double.MaxValue, float alpha = 1)
            {
                int ix0 = Math.Max(0, (int)Math.Floor(x0 * Sc)), iy0 = Math.Max(0, (int)Math.Floor(y0 * Sc));
                int ix1 = Math.Min(W, (int)Math.Ceiling(Math.Min(x1 * Sc, W))), iy1 = Math.Min(H, (int)Math.Ceiling(Math.Min(y1 * Sc, H)));
                const int n = 4;
                for (int y = iy0; y < iy1; y++)
                    for (int x = ix0; x < ix1; x++)
                    {
                        int hit = 0;
                        for (int sy = 0; sy < n; sy++)
                            for (int sx = 0; sx < n; sx++)
                                if (inside((x + (sx + 0.5) / n) / Sc, (y + (sy + 0.5) / n) / Sc)) hit++;
                        if (hit == 0) continue;
                        var c = paint((x + 0.5) / Sc, (y + 0.5) / Sc);
                        float a = c.A * alpha * hit / (n * n);
                        if (a <= 0) continue;
                        int i = (y * W + x) * 4;
                        float k = 1 - a;
                        p[i] = c.R * a + p[i] * k; p[i + 1] = c.G * a + p[i + 1] * k; p[i + 2] = c.B * a + p[i + 2] * k; p[i + 3] = a + p[i + 3] * k;
                    }
            }

            public void Shape(Func<double, double, bool> inside, Rgb c, float alpha = 1) => Shape(inside, (x, y) => c, alpha: alpha);

            /// <summary>A soft shadow under a shape: the shape blurred by a few offset copies at low alpha.</summary>
            public void Shadow(Func<double, double, bool> inside, double dy, double blur, float alpha)
            {
                int steps = 4;
                for (int i = steps; i >= 1; i--)
                {
                    double g = blur * i / steps;
                    Shape((x, y) => inside(x, y - dy) || inside(x - g, y - dy) || inside(x + g, y - dy) || inside(x, y - dy - g) || inside(x, y - dy + g), Black, alpha / steps);
                }
            }

            /// <summary>The image (rows flipped: ArtTex keeps row 0 at the bottom, as the engine's textures).</summary>
            public ArtTex ToTex(string name, bool smooth = true)
            {
                var t = new ArtTex(name, W, H, Clear) { Smooth = smooth, Repeat = false };
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = (y * W + x) * 4;
                        float a = p[i + 3];
                        if (a <= 0) continue;
                        t.Put(x, H - 1 - y, new Rgb(p[i] / a, p[i + 1] / a, p[i + 2] / a, Math.Min(1, a)));
                    }
                return t;
            }
        }

        // ------------------------------------------------------------------ shapes (inside tests, design pixels)

        /// <summary>A rectangle with its corners cut at 45 degrees: tl, tr, br, bl are the cut sizes (0 = square).</summary>
        public static Func<double, double, bool> Cut(double x0, double y0, double x1, double y1, double tl, double tr, double br, double bl) =>
            (x, y) => x >= x0 && x <= x1 && y >= y0 && y <= y1
                && (x - x0) + (y - y0) >= tl && (x1 - x) + (y - y0) >= tr && (x1 - x) + (y1 - y) >= br && (x - x0) + (y1 - y) >= bl;

        /// <summary>A rounded rectangle.</summary>
        public static Func<double, double, bool> Round(double x0, double y0, double x1, double y1, double r) =>
            (x, y) =>
            {
                if (x < x0 || x > x1 || y < y0 || y > y1) return false;
                double cx = Math.Max(x0 + r, Math.Min(x1 - r, x)), cy = Math.Max(y0 + r, Math.Min(y1 - r, y));
                return (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
            };

        /// <summary>A parallelogram leaning right by 'lean' over its height (the score-bug plate).</summary>
        public static Func<double, double, bool> Slant(double x0, double y0, double x1, double y1, double lean) =>
            (x, y) =>
            {
                if (y < y0 || y > y1) return false;
                double k = (y1 - y) / Math.Max(1e-6, y1 - y0) * lean;
                return x >= x0 + k && x <= x1 - lean + k;
            };

        public static Func<double, double, bool> Disc(double cx, double cy, double r) => (x, y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;

        public static Func<double, double, bool> Minus(Func<double, double, bool> a, Func<double, double, bool> b) => (x, y) => a(x, y) && !b(x, y);

        /// <summary>A vertical gradient through colour stops (t 0 at y0, 1 at y1).</summary>
        public static Func<double, double, Rgb> VGrad(double y0, double y1, params (double t, Rgb c)[] stops) =>
            (x, y) => Stops((y - y0) / Math.Max(1e-6, y1 - y0), stops);

        public static Rgb Stops(double t, (double t, Rgb c)[] stops)
        {
            if (t <= stops[0].t) return stops[0].c;
            for (int i = 1; i < stops.Length; i++)
                if (t <= stops[i].t) return Mix(stops[i - 1].c, stops[i].c, (float)((t - stops[i - 1].t) / Math.Max(1e-6, stops[i].t - stops[i - 1].t)));
            return stops[stops.Length - 1].c;
        }

        // ------------------------------------------------------------------ panels (HUD modules, menu sections)

        /// <summary>
        /// A panel: the HUD's dash module and the menus' section box. Broadcast: deep blue glass, lighter on top with a hard
        /// break at the middle, a 2 px light blue edge inside a dark rim, a white glint along the top and the top left and bottom
        /// right corners cut. Clean: the slice's dark dash gradient, a 2 px grey edge and a faint bevel line, same corners.
        /// 'edge' replaces the edge colour (a warning module); 'glow' adds a soft halo of it outside.
        /// </summary>
        public static Slice9 Panel(UiTheme th, Rgb? edge = null, bool glow = false, bool tall = false)
        {
            string key = $"panel/{th}/{(edge is Rgb e ? K(e) : "-")}/{glow}/{tall}";
            return Cached(key, () =>
            {
                const int S = 48, m = 4, cut = 12;      // 48 x 48 design px with a 4 px margin for the shadow and glow
                var cv = new Canvas(S * D, S * D, D);
                double x0 = m, y0 = m, x1 = S - m, y1 = S - m;
                var outer = Cut(x0, y0, x1, y1, cut, 2, cut, 2);
                bool tv = th == UiTheme.Broadcast;
                var ec = edge ?? (tv ? TvEdge : CleanEdge);
                if (glow) for (int i = 3; i >= 1; i--) cv.Shape(Cut(x0 - i, y0 - i, x1 + i, y1 + i, cut + i * 0.6, 2 + i * 0.6, cut + i * 0.6, 2 + i * 0.6), ec, 0.16f);
                else cv.Shadow(outer, 2, 3, tv ? 0.55f : 0.45f);
                // rim, edge, then the glass inside
                cv.Shape(outer, tv ? TvRim : Rgb.Hex("#0b0e15"));
                var edgeShape = Cut(x0 + 1, y0 + 1, x1 - 1, y1 - 1, cut - 0.4, 1.6, cut - 0.4, 1.6);
                cv.Shape(edgeShape, tv ? VGrad(y0, y1, (0, Mix(ec, White, 0.35f)), (0.5, ec), (1, Mix(ec, Black, 0.35f))) : (x, y) => ec);
                var glass = Cut(x0 + 3, y0 + 3, x1 - 3, y1 - 3, cut - 1.2, 0.8, cut - 1.2, 0.8);
                // a tall panel (a menu section) keeps its gloss in the top slice, so the stretched middle has no hard break
                if (tv && tall) cv.Shape(glass, VGrad(y0 + 3, y1 - 3, (0, TvTop), (0.3, TvUpper), (0.36, Mix(TvUpper, TvLower, 0.45f)), (1, TvLower)));
                else if (tv) cv.Shape(glass, VGrad(y0 + 3, y1 - 3, (0, TvTop), (0.49, TvUpper), (0.51, TvLower), (1, TvBottom)));
                else cv.Shape(glass, VGrad(y0 + 3, y1 - 3, (0, CleanTop), (0.6, CleanBottom), (1, CleanBottom)));
                // the glint along the top (and a softer one down the left on the broadcast)
                cv.Shape(Cut(x0 + 3 + cut - 2, y0 + 4, x1 - 5, y0 + 5, 0, 0, 0, 0), new Rgb(1, 1, 1, tv ? 0.55f : 0.12f));
                if (tv) cv.Shape(Cut(x0 + 4, y0 + 3 + cut - 1, x0 + 5, (y0 + y1) / 2, 0, 0, 0, 0), new Rgb(1, 1, 1, 0.18f));
                return new Slice9 { Tex = cv.ToTex("UI panel " + key), L = (m + cut + 2) * D, T = (m + cut + 2) * D, R = (m + cut + 2) * D, B = (m + cut + 2) * D };
            });
        }

        /// <summary>The outer margin of a Panel image in design pixels: draw it this much bigger than the box on every side.</summary>
        public const int PanelMargin = 4;

        // ------------------------------------------------------------------ plates (module labels, eyebrows)

        /// <summary>
        /// A label plate, slanted like a TV score bug: red with a white glint on the broadcast, the slice's yellow in Clean, or
        /// any fill. 'h' is its height in design pixels; the slant is about a third of it. Draw it PlateMargin bigger all round.
        /// </summary>
        public static Slice9 Plate(UiTheme th, Rgb? fill = null, int h = 17)
        {
            string key = $"plate/{th}/{(fill is Rgb f ? K(f) : "-")}/{h}";
            return Cached(key, () =>
            {
                int m = PlateMargin, lean = Math.Max(3, h / 3), w = Math.Max(40, 2 * (lean + 3) + 8);
                var cv = new Canvas((w + 2 * m) * D, (h + 2 * m) * D, D);
                double x0 = m, y0 = m, x1 = m + w, y1 = m + h;
                bool tv = th == UiTheme.Broadcast;
                Rgb top, bot;
                if (fill is Rgb fc) { top = Mix(fc, White, 0.18f); bot = Mix(fc, Black, 0.18f); }
                else if (tv) { top = TvRed; bot = TvRedDark; }
                else { top = Rgb.Hex("#ffd04a"); bot = CleanPlateDark; }
                var shape = Slant(x0, y0, x1, y1, lean);
                cv.Shape(Slant(x0, y0 + 2, x1, y1 + 2, lean), new Rgb(0, 0, 0, 0.45f));
                cv.Shape(shape, Mix(bot, Black, 0.35f));
                cv.Shape(Slant(x0 + 1, y0 + 1, x1 - 1, y1 - 1, lean * (h - 2.0) / h), VGrad(y0, y1, (0, top), (1, bot)));
                cv.Shape(Slant(x0 + 2, y0 + 1.5, x1 - 2, y0 + h * 0.42, lean * 0.42), new Rgb(1, 1, 1, tv ? 0.28f : 0.22f));
                int side = (m + lean + 3) * D;
                return new Slice9 { Tex = cv.ToTex("UI plate " + key), L = side, R = side, T = (m + h / 2) * D, B = (m + h - h / 2) * D };
            });
        }

        public const int PlateMargin = 3;

        // ------------------------------------------------------------------ keys and buttons

        /// <summary>
        /// A key or button face: all four corners cut, a fill per kind (navy glass, green, white, red, the dark dash...) with a
        /// glossy top on the broadcast, a 1 px edge and, when hovered, a brighter edge. 'tint' colours a ChipOn. Disabled faces
        /// are faded by the caller. Draw it ButtonMargin bigger all round.
        /// </summary>
        public static Slice9 Button(UiTheme th, UiButton kind, Rgb? tint = null, bool hover = false, int cut = 5)
        {
            string key = $"btn/{th}/{kind}/{(tint is Rgb t ? K(t) : "-")}/{hover}/{cut}";
            return Cached(key, () =>
            {
                int m = ButtonMargin, S = 32;
                var cv = new Canvas((S + 2 * m) * D, (S + 2 * m) * D, D);
                double x0 = m, y0 = m, x1 = m + S, y1 = m + S;
                bool tv = th == UiTheme.Broadcast;
                Rgb fill, edge;
                switch (kind)
                {
                    case UiButton.Primary: fill = tint ?? Rgb.Hex("#2fb36a"); edge = tint is Rgb pt ? Mix(pt, White, 0.45f) : Rgb.Hex("#7ee2a8"); break;
                    case UiButton.On: fill = Rgb.Hex("#eef1f7"); edge = White; break;
                    case UiButton.ChipOn: fill = tint is Rgb tc ? Mix(Rgb.Hex("#121a2c"), tc, 0.35f) : Rgb.Hex("#eef1f7"); edge = tint ?? White; break;
                    case UiButton.Ghost: fill = new Rgb(0, 0, 0, 0.25f); edge = tv ? Mix(TvEdge, Black, 0.4f) : Rgb.Hex("#26304a"); break;
                    case UiButton.Danger: fill = Rgb.Hex("#5a1418"); edge = Rgb.Hex("#e5484d"); break;
                    case UiButton.Dash: fill = tv ? Rgb.Hex("#0c1a40") : Rgb.Hex("#111725"); edge = tv ? Mix(TvEdge, Black, 0.3f) : CleanEdge; break;
                    case UiButton.Chip: fill = tv ? Rgb.Hex("#16306c") : Rgb.Hex("#1a2440"); edge = tv ? Mix(TvEdge, Black, 0.35f) : Rgb.Hex("#26304a"); break;
                    default: fill = tv ? Rgb.Hex("#1c3a80") : Rgb.Hex("#1a2440"); edge = tv ? Mix(TvEdge, Black, 0.2f) : Rgb.Hex("#26304a"); break;
                }
                if (hover)
                {
                    fill = kind == UiButton.Primary && tint == null ? Rgb.Hex("#3cc77a") : Mix(fill, White, 0.09f);
                    edge = kind == UiButton.Primary || kind == UiButton.On ? edge : Mix(edge, tv ? Gold : Rgb.Hex("#6ea8ff"), 0.6f);
                }
                var shape = Cut(x0, y0, x1, y1, cut, cut, cut, cut);
                cv.Shape(Cut(x0, y0 + 1.5, x1, y1 + 1.5, cut, cut, cut, cut), new Rgb(0, 0, 0, fill.A < 0.5f ? 0 : 0.4f));
                cv.Shape(shape, edge);
                var inner = Cut(x0 + 1, y0 + 1, x1 - 1, y1 - 1, cut - 0.4, cut - 0.4, cut - 0.4, cut - 0.4);
                bool glossy = tv || kind == UiButton.Primary;
                if (fill.A < 0.5f) cv.Shape(Minus(shape, inner), edge);
                else if (glossy) cv.Shape(inner, VGrad(y0, y1, (0, Mix(fill, White, 0.22f)), (0.48, Mix(fill, White, 0.06f)), (0.52, Mix(fill, Black, 0.08f)), (1, Mix(fill, Black, 0.18f))));
                else cv.Shape(inner, VGrad(y0, y1, (0, Mix(fill, White, 0.05f)), (1, Mix(fill, Black, 0.08f))));
                if (fill.A >= 0.5f) cv.Shape(Cut(x0 + cut, y0 + 1.6, x1 - cut, y0 + 2.4, 0, 0, 0, 0), new Rgb(1, 1, 1, glossy ? 0.45f : 0.12f));
                int sl = (m + cut + 2) * D;
                return new Slice9 { Tex = cv.ToTex("UI button " + key), L = sl, T = sl, R = sl, B = sl };
            });
        }

        public const int ButtonMargin = 2;

        // ------------------------------------------------------------------ the LCD glass

        /// <summary>An LCD window: dark green glass sunk into a bezel (dark above, light below), with a faint diagonal reflection.
        /// Draw it LcdMargin bigger all round.</summary>
        public static Slice9 Lcd(UiTheme th)
        {
            return Cached("lcd/" + th, () =>
            {
                int m = LcdMargin, S = 32;
                var cv = new Canvas((S + 2 * m) * D, (S + 2 * m) * D, D);
                double x0 = m, y0 = m, x1 = m + S, y1 = m + S;
                bool tv = th == UiTheme.Broadcast;
                cv.Shape(Round(x0 - 1, y0 - 1, x1 + 1, y1 + 1, 5), VGrad(y0, y1, (0, new Rgb(0, 0, 0, 0.6f)), (1, new Rgb(1, 1, 1, tv ? 0.35f : 0.16f))));
                cv.Shape(Round(x0, y0, x1, y1, 4), VGrad(y0, y1, (0, Rgb.Hex("#08120c")), (0.5, Rgb.Hex("#0e1d14")), (1, Rgb.Hex("#0b1710"))));
                cv.Shape(Round(x0, y0, x1, y0 + 3, 2), new Rgb(0, 0, 0, 0.4f));
                cv.Shape((x, y) => Round(x0, y0, x1, y1, 4)(x, y) && (x - x0) + (y - y0) * 1.4 < 18 && (x - x0) + (y - y0) * 1.4 > 10, new Rgb(1, 1, 1, 0.05f));
                int sl = (m + 8) * D;
                return new Slice9 { Tex = cv.ToTex("UI lcd " + th), L = sl, T = sl, R = sl, B = sl };
            });
        }

        public const int LcdMargin = 2;

        // ------------------------------------------------------------------ card faces

        /// <summary>Card face size in design pixels (HudLayout's card at scale 1).</summary>
        public const int CardW = 136, CardH = 196, CardBand = 31, CardFoot = 19;

        /// <summary>The rim a card gets: plain, the silver of an uncommon, the gold of a rare, the holo of a signature card.</summary>
        public enum CardRim { Common, Uncommon, Rare, Signature, Special }

        public static CardRim RimOf(CardDef d) =>
            d == null ? CardRim.Common : d.Stance != null ? CardRim.Signature : d.Rarity == Rarity.Rare ? CardRim.Rare : d.Rarity == Rarity.Uncommon ? CardRim.Uncommon
            : d.Rarity == Rarity.Special ? CardRim.Special : CardRim.Common;

        /// <summary>
        /// A card face at its full size: off-white stock with a faint grain, the family colour across the top in a band with
        /// diagonal racing stripes and a cut lower edge, a light footer strip where the "sets up" icons sit, and the rim of its
        /// rarity (gold for rare, a rainbow holo for a signature card). The engine draws it with L = R = half its width, so only
        /// the middle rows stretch if a card is ever taller.
        /// </summary>
        public static Slice9 CardFace(Rgb family, CardRim rim)
        {
            string key = $"card/{K(family)}/{rim}";
            return Cached(key, () =>
            {
                const int W = CardW, H = CardH, r = 8;
                var cv = new Canvas(W * D, H * D, D);
                var body = Round(0, 0, W, H, r);
                // rim, then the stock inside it
                Func<double, double, Rgb> rimPaint;
                double rw;
                switch (rim)
                {
                    case CardRim.Rare: rw = 3; rimPaint = VGrad(0, H, (0, Gold), (0.5, GoldDark), (1, Gold)); break;
                    case CardRim.Signature: rw = 3; rimPaint = (x, y) => Holo((x * 0.6 + y) / (W * 0.6 + H)); break;
                    case CardRim.Uncommon: rw = 2; rimPaint = VGrad(0, H, (0, Rgb.Hex("#e8edf6")), (0.5, Rgb.Hex("#8f99ab")), (1, Rgb.Hex("#d5dbe6"))); break;
                    case CardRim.Special: rw = 2; rimPaint = (x, y) => Rgb.Hex("#7fd4ff"); break;
                    default: rw = 1; rimPaint = (x, y) => Rgb.Hex("#c3c9d6"); break;
                }
                cv.Shape(body, rimPaint);
                var stock = Round(rw, rw, W - rw, H - rw, r - rw * 0.6);
                cv.Shape(stock, VGrad(0, H, (0, Rgb.Hex("#fbfcfe")), (0.6, Rgb.Hex("#f3f5f9")), (1, Rgb.Hex("#e9ecf2"))));
                // paper grain: a few faint speckles, the same on every card
                var rng = new Random(7);
                for (int i = 0; i < 260; i++)
                {
                    double gx = rng.NextDouble() * W, gy = CardBand + rng.NextDouble() * (H - CardBand - CardFoot);
                    cv.Shape(Disc(gx, gy, 0.5), (x, y) => new Rgb(0.4f, 0.45f, 0.55f, 0.07f), gx - 1, gy - 1, gx + 1, gy + 1);
                }
                // the family band: its colour, racing stripes, a lower edge cut down to the right, a dark line under it
                var fam = family;
                Func<double, double, bool> band = (x, y) => stock(x, y) && y <= CardBand - 6 + 6 * (x / W);
                cv.Shape((x, y) => stock(x, y) && y <= CardBand - 4 + 6 * (x / W), Mix(fam, Black, 0.45f));
                cv.Shape(band, VGrad(0, CardBand, (0, Mix(fam, White, 0.12f)), (1, Mix(fam, Black, 0.1f))));
                cv.Shape((x, y) => band(x, y) && ((x + y * 0.9) % 22 + 22) % 22 < 5 && x > W * 0.45, new Rgb(1, 1, 1, 0.16f));
                cv.Shape((x, y) => band(x, y) && y < 2.5 + rw, new Rgb(1, 1, 1, 0.2f));
                // the footer strip
                cv.Shape((x, y) => stock(x, y) && y >= H - CardFoot, Rgb.Hex("#e1e5ee"));
                cv.Shape((x, y) => stock(x, y) && y >= H - CardFoot && y < H - CardFoot + 1, Rgb.Hex("#cdd3df"));
                // a rare card's gold corner star, a signature card's holo sheen across the stock
                if (rim == CardRim.Signature)
                    cv.Shape((x, y) => stock(x, y) && y > CardBand && y < H - CardFoot && Math.Abs(((x - y * 0.5) % 60 + 60) % 60 - 30) < 7, (x, y) => Holo((x + y) / (W + H)).WithAlpha(0.12f));
                if (rim == CardRim.Rare || rim == CardRim.Signature)
                {
                    double cx = W - 11, cy = H - CardFoot / 2.0;
                    cv.Shape(Star(cx, cy, 6, 2.6), rim == CardRim.Rare ? Gold : Rgb.Hex("#c58cff"));
                }
                return new Slice9 { Tex = cv.ToTex("UI card " + key), L = W / 2 * D, R = W / 2 * D, T = (CardBand + 6) * D, B = (CardFoot + 4) * D };
            });
        }

        /// <summary>A rainbow along t (0..1, wraps): the holo rim of a signature card.</summary>
        public static Rgb Holo(double t)
        {
            t = ((t % 1) + 1) % 1;
            var s = new (double, Rgb)[] { (0, Rgb.Hex("#ff7ad9")), (0.2, Rgb.Hex("#ffd36a")), (0.4, Rgb.Hex("#7ee2a8")), (0.6, Rgb.Hex("#6ad2ff")), (0.8, Rgb.Hex("#a98cff")), (1, Rgb.Hex("#ff7ad9")) };
            return Stops(t, s);
        }

        /// <summary>A five-point star (outer radius ro, inner ri).</summary>
        public static Func<double, double, bool> Star(double cx, double cy, double ro, double ri)
        {
            var pts = new (double x, double y)[10];
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / 5, rr = i % 2 == 0 ? ro : ri;
                pts[i] = (cx + Math.Cos(a) * rr, cy + Math.Sin(a) * rr);
            }
            return (x, y) =>
            {
                bool inside = false;
                for (int i = 0, j = 9; i < 10; j = i++)
                    if ((pts[i].y > y) != (pts[j].y > y) && x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x) inside = !inside;
                return inside;
            };
        }

        // ------------------------------------------------------------------ strips and backdrops

        /// <summary>A checkered strip, 'rows' squares high, for the menus' action bar and the title (the flag motif).</summary>
        public static ArtTex Checker(int w, int h, int cell, float alpha = 1)
        {
            return Cached($"checker/{w}/{h}/{cell}/{alpha}", () =>
            {
                var t = new ArtTex($"UI checker {w}x{h}", w, h, Clear) { Smooth = false, Repeat = true };
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        t.Put(x, y, ((x / cell) + (y / cell)) % 2 == 0 ? new Rgb(1, 1, 1, alpha) : new Rgb(0.05f, 0.06f, 0.09f, alpha));
                return t;
            });
        }

        /// <summary>
        /// The menus' backdrop, stretched over the screen: the broadcast's studio blue (a bright pool top left fading to night
        /// blue, long diagonal speed streaks, a faint checkered flag waving off the top right corner and a floor grid), or the
        /// slice's near-black with its green glow in Clean. Painted at a quarter of 1080p; it is soft by design.
        /// </summary>
        public static ArtTex Backdrop(UiTheme th)
        {
            return Cached("backdrop/" + th, () =>
            {
                const int W = 480, H = 270;
                var cv = new Canvas(W, H, 1);
                bool tv = th == UiTheme.Broadcast;
                Rgb a = tv ? Rgb.Hex("#1b3a7a") : Rgb.Hex("#0f1a1a"), b = tv ? Rgb.Hex("#060d24") : Rgb.Hex("#090d16");
                cv.Shape((x, y) => true, (x, y) =>
                {
                    double d = Math.Sqrt((x - W * 0.25) * (x - W * 0.25) + (y + H * 0.1) * (y + H * 0.1) * 1.6) / W;
                    return Mix(a, b, (float)Math.Min(1, d * 1.35));
                });
                // speed streaks
                var rng = new Random(11);
                for (int i = 0; i < 26; i++)
                {
                    double y = rng.NextDouble() * H * 1.4 - H * 0.2, len = 80 + rng.NextDouble() * 220, x = rng.NextDouble() * W, th2 = 0.4 + rng.NextDouble() * 1.4;
                    float al = (float)(0.03 + rng.NextDouble() * (tv ? 0.07 : 0.035));
                    var col = tv ? (i % 5 == 0 ? Gold : Rgb.Hex("#9cbcff")) : Rgb.Hex("#2fb36a");
                    cv.Shape((px, py) => { double u = px - x, v = py - (y - u * 0.36); return u >= 0 && u <= len && Math.Abs(v) <= th2; }, (px, py) => col.WithAlpha(al * (float)(1 - Math.Abs((px - x) / len - 0.5) * 2)));
                }
                // the floor grid in the lower part (broadcast only), in perspective
                if (tv)
                {
                    for (int i = -14; i <= 14; i++)
                    {
                        double bx = W / 2 + i * 46;
                        cv.Shape((px, py) => py > H * 0.62 && Math.Abs(px - (W / 2 + (bx - W / 2) * (py - H * 0.55) / (H * 0.45))) < 0.35, new Rgb(0.6f, 0.75f, 1, 0.05f));
                    }
                    for (int j = 0; j < 7; j++)
                    {
                        double gy = H * 0.62 + Math.Pow(j / 6.0, 1.7) * H * 0.38;
                        cv.Shape((px, py) => Math.Abs(py - gy) < 0.35, new Rgb(0.6f, 0.75f, 1, 0.05f));
                    }
                }
                // a waving checkered flag off the top right
                for (int y = 0; y < 9; y++)
                    for (int x = 0; x < 14; x++)
                    {
                        if ((x + y) % 2 != 0) continue;
                        int cx = x, cy = y;
                        Func<double, double, (double, double)> at = (u, v) => (W * 0.66 + u * 11 + v * 2.5, -8 + v * 11 + u * 1.5 + 5 * Math.Sin(u * 0.55));
                        var (ax, ay) = at(cx, cy); var (bx2, by2) = at(cx + 1, cy); var (cx2, cy2) = at(cx + 1, cy + 1); var (dx, dy) = at(cx, cy + 1);
                        var quad = Quad(ax, ay, bx2, by2, cx2, cy2, dx, dy);
                        cv.Shape(quad, new Rgb(1, 1, 1, tv ? 0.07f : 0.035f));
                    }
                var t = cv.ToTex("UI backdrop " + th);
                t.Repeat = false;
                return t;
            });
        }

        // ------------------------------------------------------------------ dials

        /// <summary>
        /// The beat clock's dial: a chrome bezel (light at the top, dark below) round a dark face with twelve ticks, longer at
        /// the quarters. 'd' is its diameter in design pixels.
        /// </summary>
        public static ArtTex Dial(UiTheme th, int d = 64)
        {
            return Cached($"dial/{th}/{d}", () =>
            {
                var cv = new Canvas(d * D, d * D, D);
                double c = d / 2.0, ro = c - 0.5;
                bool tv = th == UiTheme.Broadcast;
                cv.Shape(Disc(c, c + 1, ro), new Rgb(0, 0, 0, 0.5f));
                cv.Shape(Disc(c, c, ro), VGrad(0, d, (0, tv ? Rgb.Hex("#e9f0ff") : Rgb.Hex("#9aa4b8")), (0.5, tv ? Rgb.Hex("#6d86bd") : Rgb.Hex("#4a5366")), (1, tv ? Rgb.Hex("#1a2c5c") : Rgb.Hex("#1a1f2b"))));
                double rf = ro - Math.Max(2.5, d * 0.06);
                cv.Shape(Disc(c, c, rf), (x, y) =>
                {
                    double k = Math.Sqrt((x - c) * (x - c) + (y - c * 0.7) * (y - c * 0.7)) / rf;
                    return Mix(tv ? Rgb.Hex("#16295a") : Rgb.Hex("#1a2130"), tv ? Rgb.Hex("#050b1c") : Rgb.Hex("#07090e"), (float)Math.Min(1, k * 0.8));
                });
                for (int i = 0; i < 12; i++)
                {
                    double a = i * Math.PI / 6, len = i % 3 == 0 ? d * 0.13 : d * 0.07, w = i % 3 == 0 ? 1.4 : 0.9;
                    double ca = Math.Cos(a), sa = Math.Sin(a), r1 = rf - 1.5, r0 = r1 - len;
                    cv.Shape((x, y) =>
                    {
                        double u = (x - c) * sa - (y - c) * -ca, v = (x - c) * ca + (y - c) * sa;   // u along the tick, v across
                        return u >= r0 && u <= r1 && Math.Abs(v) <= w;
                    }, new Rgb(1, 1, 1, i % 3 == 0 ? 0.75f : 0.4f));
                }
                cv.Shape((x, y) => Disc(c, c, rf)(x, y) && y < c * 0.85 && (x - c) * (x - c) / (rf * rf) + (y - c * 0.35) * (y - c * 0.35) / (rf * rf * 0.3) < 1, new Rgb(1, 1, 1, 0.06f));
                return cv.ToTex("UI dial " + th + " " + d);
            });
        }

        /// <summary>
        /// The live odds gauge's face, under the coloured half ring Skin draws: a dark half disc with a chrome rim along the arc
        /// and a tick every 10% inside the ring (longer at 0, 50 and 100). w x h in design pixels, the ring's centre 8/136 of the
        /// height above the bottom and its outer radius 126/256 of the width, as Skin.GaugeArc.
        /// </summary>
        public static ArtTex GaugeFace(UiTheme th, int w = 184, int h = 98)
        {
            return Cached($"gauge/{th}/{w}/{h}", () =>
            {
                var cv = new Canvas(w * D, h * D, D);
                double cx = w / 2.0, cy = h - h * 8.0 / 136, ro = w * 126.0 / 256, ky = h / 136.0 / (w / 256.0), ri = ro * 0.8;
                bool tv = th == UiTheme.Broadcast;
                Func<double, double, double> rad = (x, y) => Math.Sqrt((x - cx) * (x - cx) + ((y - cy) / ky) * ((y - cy) / ky));
                cv.Shape((x, y) => y <= cy + 2 && rad(x, y) <= ro + 3, VGrad(0, h, (0, tv ? Rgb.Hex("#c9d8ff") : Rgb.Hex("#6b7488")), (1, tv ? Rgb.Hex("#1a2c5c") : Rgb.Hex("#1a1f2b"))));
                cv.Shape((x, y) => y <= cy + 1 && rad(x, y) <= ro + 1.2, (x, y) => Mix(tv ? Rgb.Hex("#132552") : Rgb.Hex("#161c28"), tv ? Rgb.Hex("#040915") : Rgb.Hex("#07090e"), (float)Math.Min(1, rad(x, y) / ro)));
                for (int i = 0; i <= 10; i++)
                {
                    double a = Math.PI * (1 - i / 10.0), len = i % 5 == 0 ? ro * 0.13 : ro * 0.07, wd = i % 5 == 0 ? 1.3 : 0.8;
                    double ca = Math.Cos(a), sa = Math.Sin(a), r1 = ri - 2, r0 = r1 - len;
                    cv.Shape((x, y) =>
                    {
                        double dx = x - cx, dy = -(y - cy) / ky;
                        double u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
                        return u >= r0 && u <= r1 && Math.Abs(v) <= wd;
                    }, new Rgb(1, 1, 1, i % 5 == 0 ? 0.7f : 0.35f));
                }
                return cv.ToTex("UI gauge " + th);
            });
        }

        /// <summary>
        /// The dash's top-down car, in white so the engine tints it with the body's condition colour: a see-through body that
        /// tapers to the nose, a 2 px outline, dark windscreen and rear window, a lighter roof and the spoiler across the tail
        /// (a kart: an open tray with side pods and a nose cone). Stretched over the body box (about 48 x 120).
        /// </summary>
        public static ArtTex CarTop(bool kart)
        {
            return Cached("cartop/" + kart, () =>
            {
                const int W = 48, H = 120;
                var cv = new Canvas(W * D, H * D, D);
                Func<double, double, bool> body;
                if (!kart)
                    body = (x, y) =>
                    {
                        // narrower at the nose (top) and a little at the tail
                        double t = y / H, half = W / 2.0 - 1 - (t < 0.12 ? (0.12 - t) * 40 : 0) - (t > 0.92 ? (t - 0.92) * 30 : 0);
                        return y >= 1 && y <= H - 1 && Math.Abs(x - W / 2.0) <= half && Round(1, 1, W - 1, H - 1, 12)(x, y);
                    };
                else
                    body = (x, y) => Round(W * 0.3, 2, W * 0.7, H - 2, 6)(x, y) || Round(3, H * 0.4, W - 3, H * 0.72, 5)(x, y);
                var inner = Minus(body, (x, y) => !(body(x - 2, y) && body(x + 2, y) && body(x, y - 2) && body(x, y + 2)));
                cv.Shape(body, White);                       // the outline: everything, then the inside over it
                cv.Shape(inner, new Rgb(1, 1, 1, 0.26f), alpha: 1);
                // the inside replaces the outline's white: paint it again as a cut-out by drawing the see-through fill only
                var c2 = new Canvas(W * D, H * D, D);
                c2.Shape(Minus(body, inner), White);
                c2.Shape(inner, new Rgb(1, 1, 1, 0.24f));
                if (!kart)
                {
                    c2.Shape(Round(W * 0.2, H * 0.26, W * 0.8, H * 0.36, 4), new Rgb(0, 0, 0, 0.55f));   // windscreen
                    c2.Shape(Round(W * 0.22, H * 0.36, W * 0.78, H * 0.62, 3), new Rgb(1, 1, 1, 0.2f));  // roof
                    c2.Shape(Round(W * 0.24, H * 0.62, W * 0.76, H * 0.7, 3), new Rgb(0, 0, 0, 0.5f));   // rear window
                    c2.Shape(Round(W * 0.08, H * 0.92, W * 0.92, H * 0.95, 1), new Rgb(1, 1, 1, 0.8f));  // spoiler
                    c2.Shape(Round(W * 0.44, H * 0.04, W * 0.56, H * 0.26, 1), new Rgb(1, 1, 1, 0.22f)); // hood stripe
                }
                else
                {
                    c2.Shape(Disc(W / 2.0, H * 0.5, W * 0.14), new Rgb(0, 0, 0, 0.55f));                 // the driver's helmet
                    c2.Shape(Round(W * 0.36, H * 0.6, W * 0.64, H * 0.66, 2), new Rgb(1, 1, 1, 0.6f));   // the seat back
                }
                return c2.ToTex("UI car top " + (kart ? "kart" : "car"));
            });
        }

        /// <summary>The menus' action bar: a vertical gradient (glossy navy on the broadcast, near black in Clean), stretched.</summary>
        public static ArtTex Bar(UiTheme th)
        {
            return Cached("bar/" + th, () =>
            {
                var cv = new Canvas(4, 64, 1);
                bool tv = th == UiTheme.Broadcast;
                cv.Shape((x, y) => true, tv ? VGrad(0, 64, (0, Rgb.Hex("#2a4f9e")), (0.48, Rgb.Hex("#132c66")), (0.52, Rgb.Hex("#0a1838")), (1, Rgb.Hex("#081430")))
                    : VGrad(0, 64, (0, Rgb.Hex("#121826")), (1, Rgb.Hex("#05070d"))));
                return cv.ToTex("UI bar " + th);
            });
        }

        /// <summary>A convex quad a, b, c, d (in order around it).</summary>
        public static Func<double, double, bool> Quad(double ax, double ay, double bx, double by, double cx, double cy, double dx, double dy) =>
            (x, y) =>
            {
                double c1 = (bx - ax) * (y - ay) - (by - ay) * (x - ax), c2 = (cx - bx) * (y - by) - (cy - by) * (x - bx),
                    c3 = (dx - cx) * (y - cy) - (dy - cy) * (x - cx), c4 = (ax - dx) * (y - dy) - (ay - dy) * (x - dx);
                return (c1 >= 0 && c2 >= 0 && c3 >= 0 && c4 >= 0) || (c1 <= 0 && c2 <= 0 && c3 <= 0 && c4 <= 0);
            };

        /// <summary>
        /// The game's flag mark for the title: a green flag on a pole, waving, with a checkered flag crossed behind it. h is the
        /// height in design pixels.
        /// </summary>
        public static ArtTex FlagMark(int h = 76)
        {
            return Cached("flagmark/" + h, () =>
            {
                int w = (int)(h * 1.25);
                var cv = new Canvas(w * D, h * D, D);
                double k = h / 76.0;
                Func<double, double, (double, double)> wave = (u, v) => (u, v + 3.2 * k * Math.Sin(u / (9 * k)));
                // the checkered flag behind, leaning left
                for (int y = 0; y < 5; y++)
                    for (int x = 0; x < 7; x++)
                    {
                        double ox = 8 * k, oy = 12 * k, c = 6 * k;
                        Func<double, double, (double, double)> at = (u, v) => { var (wx, wy) = wave(u * c, v * c); return (ox + wx - wy * 0.25, oy + wy + wx * 0.12); };
                        var (ax, ay) = at(x, y); var (bx, by) = at(x + 1, y); var (cx, cy) = at(x + 1, y + 1); var (dx, dy) = at(x, y + 1);
                        cv.Shape(Quad(ax, ay, bx, by, cx, cy, dx, dy), (x + y) % 2 == 0 ? Rgb.Hex("#f4f6fb") : Rgb.Hex("#111827"));
                    }
                cv.Shape(Quad(6 * k, 10 * k, 8.5 * k, 10 * k, 4 * k, 74 * k, 1.5 * k, 74 * k), Rgb.Hex("#c9cfdb"));
                // the green flag in front, leaning right
                {
                    double ox = 30 * k, oy = 6 * k, fw = 58 * k, fh = 38 * k;
                    for (int i = 0; i < 24; i++)
                    {
                        double u0 = fw * i / 24, u1 = fw * (i + 1) / 24;
                        var (ax, ay) = wave(u0, 0); var (bx, by) = wave(u1, 0);
                        float shade = (float)(0.5 + 0.5 * Math.Cos(u0 / (9 * k)));
                        var col = Mix(Rgb.Hex("#1f8f50"), Rgb.Hex("#4fd98a"), shade);
                        cv.Shape(Quad(ox + ax, oy + ay, ox + bx, oy + by, ox + bx, oy + by + fh, ox + ax, oy + ay + fh), col);
                    }
                    cv.Shape(Quad(ox - 2 * k, oy - 2 * k, ox + 0.5 * k, oy - 2 * k, ox + 0.5 * k, 74 * k, ox - 2 * k, 74 * k), Rgb.Hex("#e7ebf3"));
                    cv.Shape(Disc(ox - 0.8 * k, oy - 3 * k, 2.6 * k), Gold);
                }
                return cv.ToTex("UI flag mark " + h);
            });
        }
    }
}
