using System;
using System.Collections.Generic;
using GreenFlag.Sim;

namespace GreenFlag.View
{
    public enum CarKind { Stock, Late, Kart, Pace }

    /// <summary>
    /// Step 45 car art: a low-poly body per car kind (stock car, late model, kart, pace car) lofted from cross-sections, and a
    /// painted livery per team with its number and sponsor. The body's texture coordinates point into one livery sheet laid
    /// out as below, so every team shares the same models and only the sheet changes.
    ///
    ///   sheet (512 x 256 at K = 1, row 0 at the bottom):
    ///   [0,128) x [0,256)    top view (hood, roof, deck lid), nose at the top
    ///   [128,384) x [0,64)   right side, nose to the right
    ///   [128,384) x [64,128) left side, nose to the left
    ///   [128,256) x [128,192) front, [256,384) x [128,192) back
    ///   [384,512) x [128,192) tyres and underside, [384,512) x [192,256) glass
    /// </summary>
    public static class CarArt
    {
        /// <summary>Sheet resolution multiplier (2 = 1024 x 512).</summary>
        public const int K = 2;
        public const int SheetW = 512 * K, SheetH = 256 * K;

        public static float Len => (float)(TrackLayout.CarL * ArtMesh.S);
        public static float Wid => (float)(TrackLayout.CarW * ArtMesh.S);
        public static float Hgt => (float)(TrackLayout.CarH * ArtMesh.S);

        public static CarKind KindFor(TrackDef t) => t.Kart ? CarKind.Kart : t.Late ? CarKind.Late : CarKind.Stock;

        // ---------------------------------------------------------------- liveries

        public enum Pattern { Swoosh, TwoTone, HoodBlock, TwinStripes, DoorSlash, FrontFade, Checkers, Pinstripe, BigHood, Chevrons }

        public sealed class Design
        {
            public Pattern Pattern;
            public string Sponsor;
            public Rgb Body, Trim, NumberFill, NumberEdge;
        }

        /// <summary>The ten team designs, in team order, over the slice's team colours (Looks.Teams). All sponsors are made up.</summary>
        public static readonly IReadOnlyList<Design> Designs = BuildDesigns();

        static IReadOnlyList<Design> BuildDesigns()
        {
            var pat = new[] { Pattern.Swoosh, Pattern.TwoTone, Pattern.HoodBlock, Pattern.TwinStripes, Pattern.DoorSlash, Pattern.FrontFade, Pattern.Checkers, Pattern.Pinstripe, Pattern.BigHood, Pattern.Chevrons };
            var spon = new[] { "Hi-Tide Motor Oil", "Bolt Energy", "Red Mesa Trucking", "Pinecrest Feed & Seed", "Ace Spark Plugs", "Cobalt Insurance", "Keystone Tire Co.", "Gator Cola", "Blue Moose Diner", "Summit Credit Union" };
            var list = new List<Design>();
            for (int i = 0; i < 10; i++)
            {
                var lv = Looks.Teams[i];
                bool lightBody = Luma(lv.Body) > 0.62f;
                list.Add(new Design
                {
                    Pattern = pat[i], Sponsor = spon[i], Body = lv.Body, Trim = lv.Stripe,
                    NumberFill = lightBody ? Rgb.Hex("#111827") : Rgb.Hex("#ffffff"),
                    NumberEdge = lightBody ? lv.Stripe : Rgb.Hex("#111111"),
                });
            }
            return list;
        }

        public static float Luma(Rgb c) => c.R * 0.3f + c.G * 0.59f + c.B * 0.11f;

        public static Design DesignFor(int team) => Designs[((team % Designs.Count) + Designs.Count) % Designs.Count];

        /// <summary>The short name painted on the hood and boards ("Bolt Energy" -> "BOLT").</summary>
        public static string ShortName(string sponsor)
        {
            var w = sponsor.Split(' ');
            return w[0].Length >= 4 || w.Length == 1 ? w[0] : w[0] + " " + w[1];
        }

        static readonly Dictionary<string, ArtTex> Sheets = new Dictionary<string, ArtTex>();

        /// <summary>The livery sheet for a car (cached: the twenty cars share ten designs and differ by number).</summary>
        public static ArtTex Livery(int team, int number, CarKind kind, string sponsor = null, bool pace = false)
        {
            string key = $"{team}/{number}/{kind}/{sponsor}/{pace}";
            lock (Sheets)
            {
                if (Sheets.TryGetValue(key, out var t)) return t;
                t = pace ? PaintPace() : Paint(DesignFor(team), number, kind, sponsor);
                Sheets[key] = t;
                return t;
            }
        }

