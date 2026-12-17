using System;

namespace GreenFlag.View
{
    /// <summary>
    /// The 90s TV broadcast layer (board Q38: yes, on by default; Q37's note: a lasting switch between Clean and the broadcast).
    /// It sits over the Clean art: the TV palette (Looks.Tv), CRT scanlines, a dark vignette at the corners, the red LIVE bug at
    /// the top, and glossy blue panels with red plates in the HUD, as in the browser slice's `look-tv`. The switch is a setting
    /// saved with the game (PlayerPrefs key below); B flips it in a race. Everything here is plain data and images, so the
    /// harness renders the same layer for the preview shots.
    /// </summary>
    public static class Broadcast
    {
        /// <summary>The PlayerPrefs key that stores the switch (1 on, 0 off).</summary>
        public const string PrefKey = "gf.broadcast";
        /// <summary>On until the player turns it off (board Q38).</summary>
        public const bool DefaultOn = true;

        /// <summary>Scanline strength (alpha of the dark line every third pixel row) and vignette strength at the corners.</summary>
        public const float ScanAlpha = 0.16f, VignetteAlpha = 0.5f;

        // the slice's glossy blue panel: a gradient with a hard break at the middle, a light edge and a red plate
        public static readonly Rgb PanelTop = Rgb.Hex("#3a63bb"), PanelUpper = Rgb.Hex("#1a3a82"), PanelLower = Rgb.Hex("#0c1f50"), PanelBottom = Rgb.Hex("#14306e");
        public static readonly Rgb PanelEdge = Rgb.Hex("#8fb0ff"), PlateTop = Rgb.Hex("#ff4a50"), PlateBottom = Rgb.Hex("#b0141a"), LiveRed = Rgb.Hex("#e0242b");

        /// <summary>A tile of scanlines: rows 0 and 1 clear, row 2 dark. Tile it one texel per screen pixel, point sampled.</summary>
        public static ArtTex Scanlines()
        {
            var t = new ArtTex("Scanlines", 4, 3, new Rgb(0, 0, 0, 0)) { Smooth = false };
            for (int x = 0; x < 4; x++) t.Put(x, 2, new Rgb(0, 0, 0, ScanAlpha));
            return t;
        }

        /// <summary>The vignette, stretched over the whole screen: clear in the middle 58%, darkening to VignetteAlpha at the corners.</summary>
        public static ArtTex Vignette()
        {
            const int n = 128;
            var t = new ArtTex("Vignette", n, n, new Rgb(0, 0, 0, 0)) { Repeat = false };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    double dx = (x + 0.5) / n * 2 - 1, dy = (y + 0.5) / n * 2 - 1, r = Math.Sqrt(dx * dx + dy * dy) / Math.Sqrt(2);
                    double a = r < 0.58 ? 0 : Math.Min(1, (r - 0.58) / 0.42);
                    t.Put(x, y, new Rgb(0, 0, 0, (float)(a * a * VignetteAlpha)));
                }
            return t;
        }

        /// <summary>The LIVE bug: a red glossy badge with a white dot and LIVE in italics. Drawn centred at the top of the screen.</summary>
        public static ArtTex LiveBug()
        {
            var t = new ArtTex("Live bug", 84, 22, new Rgb(0, 0, 0, 0)) { Repeat = false };
            for (int y = 1; y < 21; y++)
            {
                float f = (y - 1) / 19f;
                t.Rect(1, y, 82, 1, Mix(Rgb.Hex("#8e0d12"), LiveRed, f));
            }
            t.Frame(0, 0, 84, 22, 1, Rgb.Hex("#ff8a8e"));
            t.Rect(2, 12, 80, 8, new Rgb(1, 1, 1, 0.18f));
            t.Disc(14, 11, 4, Rgb.Hex("#ffffff"));
            t.TextOutlined("LIVE", 26, 5, 2, Rgb.Hex("#ffffff"), Rgb.Hex("#5a0508"), true);
            return t;
        }

        /// <summary>The glossy panel colour at a height f (0 top, 1 bottom) of a HUD box.</summary>
        public static Rgb Panel(float f) =>
            f < 0.47f ? Mix(PanelTop, PanelUpper, f / 0.47f) : f < 0.53f ? PanelLower : Mix(PanelLower, PanelBottom, (f - 0.53f) / 0.47f);

        public static Rgb Mix(Rgb a, Rgb b, float f) => new Rgb(a.R + (b.R - a.R) * f, a.G + (b.G - a.G) * f, a.B + (b.B - a.B) * f, a.A + (b.A - a.A) * f);

        /// <summary>
        /// A vertical gradient strip for a glossy panel (1 x 32, row 0 at the bottom) that the engine stretches behind a HUD box.
        /// </summary>
        public static ArtTex PanelStrip()
        {
            var t = new ArtTex("Panel", 1, 32, PanelTop) { Repeat = false };
            for (int y = 0; y < 32; y++) t.Put(0, y, Panel(1 - (y + 0.5f) / 32));
            return t;
        }

        public static ArtTex PlateStrip()
        {
            var t = new ArtTex("Plate", 1, 16, PlateTop) { Repeat = false };
            for (int y = 0; y < 16; y++) t.Put(0, y, Mix(PlateBottom, PlateTop, (y + 0.5f) / 16));
            return t;
        }
    }
}
