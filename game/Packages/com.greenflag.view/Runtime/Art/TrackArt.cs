using System;
using System.Collections.Generic;
using GreenFlag.Sim;

namespace GreenFlag.View
{
    /// <summary>
    /// Step 45 track art: every track built from its layout in the current look, with painted textures instead of flat colour.
    /// Mown grass, grained asphalt with a rubbered groove and edge lines, the apron, pit road with stall boxes, a pit wall with
    /// a crew cart per team, a SAFER barrier with sponsor boards and a catch fence, grandstands full of fans, a flag stand over
    /// the start/finish line, light towers, kerbs on road course corners, trees round the outside and the track's name in the
    /// infield. All of it comes from the sim's track data, so new tracks get the same art. The engine turns the parts into
    /// meshes (TrackBuilder); the harness draws the same parts for the preview shots.
    /// </summary>
    public static class TrackArt
    {
        // heights in track units (one unit is 60 m)
        const double WallH = 0.025, FenceH = 0.075, StandDepth = 0.3, StandTop = 0.22;

        public static List<ArtPart> Build(TrackLayout l, LookDef look)
        {
            var parts = new List<ArtPart>();
            var white = Rgb.Hex("#ffffff");
            var tex = Textures(look);
            bool oval = !l.Track.IsPath;
            // board Q168: a wet track has darker, shiny asphalt and soaked grass; at night the tower lamps glow
            bool wet = l.Track.Cond == TrackCond.Rain, night = l.Track.Cond == TrackCond.Night;
            if (wet) tex = WetTextures(look);
            else if (night) tex = NightTextures(look);

            // grounds: one big plane, mown
            double pad = 10;
            var g0 = new Vec2(l.MinX - pad, l.MinZ - pad); var g1 = new Vec2(l.MaxX + pad, l.MaxZ + pad);
            var ground = new[] { g0, new Vec2(g1.X, g0.Z), g1, new Vec2(g0.X, g1.Z) };
            parts.Add(new ArtPart("Grounds", ArtMesh.Fan(ground, -0.002, white, 30), tex["grass"]));

            if (oval) parts.Add(new ArtPart("Infield", ArtMesh.Fan(l.Ring(TrackLayout.ApronLane), 0.0005, white, 24), tex["infield"]));
            else if (l.Track.Fig8)
                parts.Add(new ArtPart("Infield", ArtMesh.Ribbon(l, -(TrackLayout.TrackHW + 0.07) / TrackLayout.LaneW, -(TrackLayout.TrackHW + 0.5) / TrackLayout.LaneW, 0.0005, white, 24, 1, l.FrontU(0.05), l.FrontU(l.FrontStraight - 0.05), 24), tex["infield"]));

            parts.Add(new ArtPart("Apron", ArtMesh.Ribbon(l, TrackLayout.InnerLane, TrackLayout.ApronLane, 0.001, white, 16), tex["apron"]));
            parts.Add(new ArtPart("Asphalt", ArtMesh.Ribbon(l, TrackLayout.OuterLane, TrackLayout.InnerLane, 0.0015, white, 18), tex["asphalt"]));
            parts.Add(new ArtPart("Lane line", ArtMesh.Ribbon(l, TrackLayout.LaneLine - 0.03, TrackLayout.LaneLine + 0.03, 0.0018, Kit0.Over(look.LaneLine, look.Asphalt))));

            // road courses and kart circuits: red and white kerbs on both edges through the corners
            if (!oval) parts.Add(new ArtPart("Kerbs", Kerbs(l), tex["kerb"]));

            // pit road: the pad, the lane, stall boxes painted on the pad
            var pit = l.Shape.Pit;
            parts.Add(new ArtPart("Pit road", ArtMesh.Ribbon(l, TrackLayout.PitPadIn, TrackLayout.PitPadOut, 0.0012, white, 14, 1, l.FrontU(0.1), l.FrontU(l.FrontStraight - 0.1), 24), tex["pit"]));
            var lane = new List<Vec2>();
            for (int i = 0; i <= 48; i++) { double s = pit.E0 + (pit.X1 - pit.E0) * i / 48; lane.Add(l.AtDist(s, l.PitRoadLane(s)).P); }
            parts.Add(new ArtPart("Pit lane", ArtMesh.Line(lane, 0.05, 0.0013, look.Pit.Shade(0.08f))));
            parts.Add(new ArtPart("Pit wall", PitWall(l), tex["concrete"]));
            parts.Add(new ArtPart("Pit carts", PitCarts(l)));

            // the outside wall (broken where a figure-8 crosses itself), sponsor boards on its face, the catch fence on top
            var runs = WallRuns(l, TrackLayout.OuterLane + 0.05);
            parts.Add(new ArtPart("Wall", ArtMesh.Wall(runs, 0, WallH, white, 90, true, true), tex["wall"]));
            var cap = new ArtMesh();
            foreach (var r in runs) cap.Append(ArtMesh.Line(r, 0.004, WallH, look.Wall.Shade(-0.15f)));
            parts.Add(new ArtPart("Wall cap", cap));
            parts.Add(new ArtPart("Catch fence", ArtMesh.Wall(runs, WallH, FenceH, white, 10), tex["fence"]));

            // start/finish: a checkered band across the track and the flag stand above it
            parts.Add(new ArtPart("Start finish", StartFinish(l)));
            parts.Add(new ArtPart("Flag stand", FlagStand(l)));

            // grandstands: the front stretch, and the back stretch on ovals
            parts.Add(new ArtPart("Grandstand", Grandstand(l, l.StartFinishU, l.FrontStraight * 0.8), tex["crowd"]));
            if (oval) parts.Add(new ArtPart("Back grandstand", Grandstand(l, (l.FrontStraight * 1.5 + Math.PI * l.Track.R) / l.Perimeter, l.FrontStraight * 0.5), tex["crowd"]));
            parts.Add(new ArtPart("Stand frames", StandFrames(l, oval)));

            parts.Add(new ArtPart("Light towers", LightTowers(l, false)));
            parts.Add(new ArtPart("Lamps", LightTowers(l, true, night), null, night));
            parts.Add(new ArtPart("Trees", Trees(l, look, night ? 0.4f : 1f)));
            if (oval) parts.Add(new ArtPart("Infield name", InfieldName(l), NameTex(l.Track.Name)));
            return parts;
        }