        static ArtTex Paint(Design d, int number, CarKind kind, string sponsorOverride)
        {
            int k = K;
            var t = new ArtTex("Livery", SheetW, SheetH, d.Body) { Smooth = true, Repeat = false };
            string sponsor = sponsorOverride ?? d.Sponsor, shortName = ShortName(sponsor).ToUpperInvariant();
            string num = number > 0 ? number.ToString() : "";
            var dark = Rgb.Hex("#16181d");

            // --- pattern, painted into the top, both sides, front and back so seams line up
            // side helpers: z from -0.5 (tail) to 0.5 (nose), y 0-1 of the car's height; right side nose right, left side nose left
            void SideRect(double z0, double z1, double y0, double y1, Rgb c)
            {
                for (int s = 0; s < 2; s++)
                {
                    int bx = 128 * k, by = (s == 0 ? 0 : 64) * k;
                    double a = s == 0 ? z0 + 0.5 : 0.5 - z1, b = s == 0 ? z1 + 0.5 : 0.5 - z0;
                    t.Rect(bx + (int)(a * 256 * k), by + (int)(y0 * 64 * k), (int)Math.Ceiling((b - a) * 256 * k), (int)Math.Ceiling((y1 - y0) * 64 * k), c);
                }
            }
            void SidePoly(Rgb c, params (double z, double y)[] pts)
            {
                for (int s = 0; s < 2; s++)
                {
                    int bx = 128 * k, by = (s == 0 ? 0 : 64) * k;
                    var q = new (double, double)[pts.Length];
                    for (int i = 0; i < pts.Length; i++) q[i] = (bx + (s == 0 ? pts[i].z + 0.5 : 0.5 - pts[i].z) * 256 * k, by + pts[i].y * 64 * k);
                    t.Poly(c, q);
                }
            }
            // top helpers: x from -0.5 (left) to 0.5, z from -0.5 (tail) to 0.5 (nose)
            void TopRect(double x0, double x1, double z0, double z1, Rgb c) =>
                t.Rect((int)((x0 + 0.5) * 128 * k), (int)((z0 + 0.5) * 256 * k), (int)Math.Ceiling((x1 - x0) * 128 * k), (int)Math.Ceiling((z1 - z0) * 256 * k), c);
            void EndRect(bool front, double x0, double x1, double y0, double y1, Rgb c)
            {
                int bx = (front ? 128 : 256) * k, by = 128 * k;
                double a = front ? 0.5 - x1 : x0 + 0.5, b = front ? 0.5 - x0 : x1 + 0.5;
                t.Rect(bx + (int)(a * 128 * k), by + (int)(y0 * 64 * k), (int)Math.Ceiling((b - a) * 128 * k), (int)Math.Ceiling((y1 - y0) * 64 * k), c);
            }

            switch (d.Pattern)
            {
                case Pattern.Swoosh:
                    SidePoly(d.Trim, (-0.5, 0.18), (0.5, 0.42), (0.5, 0.5), (-0.5, 0.34));
                    TopRect(-0.5, 0.5, -0.12, 0.16, d.Trim); EndRect(false, -0.5, 0.5, 0.18, 0.34, d.Trim);
                    break;
                case Pattern.TwoTone:
                    SideRect(-0.5, 0.5, 0, 0.3, d.Trim); SideRect(-0.5, 0.5, 0.3, 0.34, dark);
                    EndRect(true, -0.5, 0.5, 0, 0.3, d.Trim); EndRect(false, -0.5, 0.5, 0, 0.3, d.Trim);
                    break;
                case Pattern.HoodBlock:
                    TopRect(-0.5, 0.5, 0.26, 0.5, d.Trim); TopRect(-0.5, 0.5, -0.06, 0.13, d.Trim); SideRect(0.3, 0.5, 0, 0.56, d.Trim);
                    EndRect(true, -0.5, 0.5, 0, 1, d.Trim);
                    break;
                case Pattern.TwinStripes:
                    foreach (double x in new[] { -0.17, 0.09 }) TopRect(x, x + 0.08, -0.5, 0.5, d.Trim);
                    foreach (double x in new[] { -0.17, 0.09 }) { EndRect(true, x, x + 0.08, 0, 1, d.Trim); EndRect(false, x, x + 0.08, 0, 1, d.Trim); }
                    SideRect(-0.5, 0.5, 0.06, 0.1, d.Trim);
                    break;
                case Pattern.DoorSlash:
                    SidePoly(d.Trim, (-0.2, 0.08), (-0.08, 0.08), (0.22, 0.56), (0.1, 0.56));
                    SidePoly(dark, (-0.5, 0), (0.5, 0), (0.5, 0.1), (-0.5, 0.1));
                    TopRect(-0.5, 0.5, 0.36, 0.42, d.Trim);
                    break;
                case Pattern.FrontFade:
                    SidePoly(d.Trim, (0.02, 0), (0.5, 0), (0.5, 0.6), (0.2, 0.6));
                    TopRect(-0.5, 0.5, 0.2, 0.5, d.Trim); EndRect(true, -0.5, 0.5, 0, 1, d.Trim);
                    break;
                case Pattern.Checkers:
                    for (int i = 0; i < 6; i++)
                        for (int j = 0; j < 4; j++)
                            if ((i + j) % 2 == 0) SideRect(-0.5 + i * 0.04, -0.46 + i * 0.04, 0.12 + j * 0.1, 0.22 + j * 0.1, d.Trim);
                    for (int i = 0; i < 8; i++) for (int j = 0; j < 3; j++) if ((i + j) % 2 == 0) TopRect(-0.5 + i * 0.125, -0.375 + i * 0.125, -0.5 + j * 0.05, -0.45 + j * 0.05, d.Trim);
                    break;
                case Pattern.Pinstripe:
                    SideRect(-0.5, 0.5, 0.44, 0.47, d.Trim); SideRect(-0.5, 0.5, 0.39, 0.4, d.Trim); SideRect(-0.5, 0.5, 0, 0.08, d.Trim.Shade(-0.2f));
                    TopRect(-0.03, 0.03, -0.5, 0.5, d.Trim);
                    break;
                case Pattern.BigHood:
                    TopRect(-0.5, 0.5, 0.22, 0.5, d.Trim); SideRect(-0.5, -0.3, 0, 0.56, d.Trim);
                    EndRect(false, -0.5, 0.5, 0, 1, d.Trim);
                    break;
                case Pattern.Chevrons:
                    for (int i = 0; i < 3; i++)
                    {
                        double z = -0.36 + i * 0.09;
                        SidePoly(d.Trim, (z, 0.04), (z + 0.04, 0.04), (z + 0.09, 0.3), (z + 0.04, 0.56), (z, 0.56), (z + 0.05, 0.3));
                    }
                    TopRect(-0.5, 0.5, -0.5, -0.4, d.Trim);
                    break;
            }

            // --- rocker panel and bumpers stay dark
            SideRect(-0.5, 0.5, 0, 0.05, dark);
            EndRect(true, -0.5, 0.5, 0, 0.12, dark); EndRect(false, -0.5, 0.5, 0, 0.12, dark);

            if (kind == CarKind.Kart)
            {
                // a kart: number plate on the nose and side pods, sponsor on the pods
                TopRect(-0.3, 0.3, 0.3, 0.46, Rgb.Hex("#f4f5f8"));
                t.TextFit(num, (int)(0.2 * 128 * k), (int)(0.8 * 256 * k), (int)(0.6 * 128 * k), (int)(0.16 * 256 * k), Rgb.Hex("#111111"), 6 * k);
                SideRect(-0.2, 0.2, 0.08, 0.5, Rgb.Hex("#f4f5f8"));
                DrawSideNumber(t, num, -0.2, 0.2, 0.08, 0.5, Rgb.Hex("#111111"), Rgb.Hex("#f4f5f8"));
                EndRect(true, -0.35, 0.35, 0.15, 0.7, Rgb.Hex("#f4f5f8"));
                DrawEndText(t, true, num, -0.35, 0.35, 0.15, 0.7, Rgb.Hex("#111111"));
            }
            else
            {
                // number on both doors (a white roundel behind it on the late models), on the roof, and small on the nose and tail
                if (kind == CarKind.Late) { SideRect(-0.16, 0.14, 0.1, 0.52, Rgb.Hex("#f4f5f8")); DrawSideNumber(t, num, -0.16, 0.14, 0.1, 0.52, Rgb.Hex("#111111"), Rgb.Hex("#f4f5f8")); }
                else DrawSideNumber(t, num, -0.2, 0.18, 0.08, 0.53, d.NumberFill, d.NumberEdge);
                // roof number, readable from behind (the follow camera)
                int rx = (int)(0.1 * 128 * k), ry = (int)((0.5 - 0.06) * 256 * k), rw = (int)(0.8 * 128 * k), rh = (int)(0.16 * 256 * k);
                t.Rect(rx, ry, rw, rh, Rgb.Hex("#f4f5f8"));
                t.TextFit(num, rx, ry, rw, rh, Rgb.Hex("#111111"), 8 * k);
                // sponsor across the hood, readable from behind
                int hx = (int)(0.08 * 128 * k), hy = (int)((0.5 + 0.3) * 256 * k), hw = (int)(0.84 * 128 * k), hh = (int)(0.12 * 256 * k);
                t.TextFit(shortName, hx, hy, hw, hh, d.NumberFill, 4 * k, true);
                // sponsor on the rear quarter panels
                SideText(t, shortName, -0.46, -0.22, 0.12, 0.46, d.NumberFill);
                // contingency decals ahead of the front wheels
                SideRect(0.24, 0.32, 0.12, 0.2, Rgb.Hex("#f4f5f8")); SideRect(0.24, 0.32, 0.22, 0.3, Rgb.Hex("#e9b52f"));
                // headlight and tail light decals (stock cars wear stickers)
                foreach (double x in new[] { -0.4, 0.22 }) { EndRect(true, x, x + 0.18, 0.28, 0.4, Rgb.Hex("#f2f0d8")); EndRect(false, x, x + 0.18, 0.32, 0.44, Rgb.Hex("#c81e24")); }
                EndRect(true, -0.3, 0.3, 0.12, 0.24, Rgb.Hex("#111111"));    // grille
                DrawEndText(t, false, num, -0.2, 0.2, 0.46, 0.66, d.NumberFill);
            }

            // tyres/underside and glass
            t.Rect(384 * k, 128 * k, 128 * k, 64 * k, Rgb.Hex("#16181d"));
            t.Rect(384 * k + 8 * k, 128 * k + 20 * k, 112 * k, 24 * k, Rgb.Hex("#2a2d35"));     // sidewall band
            t.Rect(384 * k, 192 * k, 128 * k, 64 * k, Rgb.Hex("#121a26"));
            t.Poly(new Rgb(0.7f, 0.82f, 1f, 0.25f), (390 * k, 250 * k), (440 * k, 250 * k), (420 * k, 196 * k), (400 * k, 196 * k));
            t.Grain(0.025f, 7, 0, 0, 384 * k, 256 * k);
            return t;
        }

        static void DrawSideNumber(ArtTex t, string num, double z0, double z1, double y0, double y1, Rgb fill, Rgb edge)
        {
            int k = K;
            for (int s = 0; s < 2; s++)
            {
                int bx = 128 * k, by = (s == 0 ? 0 : 64) * k;
                double a = s == 0 ? z0 + 0.5 : 0.5 - z1;
                int x = bx + (int)(a * 256 * k), y = by + (int)(y0 * 64 * k), w = (int)((z1 - z0) * 256 * k), h = (int)((y1 - y0) * 64 * k);
                int sc = 8 * k;
                while (sc > 1 && (ArtTex.TextWidth(num, sc) + 3 * sc > w || 7 * sc + sc > h)) sc--;
                t.TextOutlined(num, x + (w - ArtTex.TextWidth(num, sc)) / 2 - sc, y + (h - 7 * sc) / 2, sc, fill, edge, true);
            }
        }

        static void SideText(ArtTex t, string s, double z0, double z1, double y0, double y1, Rgb c)
        {
            int k = K;
            for (int side = 0; side < 2; side++)
            {
                int bx = 128 * k, by = (side == 0 ? 0 : 64) * k;
                double a = side == 0 ? z0 + 0.5 : 0.5 - z1;
                t.TextFit(s, bx + (int)(a * 256 * k), by + (int)(y0 * 64 * k), (int)((z1 - z0) * 256 * k), (int)((y1 - y0) * 64 * k), c, 3 * k, true);
            }
        }