        /// <summary>Kit.Over without the engine: a translucent colour flattened onto the one under it.</summary>
        static class Kit0
        {
            public static Rgb Over(Rgb top, Rgb under)
            {
                float a = top.A;
                return new Rgb(under.R + (top.R - under.R) * a, under.G + (top.G - under.G) * a, under.B + (top.B - under.B) * a);
            }
        }

        // ---------------------------------------------------------------- textures

        static readonly Dictionary<string, Dictionary<string, ArtTex>> TexCache = new Dictionary<string, Dictionary<string, ArtTex>>();

        /// <summary>The track textures for a look, painted once and cached.</summary>
        public static Dictionary<string, ArtTex> Textures(LookDef look)
        {
            lock (TexCache)
            {
                if (TexCache.TryGetValue(look.Key, out var d)) return d;
                d = new Dictionary<string, ArtTex>
                {
                    ["grass"] = Mown(look.Grounds, 11),
                    ["infield"] = Mown(look.Infield, 12),
                    ["asphalt"] = Asphalt(look),
                    ["apron"] = Apron(look),
                    ["pit"] = PitPad(look),
                    ["concrete"] = Concrete(look),
                    ["wall"] = WallBoards(look),
                    ["fence"] = Fence(),
                    ["crowd"] = Crowd(look),
                    ["kerb"] = Kerb(look),
                };
                TexCache[look.Key] = d;
                return d;
            }
        }

        static readonly Dictionary<string, Dictionary<string, ArtTex>> WetCache = new Dictionary<string, Dictionary<string, ArtTex>>();

        /// <summary>Board Q168: the track textures for a wet race: the look's set with soaked grass and wet, shiny asphalt and apron.</summary>
        public static Dictionary<string, ArtTex> WetTextures(LookDef look)
        {
            lock (WetCache)
            {
                if (WetCache.TryGetValue(look.Key, out var d)) return d;
                d = new Dictionary<string, ArtTex>(Textures(look))
                {
                    ["grass"] = Mown(look.Grounds.Shade(-0.32f), 11),
                    ["infield"] = Mown(look.Infield.Shade(-0.3f), 12),
                    ["asphalt"] = Wet(Asphalt(look), 41),
                    ["apron"] = Wet(Apron(look), 43),
                };
                WetCache[look.Key] = d;
                return d;
            }
        }