        static void DrawEndText(ArtTex t, bool front, string s, double x0, double x1, double y0, double y1, Rgb c)
        {
            int k = K, bx = (front ? 128 : 256) * k, by = 128 * k;
            double a = front ? 0.5 - x1 : x0 + 0.5;
            t.TextFit(s, bx + (int)(a * 128 * k), by + (int)(y0 * 64 * k), (int)((x1 - x0) * 128 * k), (int)((y1 - y0) * 64 * k), c, 4 * k);
        }

        static ArtTex PaintPace()
        {
            int k = K;
            var white = Looks.PaceCar.Body; var gold = Looks.PaceCar.Stripe;
            var t = new ArtTex("Pace livery", SheetW, SheetH, white) { Repeat = false };
            // a gold band down each side and PACE CAR on the doors and the hood
            for (int s = 0; s < 2; s++) t.Rect(128 * k, (s * 64 + 14) * k, 256 * k, 8 * k, gold);
            for (int s = 0; s < 2; s++) t.TextFit("PACE CAR", 128 * k + 64 * k, (s * 64 + 24) * k, 128 * k, 14 * k, Rgb.Hex("#1b2a4a"), 3 * k, true);
            t.TextFit("PACE", 10 * k, 205 * k, 108 * k, 30 * k, Rgb.Hex("#1b2a4a"), 4 * k, true);
            t.Rect(384 * k, 128 * k, 128 * k, 64 * k, Rgb.Hex("#16181d"));
            t.Rect(384 * k, 192 * k, 128 * k, 64 * k, Rgb.Hex("#121a26"));
            t.Grain(0.02f, 9, 0, 0, 384 * k, 256 * k);
            return t;
        }

        // ---------------------------------------------------------------- bodies

        /// <summary>One cross-section of the body: where along the car (-0.5 tail to 0.5 nose) and its shape, as fractions of the car's size.</summary>
        readonly struct Station
        {
            public readonly double Z, HalfW, Sill, Belt, Roof, RoofHalfW;
            public Station(double z, double hw, double sill, double belt, double roof = -1, double rhw = -1)
            { Z = z; HalfW = hw; Sill = sill; Belt = belt; Roof = roof < 0 ? belt : roof; RoofHalfW = rhw < 0 ? hw * 0.88 : rhw; }
            public bool Cabin => Roof > Belt + 0.03;
        }

        static readonly Station[] StockBody =
        {
            new Station(-0.5, 0.45, 0.14, 0.5), new Station(-0.47, 0.5, 0.12, 0.57), new Station(-0.3, 0.5, 0.12, 0.57),
            new Station(-0.2, 0.5, 0.12, 0.57, 0.62, 0.38), new Station(-0.04, 0.5, 0.12, 0.57, 0.98, 0.33), new Station(0.1, 0.5, 0.12, 0.57, 0.98, 0.33),
            new Station(0.27, 0.5, 0.12, 0.56, 0.6, 0.39), new Station(0.4, 0.49, 0.12, 0.5), new Station(0.5, 0.44, 0.2, 0.36),
        };

        static readonly Station[] LateBody =
        {
            new Station(-0.5, 0.48, 0.12, 0.6), new Station(-0.3, 0.5, 0.12, 0.6), new Station(-0.22, 0.5, 0.12, 0.6, 0.66, 0.36),
            new Station(-0.06, 0.5, 0.12, 0.6, 1.0, 0.31), new Station(0.1, 0.5, 0.12, 0.6, 1.0, 0.33), new Station(0.24, 0.5, 0.12, 0.6, 0.63, 0.4),
            new Station(0.44, 0.48, 0.13, 0.5), new Station(0.5, 0.45, 0.18, 0.4),
        };

        static readonly Station[] PaceBody =
        {
            new Station(-0.5, 0.44, 0.16, 0.48), new Station(-0.42, 0.48, 0.14, 0.54), new Station(-0.3, 0.48, 0.14, 0.54),
            new Station(-0.2, 0.48, 0.14, 0.54, 0.7, 0.4), new Station(-0.06, 0.48, 0.14, 0.54, 0.92, 0.38), new Station(0.1, 0.48, 0.14, 0.54, 0.92, 0.38),
            new Station(0.24, 0.48, 0.14, 0.53, 0.58, 0.42), new Station(0.42, 0.47, 0.15, 0.48), new Station(0.5, 0.42, 0.2, 0.38),
        };

        /// <summary>The body for a kind, in metres, nose toward +z, wheels on y = 0. Textured with the livery sheet.</summary>
        public static ArtMesh Body(CarKind kind)
        {
            if (kind == CarKind.Kart) return KartBody();
            var m = Loft(kind == CarKind.Late ? LateBody : kind == CarKind.Pace ? PaceBody : StockBody, Len, Wid, Hgt);
            if (kind == CarKind.Stock)
            {
                // rear spoiler: a blade across the deck lid in the body colour (top region UVs) on two dark stands
                float y = Hgt * 0.57f, z = -Len * 0.47f;
                AddBlade(m, new P3(0f, y + Hgt * 0.06f, z), Wid * 0.94f, Hgt * 0.13f, 0.24f);
                // front splitter
                m.Box(new P3(0f, Hgt * 0.1f, Len * 0.47f), new P3(Wid * 0.9f, Hgt * 0.05f, Len * 0.06f), Rgb.Hex("#ffffff"), 0);
                SetUv(m, m.Count - 24, TyreUv);
            }
            else if (kind == CarKind.Late)
            {
                // late models wear a tall flat spoiler
                float y = Hgt * 0.6f, z = -Len * 0.48f;
                AddBlade(m, new P3(0f, y + Hgt * 0.12f, z), Wid * 0.96f, Hgt * 0.24f, 0.05f);
            }
            return m;
        }

        static readonly (float u, float v) TyreUv = (448f / 512, 140f / 256), GlassUv = (450f / 512, 230f / 256);