        static readonly Dictionary<string, Dictionary<string, ArtTex>> NightCache = new Dictionary<string, Dictionary<string, ArtTex>>();

        /// <summary>Board Q168: at night the floodlights are on the track, so the grounds beyond it fall away into the dark.</summary>
        public static Dictionary<string, ArtTex> NightTextures(LookDef look)
        {
            lock (NightCache)
            {
                if (NightCache.TryGetValue(look.Key, out var d)) return d;
                d = new Dictionary<string, ArtTex>(Textures(look))
                {
                    ["grass"] = Mown(look.Grounds.Shade(-0.62f), 11),
                    ["infield"] = Mown(look.Infield.Shade(-0.3f), 12),
                };
                NightCache[look.Key] = d;
                return d;
            }
        }

        /// <summary>Darkens a surface and lays shiny streaks along it (the sky in the water) and a few puddles.</summary>
        static ArtTex Wet(ArtTex t, uint seed)
        {
            t.Name += " wet";
            t.Rect(0, 0, t.W, t.H, new Rgb(0.02f, 0.03f, 0.06f, 0.32f));
            uint s = seed;
            uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
            // the sheen runs along the track (u), so streaks are long in x and thin in y
            for (int k = 0; k < 18; k++)
            {
                int y = (int)(Next() % (uint)t.H), x = (int)(Next() % (uint)t.W), len = t.W / 3 + (int)(Next() % (uint)(t.W / 2));
                float a = 0.10f + (Next() % 100) / 100f * 0.14f;
                for (int i = 0; i < len; i++) t.Set((x + i) % t.W, y, new Rgb(0.78f, 0.84f, 0.95f, a * (float)Math.Sin(Math.PI * i / len)));
            }
            for (int k = 0; k < 5; k++)
            {
                int cx = (int)(Next() % (uint)t.W), cy = (int)(Next() % (uint)t.H), r = 2 + (int)(Next() % 3);
                for (int y = -r; y <= r; y++)
                    for (int x = -2 * r; x <= 2 * r; x++)
                        if (x * x / 4.0 + y * y <= r * r) t.Set(((cx + x) % t.W + t.W) % t.W, ((cy + y) % t.H + t.H) % t.H, new Rgb(0.55f, 0.62f, 0.74f, 0.22f));
            }
            return t;
        }

        static ArtTex Mown(Rgb c, uint seed)
        {
            // broadcast-style mowing: two shades in wide bands, with a fine grain
            var t = new ArtTex("Grass", 128, 128, c);
            t.Rect(0, 0, 64, 128, c.Shade(0.07f));
            t.Grain(0.05f, seed);
            return t;
        }

        static ArtTex Asphalt(LookDef look)
        {
            // v = 0 at the wall, 1 at the inside edge; u repeats every 18 m
            var t = new ArtTex("Asphalt", 128, 256, look.Asphalt);
            t.Grain(0.07f, 21);
            // the rubbered groove: darker through the middle and low lanes
            for (int y = 0; y < 256; y++)
            {
                double v = y / 255.0, g = Math.Exp(-Math.Pow((v - 0.6) / 0.16, 2)) * 0.22;
                for (int x = 0; x < 128; x++) t.Set(x, y, new Rgb(0, 0, 0, (float)g));
            }
            // patch seams
            t.Rect(40, 0, 2, 256, look.Asphalt.Shade(-0.18f));
            // white line along the wall, yellow double line on the inside edge
            t.Rect(0, 3, 128, 4, Rgb.Hex("#eef0f4"));
            t.Rect(0, 244, 128, 3, Rgb.Hex("#f2c230")); t.Rect(0, 250, 128, 3, Rgb.Hex("#f2c230"));
            t.Repeat = true;
            return t;
        }

        static ArtTex Apron(LookDef look)
        {
            var t = new ArtTex("Apron", 64, 64, look.Apron);
            t.Grain(0.06f, 31);
            t.Rect(0, 0, 64, 3, look.Apron.Shade(-0.25f));
            return t;
        }