        static void SetUv(ArtMesh m, int from, (float u, float v) uv)
        {
            for (int i = from; i < m.Count; i++) m.UV[i] = uv;
        }

        static void AddBlade(ArtMesh m, P3 c, float w, float h, float lean)
        {
            int from = m.Count;
            m.Box(c, new P3(w, h, 0.06f), Rgb.Hex("#ffffff"));
            // tilt it back: shear the top edge
            for (int i = from; i < m.Count; i++)
                if (m.V[i].Y > c.Y) m.V[i] = new P3(m.V[i].X, m.V[i].Y, m.V[i].Z - lean);
            // paint it with the deck lid's colour (top region, tail end)
            for (int i = from; i < m.Count; i++) m.UV[i] = ((m.V[i].X / Wid + 0.5f) * 128 / 512, 6f / 256);
        }

        static ArtMesh Loft(Station[] st, float L, float W, float H)
        {
            var m = new ArtMesh();
            var white = Rgb.Hex("#ffffff");
            // cross-section ring per station: right sill, right side, right shoulder, right roof edge, then the left side mirrored
            P3[] Ring(Station s)
            {
                float z = (float)(s.Z * L), hw = (float)(s.HalfW * W);
                float sill = (float)(s.Sill * H), belt = (float)(s.Belt * H), roof = (float)(s.Roof * H), rhw = (float)(s.RoofHalfW * W);
                float side = sill + (belt - sill) * 0.4f;
                return new[]
                {
                    new P3(hw * 0.93f, sill, z), new P3(hw, side, z), new P3(hw * 0.97f, belt, z), new P3(rhw, roof, z),
                    new P3(-rhw, roof, z), new P3(-hw * 0.97f, belt, z), new P3(-hw, side, z), new P3(-hw * 0.93f, sill, z),
                };
            }
            var rings = new P3[st.Length][];
            for (int i = 0; i < st.Length; i++) rings[i] = Ring(st[i]);
            for (int i = 0; i + 1 < st.Length; i++)
            {
                var a = rings[i]; var b = rings[i + 1];
                bool cabin = st[i].Cabin && st[i + 1].Cabin;
                for (int e = 0; e < 8; e++)
                {
                    int e1 = (e + 1) % 8;
                    // quad: a[e], b[e], b[e1], a[e1]
                    var p0 = a[e]; var p1 = b[e]; var p2 = b[e1]; var p3 = a[e1];
                    if ((p0 - p3).Length < 1e-4f && (p1 - p2).Length < 1e-4f) continue;
                    // outward normal (the ring runs round the section so that edge x +z points out)
                    var n = P3.Cross(p3 - p0, p1 - p0).Normalized;
                    bool glass = false;
                    if (e == 2 || e == 4) glass = st[i].Cabin || st[i + 1].Cabin;            // greenhouse sides
                    if (e == 3 && cabin && Math.Abs((st[i + 1].Roof - st[i].Roof) * H) > Math.Abs((st[i + 1].Z - st[i].Z) * L) * 0.3) glass = true;   // windshield, back glass
                    if (e == 7)
                    {
                        // underside
                        m.Quad(p0, p3, p2, p1, TyreUv, TyreUv, TyreUv, TyreUv, white);
                        continue;
                    }
                    if (glass) { m.Quad(p0, p3, p2, p1, GlassUv, GlassUv, GlassUv, GlassUv, white); continue; }
                    m.Quad(p0, p3, p2, p1, Proj(p0, n, L, W, H), Proj(p3, n, L, W, H), Proj(p2, n, L, W, H), Proj(p1, n, L, W, H), white);
                }
            }
            // caps
            Cap(m, rings[0], new P3(0f, 0f, -1f), L, W, H, true);
            Cap(m, rings[st.Length - 1], new P3(0f, 0f, 1f), L, W, H, false);
            return m;
        }

        static void Cap(ArtMesh m, P3[] ring, P3 n, float L, float W, float H, bool back)
        {
            var white = Rgb.Hex("#ffffff");
            float cx = 0, cy = 0; foreach (var p in ring) cy += p.Y; cy /= ring.Length;
            var c = new P3(cx, cy, ring[0].Z);
            int ci = m.Add(c, n, Proj(c, n, L, W, H).u, Proj(c, n, L, W, H).v, white);
            int b = m.Count;
            foreach (var p in ring) { var uv = Proj(p, n, L, W, H); m.Add(p, n, uv.u, uv.v, white); }
            for (int i = 0; i < ring.Length; i++)
                if (back) m.Tri(ci, b + i, b + (i + 1) % ring.Length);
                else m.Tri(ci, b + (i + 1) % ring.Length, b + i);
        }