        static ArtTex PitPad(LookDef look)
        {
            // concrete with a stall box every 14 m (u) and the commitment line along the track side (v = 0)
            var c = look.Pit.Shade(0.12f);
            var t = new ArtTex("Pit road", 128, 128, c);
            t.Grain(0.05f, 41);
            t.Rect(0, 0, 128, 3, Rgb.Hex("#eef0f4"));
            t.Frame(10, 74, 108, 46, 3, Rgb.Hex("#f2c230"));
            t.Rect(0, 60, 128, 2, Rgb.Hex("#eef0f4"));
            return t;
        }

        static ArtTex Concrete(LookDef look)
        {
            var t = new ArtTex("Concrete", 64, 32, Rgb.Hex("#c9ccd2"));
            t.Grain(0.05f, 51);
            for (int x = 0; x < 64; x += 16) t.Rect(x, 0, 1, 32, Rgb.Hex("#9a9ea8"));
            t.Rect(0, 26, 64, 6, Rgb.Hex("#e9b52f"));
            return t;
        }

        /// <summary>The sponsor names on the wall boards and around the stands (all made up).</summary>
        public static readonly string[] Boards =
        {
            "HI-TIDE", "BOLT", "RED MESA", "PINECREST", "ACE PLUGS", "COBALT", "KEYSTONE", "GATOR COLA", "BLUE MOOSE", "SUMMIT",
        };

        static ArtTex WallBoards(LookDef look)
        {
            // a 90 m run of SAFER barrier: white panels, a dark kick strip and six sponsor boards
            var t = new ArtTex("Wall", 1024, 64, look.Wall);
            t.Grain(0.03f, 61);
            t.Rect(0, 0, 1024, 7, Rgb.Hex("#2a2d35"));
            var cols = new[] { "#1e4fb8", "#e0453a", "#111827", "#2fb36a", "#f2c94c", "#8b5cf6" };
            for (int i = 0; i < 6; i++)
            {
                int x = 8 + i * 170, w = 150;
                var bg = Rgb.Hex(cols[i]);
                t.Rect(x, 14, w, 40, bg);
                t.TextFit(Boards[(i * 3) % Boards.Length], x + 4, 16, w - 8, 36, CarArt.Luma(bg) > 0.6f ? Rgb.Hex("#111827") : Rgb.Hex("#ffffff"), 5, true);
            }
            for (int x = 0; x < 1024; x += 64) t.Rect(x, 7, 1, 57, look.Wall.Shade(-0.12f));
            return t;
        }

        static ArtTex Fence()
        {
            // a cut-out wire grid with a post every 10 m
            var t = new ArtTex("Fence", 64, 64, new Rgb(0, 0, 0, 0)) { Cutout = true, Smooth = false };
            var wire = Rgb.Hex("#9aa3b2");
            for (int i = 0; i < 64; i += 4) { t.Rect(i, 0, 1, 64, wire); t.Rect(0, i, 64, 1, wire); }
            t.Rect(0, 0, 3, 64, Rgb.Hex("#6b7280")); t.Rect(0, 61, 64, 3, Rgb.Hex("#6b7280"));
            return t;
        }

        static ArtTex Crowd(LookDef look)
        {
            // rows of fans in their drivers' colours over grey seats; drawn unlit so the stands read in shadow too
            var t = new ArtTex("Crowd", 256, 128, look.Stand.Shade(0.1f));
            uint s = 77;
            uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
            for (int row = 0; row < 16; row++)
            {
                int y = row * 8;
                t.Rect(0, y, 256, 2, look.Stand.Shade(-0.25f));
                for (int x = 1; x < 256; x += 3)
                {
                    if (Next() % 10 < 2) continue;   // empty seats
                    var shirt = Looks.Teams[(int)(Next() % 10)].Body.Shade(((Next() % 5) - 2) * 0.08f);
                    if (Next() % 4 == 0) shirt = Rgb.Hex(Next() % 2 == 0 ? "#f4f5f8" : "#20242c");
                    t.Rect(x, y + 2, 2, 3, shirt);
                    t.Rect(x, y + 5, 2, 2, Rgb.Hex(Next() % 3 == 0 ? "#3a2a1c" : "#e2b08a"));
                }
            }
            return t;
        }