        /// <summary>Texture coordinates for a body point: projected along the face's main axis into that region of the sheet.</summary>
        static (float u, float v) Proj(P3 p, P3 n, float L, float W, float H)
        {
            float ax = Math.Abs(n.X), ay = Math.Abs(n.Y), az = Math.Abs(n.Z);
            float zf = Clamp01(p.Z / L + 0.5f), xf = Clamp01(p.X / W + 0.5f), yf = Clamp01(p.Y / H);
            if (ay >= ax && ay >= az) return (xf * 128 / 512, zf);                                                   // top
            if (ax >= az) return n.X > 0 ? ((128 + zf * 256) / 512, yf * 64 / 256) : ((128 + (1 - zf) * 256) / 512, (64 + yf * 64) / 256);
            return n.Z > 0 ? ((128 + (1 - xf) * 128) / 512, (128 + yf * 64) / 256) : ((256 + xf * 128) / 512, (128 + yf * 64) / 256);
        }

        static float Clamp01(float f) => f < 0.004f ? 0.004f : f > 0.996f ? 0.996f : f;

        static ArtMesh KartBody()
        {
            // a kart: low tray, nose cone, side pods, seat, a driver with a helmet in the team colour, and a bumper behind
            float L = Len, W = Wid, H = Hgt;
            var m = new ArtMesh();
            var white = Rgb.Hex("#ffffff");
            int from;
            // tray (dark)
            from = m.Count; m.Box(new P3(0f, H * 0.1f, 0f), new P3(W * 0.62f, H * 0.06f, L * 0.86f), white); SetUv(m, from, TyreUv);
            // nose cone: lofted wedge in livery
            var nose = Loft(new[] { new Station(-0.5, 0.42, 0.0, 0.5), new Station(0.1, 0.42, 0.0, 0.42), new Station(0.5, 0.3, 0.05, 0.2) }, L * 0.26f, W * 0.95f, H * 0.6f);
            Shift(nose, new P3(0f, H * 0.08f, L * 0.36f)); m.Append(nose);
            // side pods
            foreach (int s in new[] { -1, 1 })
            {
                var pod = Loft(new[] { new Station(-0.5, 0.4, 0.0, 0.7), new Station(0.4, 0.4, 0.0, 0.7), new Station(0.5, 0.3, 0.1, 0.5) }, L * 0.36f, W * 0.3f, H * 0.5f);
                Shift(pod, new P3(s * W * 0.36f, H * 0.1f, -L * 0.02f)); FixPodUv(pod, s); m.Append(pod);
            }
            // rear bumper (dark)
            from = m.Count; m.Box(new P3(0f, H * 0.2f, -L * 0.46f), new P3(W * 0.9f, H * 0.12f, L * 0.06f), white); SetUv(m, from, TyreUv);
            // seat (dark), the driver in a suit of the trim colour and a helmet of the body colour with a dark visor
            from = m.Count; m.Box(new P3(0f, H * 0.28f, -L * 0.14f), new P3(W * 0.36f, H * 0.3f, L * 0.12f), white); SetUv(m, from, TyreUv);
            from = m.Count; m.Box(new P3(0f, H * 0.48f, -L * 0.1f), new P3(W * 0.3f, H * 0.36f, L * 0.1f), white);
            for (int i = from; i < m.Count; i++) m.UV[i] = (0.5f * 128 / 512, 0.02f);
            from = m.Count; m.Box(new P3(0f, H * 0.78f, -L * 0.09f), new P3(W * 0.2f, H * 0.24f, L * 0.07f), white);
            for (int i = from; i < m.Count; i++) m.UV[i] = (0.1f * 128 / 512, 0.55f);
            from = m.Count; m.Box(new P3(0f, H * 0.8f, -L * 0.055f), new P3(W * 0.16f, H * 0.08f, L * 0.01f), white); SetUv(m, from, GlassUv);
            // steering wheel
            from = m.Count; m.Box(new P3(0f, H * 0.5f, L * 0.08f), new P3(W * 0.18f, H * 0.14f, L * 0.02f), white); SetUv(m, from, TyreUv);
            return m;
        }

        static void FixPodUv(ArtMesh pod, int side)
        {
            // pods are narrow: map their outer face onto the side region where the kart's number sits
            for (int i = 0; i < pod.Count; i++)
            {
                var n = pod.N[i];
                if (Math.Abs(n.X) > 0.7f && Math.Sign(n.X) == side)
                {
                    float zf = Clamp01(pod.V[i].Z / (Len * 0.36f) + 0.5f) * 0.5f + 0.25f - 0.03f, yf = Clamp01((pod.V[i].Y - Hgt * 0.1f) / (Hgt * 0.5f)) * 0.5f + 0.05f;
                    pod.UV[i] = side > 0 ? ((128 + zf * 256) / 512, yf * 64 / 256) : ((128 + (1 - zf) * 256) / 512, (64 + yf * 64) / 256);
                }
            }
        }