        static ArtTex Kerb(LookDef look)
        {
            var t = new ArtTex("Kerb", 32, 8, look.Kerb) { Smooth = false };
            t.Rect(16, 0, 16, 8, Rgb.Hex("#f4f5f8"));
            return t;
        }

        static ArtTex NameTex(string name)
        {
            var t = new ArtTex("Infield name", 512, 64, new Rgb(0, 0, 0, 0)) { Repeat = false, Cutout = true };
            t.TextFit(name.ToUpperInvariant(), 4, 4, 504, 56, Rgb.Hex("#f4f5f8"), 8, true);
            return t;
        }

        // ---------------------------------------------------------------- pieces

        public static List<List<Vec2>> WallRuns(TrackLayout l, double lane)
        {
            var cross = new List<Vec2>();
            foreach (double cu in l.CrossoverU()) cross.Add(l.At(cu, 0).P);
            var runs = new List<List<Vec2>>(); var run = new List<Vec2>();
            foreach (var p in l.Ring(lane))
            {
                bool gap = false;
                foreach (var c in cross) if ((p - c).Length < 0.42) gap = true;
                if (gap) { if (run.Count > 1) runs.Add(run); run = new List<Vec2>(); }
                else run.Add(p);
            }
            if (run.Count > 1) runs.Add(run);
            return runs;
        }

        static ArtMesh Kerbs(TrackLayout l)
        {
            var m = new ArtMesh();
            var white = Rgb.Hex("#ffffff");
            int n = 560;
            var bend = new bool[n];
            for (int i = 0; i < n; i++)
            {
                double y0 = l.At((double)i / n, 0).Yaw, y1 = l.At((double)(i + 1) / n, 0).Yaw;
                double d = Math.Abs(Math.IEEERemainder(y1 - y0, Math.PI * 2)) / (l.Perimeter / n);
                bend[i] = d > 1.2;
            }
            foreach (var (a, b) in new[] { (TrackLayout.OuterLane, TrackLayout.OuterLane + 0.35), (TrackLayout.InnerLane, TrackLayout.InnerLane - 0.35) })
                for (int i = 0; i < n; i++)
                {
                    if (!bend[i]) continue;
                    int j = i; while (j < n && bend[j]) j++;
                    m.Append(ArtMesh.Ribbon(l, a, b, 0.0017, white, 4, 1, (double)i / n, (double)j / n, Math.Max(2, j - i)));
                    i = j;
                }
            return m;
        }

        static ArtMesh PitWall(TrackLayout l)
        {
            var g = l.Shape.Pit;
            const double lane = -3.8;
            var pts = new List<Vec2>();
            for (int i = 0; i <= 32; i++) pts.Add(l.AtDist(g.E1 + (g.X0 - g.E1) * i / 32, lane).P);
            var m = new ArtMesh();
            var white = Rgb.Hex("#ffffff");
            // two faces and a top, 1.1 m high and 0.4 m thick
            double h = 1.1 / ArtMesh.S, w = 0.2 / ArtMesh.S;
            var a = new List<Vec2>(); var b = new List<Vec2>();
            for (int i = 0; i < pts.Count; i++)
            {
                var d = pts[Math.Min(pts.Count - 1, i + 1)] - pts[Math.Max(0, i - 1)];
                double len = d.Length; var nn = new Vec2(-d.Z / len, d.X / len);
                a.Add(pts[i] + nn * w); b.Add(pts[i] - nn * w);
            }
            m.Append(ArtMesh.Wall(new List<List<Vec2>> { a }, 0, h, white, 16));
            m.Append(ArtMesh.Wall(new List<List<Vec2>> { b }, 0, h, white, 16, false));
            m.Append(ArtMesh.Strip(a, b, h, Rgb.Hex("#e9b52f"), 16));
            return m;
        }

        static ArtMesh PitCarts(TrackLayout l)
        {
            // a crew cart per team on the pit side of the wall, in team colours, with a dark tool box
            var g = l.Shape.Pit;
            var m = new ArtMesh();
            for (int i = 0; i < 10; i++)
            {
                double s = g.E1 + (g.X0 - g.E1) * (i + 0.5) / 10;
                var at = l.AtDist(s, -4.15);
                var c = ArtMesh.M(at.P);
                var team = Looks.Team(i);
                m.Box(new P3(c.X, 0.9f, c.Z), new P3(1.4f, 1.8f, 2.6f), team.Body, at.Yaw);
                m.Box(new P3(c.X, 2.1f, c.Z), new P3(1.6f, 0.15f, 3.0f), team.Stripe, at.Yaw);
                m.Box(new P3(c.X, 2.9f, c.Z), new P3(1.7f, 0.1f, 3.2f), Rgb.Hex("#f4f5f8"), at.Yaw);   // awning
                for (int k = -1; k <= 1; k += 2)
                    m.Box(new P3(c.X + (float)(Math.Cos(at.Yaw) * 0.7 * k), 2.5f, c.Z - (float)(Math.Sin(at.Yaw) * 0.7 * k)), new P3(0.08f, 0.8f, 0.08f), Rgb.Hex("#6b7280"), at.Yaw);
            }
            return m;
        }

        static ArtMesh StartFinish(TrackLayout l)
        {
            var m = new ArtMesh();
            var at = l.At(l.StartFinishU, 0);
            int cells = 10;
            double cw = TrackLayout.TrackHW * 2 / cells, cl = 0.012;
            for (int i = 0; i < cells; i++)
                for (int j = 0; j < 2; j++)
                {
                    var p = at.P + at.N * (-TrackLayout.TrackHW + cw * (i + 0.5)) + at.T * (cl * (j - 0.5));
                    m.Box(ArtMesh.M(p, 0.0021), new P3(cw * ArtMesh.S, 0.04, cl * ArtMesh.S), (i + j) % 2 == 0 ? Rgb.Hex("#eeeeee") : Rgb.Hex("#111111"), at.Yaw);
                }
            return m;
        }

        static ArtMesh FlagStand(TrackLayout l)
        {
            // two posts outside the track and a box over the outer lanes where the starter waves the flags
            var m = new ArtMesh();
            var at = l.At(l.StartFinishU, 0);
            var post = Rgb.Hex("#9aa3b2");
            var outer = at.P + at.N * (TrackLayout.TrackHW + 0.06);
            var inner = at.P + at.N * (TrackLayout.TrackHW - 0.06);
            float h = 9f;
            foreach (var p in new[] { outer, outer + at.T * 0.03 })
                m.Box(ArtMesh.M(p) + new P3(0f, h / 2, 0f), new P3(0.4f, h, 0.4f), post, at.Yaw);
            var mid = (outer + inner) * 0.5 + at.T * 0.015;
            m.Box(ArtMesh.M(mid) + new P3(0f, h + 1.2f, 0f), new P3((float)((outer - inner).Length * ArtMesh.S), 2.4f, 3.2f), Rgb.Hex("#1b2a4a"), at.Yaw);
            m.Box(ArtMesh.M(mid) + new P3(0f, h + 2.6f, 0f), new P3((float)((outer - inner).Length * ArtMesh.S) + 0.6f, 0.3f, 3.8f), Rgb.Hex("#e0453a"), at.Yaw);
            // the green flag
            m.Box(ArtMesh.M(inner + at.T * 0.015) + new P3(0f, h + 0.4f, 0f), new P3(0.05f, 1.2f, 1.6f), Rgb.Hex("#2fb36a"), at.Yaw);
            return m;
        }

        static ArtMesh Grandstand(TrackLayout l, double u, double length)
        {
            // a seating deck sloping up and away from the track, textured with the crowd (v = rows, u = 16 m of seats)
            var m = new ArtMesh();
            var white = Rgb.Hex("#ffffff");
            double arc0 = u * l.Perimeter - length / 2;
            int n = 16;
            double near = TrackLayout.OuterLane * TrackLayout.LaneW + 0.12, far = near + StandDepth;
            double y0 = 0.04, y1 = StandTop;   // track units: 2.4 m to 13 m up
            var a = new Vec2[n + 1]; var b = new Vec2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                var p = l.At((arc0 + length * i / n) / l.Perimeter, 0);
                a[i] = p.P + p.N * near; b[i] = p.P + p.N * far;
            }
            double run = 0;
            for (int i = 0; i < n; i++)
            {
                double seg = (a[i + 1] - a[i]).Length * ArtMesh.S;
                float u0 = (float)(run / 16), u1 = (float)((run + seg) / 16);
                run += seg;
                m.Quad(ArtMesh.M(a[i], y0), ArtMesh.M(b[i], y1), ArtMesh.M(b[i + 1], y1), ArtMesh.M(a[i + 1], y0), (u0, 0), (u0, 3), (u1, 3), (u1, 0), white);
            }
            return m;
        }