        static void Shift(ArtMesh m, P3 d)
        {
            for (int i = 0; i < m.Count; i++) m.V[i] = m.V[i] + d;
        }

        /// <summary>Where the wheels sit for a kind (centre, in metres from the car's ground centre) and their radius and width.</summary>
        public static (P3 at, float r, float w)[] Wheels(CarKind kind)
        {
            float L = Len, W = Wid, H = Hgt;
            float r = kind == CarKind.Kart ? H * 0.17f : H * 0.2f, w = kind == CarKind.Kart ? W * 0.2f : W * 0.15f;
            float x = kind == CarKind.Kart ? W * 0.44f : W * 0.43f, zf = kind == CarKind.Kart ? L * 0.3f : L * 0.31f, zb = kind == CarKind.Kart ? L * 0.34f : L * 0.3f;
            return new[] { (new P3(-x, r, zf), r, w), (new P3(x, r, zf), r, w), (new P3(-x, r, -zb), r * (kind == CarKind.Kart ? 1.1f : 1f), w * (kind == CarKind.Kart ? 1.3f : 1f)), (new P3(x, r, -zb), r * (kind == CarKind.Kart ? 1.1f : 1f), w * (kind == CarKind.Kart ? 1.3f : 1f)) };
        }

        /// <summary>The height of the body's pivot (it rolls and pitches about this point at axle height).</summary>
        public static float Pivot => Hgt * 0.2f;

        /// <summary>Where the brake lights sit (left and right, at the tail) and the roof height (for the pace car's light bar).</summary>
        public static P3 BrakeLight(CarKind kind, int side) => kind == CarKind.Kart ? new P3(side * Wid * 0.2f, Hgt * 0.26f, -Len * 0.5f) : new P3(side * Wid * 0.3f, Hgt * (kind == CarKind.Late ? 0.44f : 0.4f), -Len * 0.5f - 0.02f);
        public static float RoofY(CarKind kind) => kind == CarKind.Pace ? Hgt * 0.92f : kind == CarKind.Late ? Hgt : Hgt * 0.98f;

        /// <summary>A wheel: an eight-sided drum of radius r and width w, axle along x, centred on the origin.</summary>
        public static ArtMesh Wheel(float r, float w)
        {
            var m = new ArtMesh();
            var white = Rgb.Hex("#ffffff");
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                double a0 = i * Math.PI * 2 / n, a1 = (i + 1) * Math.PI * 2 / n;
                var p0 = new P3(-w / 2, (float)Math.Cos(a0) * r, (float)Math.Sin(a0) * r); var p1 = new P3(-w / 2, (float)Math.Cos(a1) * r, (float)Math.Sin(a1) * r);
                var q0 = new P3(w / 2, p0.Y, p0.Z); var q1 = new P3(w / 2, p1.Y, p1.Z);
                m.Quad(p0, p1, q1, q0, TyreUv, TyreUv, TyreUv, TyreUv, white);
            }
            // hub caps: silver discs
            foreach (int s in new[] { -1, 1 })
            {
                var c = m.Add(new P3(s * w / 2 * 1.01f, 0f, 0f), new P3(s, 0, 0), 0.5f, 0.5f, white);
                int b = m.Count;
                for (int i = 0; i < n; i++) { double a = i * Math.PI * 2 / n; m.Add(new P3(s * w / 2 * 1.01f, (float)Math.Cos(a) * r * 0.55f, (float)Math.Sin(a) * r * 0.55f), new P3(s, 0, 0), 0.5f, 0.5f, Rgb.Hex("#c9ced8")); }
                m.C[c] = Rgb.Hex("#c9ced8");
                for (int i = 0; i < n; i++) if (s > 0) m.Tri(c, b + i, b + (i + 1) % n); else m.Tri(c, b + (i + 1) % n, b + i);
            }
            return m;
        }

        /// <summary>The hub cap vertices carry their colour and need a plain white texel: the wheel is drawn with this tiny sheet.</summary>
        public static readonly ArtTex WheelTex = MakeWheelTex();

        static ArtTex MakeWheelTex()
        {
            var t = new ArtTex("Wheel", 8, 8, Rgb.Hex("#16181d")) { Smooth = false };
            t.Put(4, 4, Rgb.Hex("#ffffff"));
            return t;
        }
    }
}