        static ArtMesh StandFrames(TrackLayout l, bool oval)
        {
            // the stands' front wall, back wall and roof, in the look's grey
            var m = new ArtMesh();
            var grey = Rgb.Hex("#8d94a3"); var roof = Rgb.Hex("#d9dde6");
            void One(double u, double length)
            {
                double near = TrackLayout.OuterLane * TrackLayout.LaneW + 0.12, far = near + StandDepth;
                double arc0 = u * l.Perimeter - length / 2;
                int n = 16;
                var a = new List<Vec2>(); var b = new List<Vec2>(); var r0 = new List<Vec2>(); var r1 = new List<Vec2>();
                for (int i = 0; i <= n; i++)
                {
                    var p = l.At((arc0 + length * i / n) / l.Perimeter, 0);
                    a.Add(p.P + p.N * near); b.Add(p.P + p.N * (far + 0.002)); r0.Add(p.P + p.N * (far - 0.1)); r1.Add(p.P + p.N * (far + 0.01));
                }
                m.Append(ArtMesh.Wall(new List<List<Vec2>> { a }, 0, 0.04, grey, 30, false));
                m.Append(ArtMesh.Wall(new List<List<Vec2>> { b }, 0, StandTop + 0.02, grey, 30));
                // a canopy over the top rows on posts
                m.Append(ArtMesh.Strip(r0, r1, StandTop + 0.06, roof, 30));
                for (int i = 0; i <= n; i += 4)
                    m.Box(ArtMesh.M(r0[i], (StandTop + 0.06) / 2 + 0.06), new P3(0.5f, (float)((StandTop + 0.06 - 0.12) * ArtMesh.S), 0.5f), grey);
            }
            One(l.StartFinishU, l.FrontStraight * 0.8);
            if (oval) One((l.FrontStraight * 1.5 + Math.PI * l.Track.R) / l.Perimeter, l.FrontStraight * 0.5);
            return m;
        }

        /// <summary>The light towers: the poles and heads (lamps false), or only the lamp faces (lamps true), which glow at night.</summary>
        static ArtMesh LightTowers(TrackLayout l, bool lamps, bool night = false)
        {
            var m = new ArtMesh();
            int n = l.Track.IsPath ? 6 : 8;
            var ring = l.Ring(0, 240);
            for (int i = 0; i < n; i++)
            {
                var p = l.At((i + 0.5) / n, 0);
                var at = p.P + p.N * (TrackLayout.TrackHW + 0.2);
                // road courses fold back on themselves: skip a tower that would stand on another part of the track
                bool clear = true;
                foreach (var q in ring) if ((q - at).Length < TrackLayout.TrackHW + 0.12) clear = false;
                if (!clear) continue;
                var c = ArtMesh.M(at);
                if (!lamps)
                {
                    m.Box(c + new P3(0f, 14f, 0f), new P3(0.6f, 28f, 0.6f), Rgb.Hex("#8d94a3"));
                    m.Box(c + new P3(0f, 28.5f, 0f), new P3(4.2f, 2.2f, 0.8f), Rgb.Hex("#2a2d35"), p.Yaw + Math.PI / 2);
                }
                else m.Box(c + new P3(0f, 28.5f, 0f) + new P3((float)(-p.N.X * 0.45), 0f, (float)(-p.N.Z * 0.45)), new P3(3.8f, 1.8f, 0.1f), Rgb.Hex(night ? "#fffdf0" : "#fff6d8"), p.Yaw + Math.PI / 2);
            }
            return m;
        }

        static ArtMesh Trees(TrackLayout l, LookDef look, float dark = 1f)
        {
            // pines scattered round the outside, never on the track, pit road or stands (seeded, so every visit looks the same)
            var m = new ArtMesh();
            var ring = l.Ring(0, 240);
            uint s = (uint)(l.Track.Id.GetHashCode() & 0x7fffffff) | 1u;
            s = 2166136261u; foreach (char ch in l.Track.Id) s = (s ^ ch) * 16777619u;
            double Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xffffff) / (double)0x1000000; }
            double x0 = l.MinX - 2.4, x1 = l.MaxX + 2.4, z0 = l.MinZ - 2.4, z1 = l.MaxZ + 2.4;
            int placed = 0;
            for (int tries = 0; tries < 900 && placed < 140; tries++)
            {
                var p = new Vec2(x0 + (x1 - x0) * Next(), z0 + (z1 - z0) * Next());
                double best = 1e9;
                foreach (var q in ring) best = Math.Min(best, (p - q).Length);
                if (best < 0.95) continue;
                // ovals keep the infield clear (it is inside the ring)
                if (!l.Track.IsPath && Inside(ring, p)) continue;
                double h = 9 + Next() * 8;
                var c = ArtMesh.M(p);
                var green = look.Grounds.Shade(-0.25f - (float)Next() * 0.15f).Scale(dark);
                m.Box(c + new P3(0f, 1.2f, 0f), new P3(0.7f, 2.4f, 0.7f), Rgb.Hex("#4a3424"));
                Cone(m, c + new P3(0f, 1.8f, 0f), (float)(h * 0.32), (float)h, green);
                placed++;
            }
            return m;
        }

        static bool Inside(IList<Vec2> ring, Vec2 p)
        {
            bool inside = false;
            for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
                if ((ring[i].Z > p.Z) != (ring[j].Z > p.Z) && p.X < (ring[j].X - ring[i].X) * (p.Z - ring[i].Z) / (ring[j].Z - ring[i].Z) + ring[i].X) inside = !inside;
            return inside;
        }

        static void Cone(ArtMesh m, P3 b, float r, float h, Rgb c)
        {
            const int n = 7;
            var top = b + new P3(0f, h, 0f);
            for (int i = 0; i < n; i++)
            {
                double a0 = i * Math.PI * 2 / n, a1 = (i + 1) * Math.PI * 2 / n;
                var p0 = b + new P3((float)Math.Cos(a0) * r, 0f, (float)Math.Sin(a0) * r);
                var p1 = b + new P3((float)Math.Cos(a1) * r, 0f, (float)Math.Sin(a1) * r);
                var nrm = P3.Cross(p1 - p0, top - p0).Normalized;
                if (nrm.Y < 0) nrm = nrm * -1;
                var shade = c.Shade(i % 2 == 0 ? 0.04f : -0.04f);
                int k = m.Add(p0, nrm, 0, 0, shade); m.Add(p1, nrm, 0, 0, shade); m.Add(top, nrm, 0, 0, shade);
                m.Tri(k, k + 2, k + 1);
            }
        }

        static ArtMesh InfieldName(TrackLayout l)
        {
            // the track's name mown into the infield, along the front stretch and readable from the stands
            var at = l.At(l.StartFinishU, 0);
            double inset = TrackLayout.TrackHW + 0.75, len = Math.Min(l.FrontStraight * 0.8, 2.0), w = len / 7;
            var c = at.P - at.N * inset;
            // from the stands (outside, +N) the viewer faces -N, so +T is to their right and the far side (-N) is the top of the text
            var a = c - at.T * (len / 2) + at.N * (w / 2); var b = c + at.T * (len / 2) + at.N * (w / 2);
            var d = c - at.T * (len / 2) - at.N * (w / 2); var e = c + at.T * (len / 2) - at.N * (w / 2);
            var m = new ArtMesh();
            var up = new P3(0f, 1f, 0f);
            var white = Rgb.Hex("#ffffff");
            int i0 = m.Add(ArtMesh.M(d, 0.0008), up, 0, 1, white); m.Add(ArtMesh.M(e, 0.0008), up, 1, 1, white);
            m.Add(ArtMesh.M(b, 0.0008), up, 1, 0, white); m.Add(ArtMesh.M(a, 0.0008), up, 0, 0, white);
            m.Tri(i0, i0 + 2, i0 + 1); m.Tri(i0, i0 + 3, i0 + 2);
            return m;
        }
    }
}
