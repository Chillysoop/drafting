using System.Collections.Generic;
using GreenFlag.Sim;
using GreenFlag.View;
using UnityEngine;
using static GreenFlag.Presentation.Skin;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// The race view's on-screen layer, painted on the race's UI Toolkit PaintSurface (board Q174): the scoring pylon, flag banners,
    /// the booth ticker, car numbers, the result card and the controls, in the browser slice's look (Skin). The hand and beats HUD (step 31) is HandHud, drawn on
    /// top. Keys are read here too (the panel's key events, through Input); with a hand in play the
    /// number keys and Space belong to the cards, so speed moves to [ and ].
    /// </summary>
    public sealed class RaceHud
    {
        readonly RaceView view;
        readonly List<PylonRow> rows = new List<PylonRow>();
        readonly List<TitleRow> titleRows = new List<TitleRow>();
        float pylonBottom;
        float scale = 1;

        static readonly Color PanelC = Hex("#090d18", 0.92f), Row = new Color(1, 1, 1, 0.035f), MeRow = Hex("#2fb36a", 0.22f);

        public RaceHud(RaceView view) { this.view = view; }

        /// <summary>A key for the race (camera, speed, look, autoplay...). The coach's box sees keys first; keys this does not
        /// act on go on to the hand HUD.</summary>
        public void Input(UiEvent e)
        {
            if (view.Driver == null || e.type != UiEventType.KeyDown) return;
            Keys(e);
        }

        public void Draw()
        {
            var d = view.Driver;
            if (d == null) return;
            if (view.LowRes != null) Image(new Rect(0, 0, Screen.width, Screen.height), view.LowRes, Color.white);
            scale = Mathf.Clamp(Screen.height / 1080f, 0.6f, 2f);
            // the 90s TV broadcast layer (board Q37/Q38): scanlines and vignette under the HUD, glossy blue HUD panels, LIVE bug
            Skin.Glossy = view.Look.Broadcast;
            // board Q168: rain streaks over the view on a wet track, under the broadcast layer and the HUD
            if (d.Race.Track.Cond == GreenFlag.Sim.TrackCond.Rain) Rain();
            if (view.Look.Broadcast) Crt();
            CarTags(d);
            PylonBox(d.Race);
            TitleBoxDraw(d.Race);
            Banner(d);
            Booth(d);
            Controls(d);
            if (view.Look.Broadcast) LiveBug();
            if (d.Race.Done) Result(d.Race);
        }

        static Texture2D scan, vignette, bug, rain;

        /// <summary>
        /// A small repeating texture copied side by side into one bigger texture (UI Toolkit draws a texture once, not tiled),
        /// so a full screen of it is a few dozen quads.
        /// </summary>
        static Texture2D Tiled(ArtTex t, int across, int down)
        {
            int w = t.W * across, h = t.H * down;
            var px = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    System.Array.Copy(t.Px, ((y % t.H) * t.W + x % t.W) * 4, px, (y * w + x) * 4, 4);
            var tx = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "GF " + t.Name + " tiled", hideFlags = HideFlags.DontSave };
            tx.LoadRawTextureData(px);
            tx.Apply(false, true);
            tx.filterMode = t.Smooth ? FilterMode.Bilinear : FilterMode.Point;
            tx.wrapMode = TextureWrapMode.Clamp;
            return tx;
        }

        /// <summary>Covers the screen with a texture in tiles of tw x th pixels, shifted down by offY (for falling rain).</summary>
        static void Tiles(Texture tex, float tw, float th, float offY)
        {
            float W = Screen.width, H = Screen.height;
            offY = ((offY % th) + th) % th;
            for (float y = offY - th; y < H; y += th)
                for (float x = 0; x < W; x += tw)
                    Image(new Rect(x, y, tw, th), tex, Color.white);
        }

        /// <summary>Board Q168: the rain layer, about one texel per two pixels and falling down the screen.</summary>
        void Rain()
        {
            if (rain == null) rain = Tiled(RainLayer.Streaks(), 1, 1);
            float tw = rain.width * 2f, th = rain.height * 2f, fall = Time.time * RainLayer.Fall * Screen.height / th;
            Tiles(rain, tw, th, (fall % 1f) * th);
        }

        /// <summary>CRT scanlines (one texel per screen pixel, point sampled) and the dark corners, over the 3D view.</summary>
        void Crt()
        {
            if (scan == null) { var t = Broadcast.Scanlines(); scan = Tiled(t, Mathf.Max(1, 256 / t.W), Mathf.Max(1, 256 / t.H)); }
            if (vignette == null) vignette = Kit.Tex(Broadcast.Vignette());
            Tiles(scan, scan.width, scan.height, 0);
            Image(new Rect(0, 0, Screen.width, Screen.height), vignette, Color.white);
        }

        /// <summary>The red LIVE bug at the top centre, as on the slice.</summary>
        void LiveBug()
        {
            if (bug == null) { bug = Kit.Tex(Broadcast.LiveBug()); bug.filterMode = FilterMode.Point; }
            float k = Mathf.Max(1, Mathf.Round(scale * 2));
            Image(new Rect((Screen.width - bug.width * k) / 2, 14 * scale, bug.width * k, bug.height * k), bug, Color.white);
        }

        void Keys(UiEvent e)
        {
            var d = view.Driver;
            bool cards = view.Desk != null;
            switch (e.keyCode)
            {
                case KeyCode.C: view.Rig.Mode = CameraRig.Next(view.Rig.Mode); break;
                case KeyCode.Alpha1 when !cards: d.SpeedIndex = 0; break;
                case KeyCode.Alpha2 when !cards: d.SpeedIndex = 1; break;
                case KeyCode.Alpha3 when !cards: d.SpeedIndex = 2; break;
                case KeyCode.Alpha4 when !cards: d.SpeedIndex = 3; break;
                case KeyCode.Space when !cards: d.Paused = !d.Paused; break;
                case KeyCode.LeftBracket: d.SpeedIndex = Mathf.Max(0, d.SpeedIndex - 1); break;
                case KeyCode.RightBracket: d.SpeedIndex = Mathf.Min(RaceDriver.Speeds.Length - 1, d.SpeedIndex + 1); break;
                case KeyCode.A when cards: view.Autoplay = !view.Autoplay; break;
                case KeyCode.R when !view.InCareer: view.Restart(true); break;
                case KeyCode.Return when d.Race.Done:
                case KeyCode.KeypadEnter when d.Race.Done: view.FinishOrRestart(); break;
                case KeyCode.T when !view.InCareer: view.NextTrack(e.shift ? -1 : 1); break;
                case KeyCode.L: view.NextLook(); break;
                case KeyCode.F: d.Finish(); break;
                default: return;
            }
            e.Use();
        }

        void PylonBox(Race r)
        {
            float s = scale, x = 10 * s, y = 10 * s, w = 236 * s, rh = 27 * s, hh = 30 * s;
            int n = Screen.height < 700 ? 5 : 10;
            Pylon.Rows(r, n, rows);
            var (trk, right, flag) = Pylon.Header(r);
            var box = new Rect(x, y, w, hh + rows.Count * rh + 6 * s);
            // board Q189 art: the scoring tower as a broadcast panel, the flag state on a slanted plate across its top, each
            // position in its own little tile (the leader's gold)
            Slice(box, UiArt.Panel(Theme, tall: true), s, UiArt.PanelMargin);
            Color head = flag == PylonFlag.Green ? Green : flag == PylonFlag.Caution ? Amber : flag == PylonFlag.Final ? Ink : Hex("#3b4458");
            Color hi = flag == PylonFlag.Green ? GreenInk : flag == PylonFlag.Caution || flag == PylonFlag.Final ? Hex("#121722") : Ink;
            var hr = new Rect(x - 2 * s, y - 2 * s, w + 4 * s, hh);
            Slice(hr, UiArt.Plate(Theme, new Rgb(head.r, head.g, head.b), 30), s, UiArt.PlateMargin);
            Text(new Rect(hr.x + 14 * s, hr.y, hr.width - 30 * s, hh), trk, F.Display, 14 * s, hi);
            Text(new Rect(hr.x + 14 * s, hr.y, hr.width - 30 * s, hh), right, F.Display, 14 * s, hi, TextAnchor.MiddleRight);
            float ry = y + hh;
            foreach (var row in rows)
            {
                if (row.Pos == 0) { Fill(new Rect(x + 6 * s, ry + rh / 2 - 1 * s, w - 12 * s, 2 * s), new Color(1, 1, 1, 0.12f)); ry += rh; continue; }
                if (row.IsMe) Fill(new Rect(x + 3 * s, ry + 1 * s, w - 6 * s, rh - 2 * s), MeRow, 2 * s);
                else Fill(new Rect(x + 30 * s, ry + rh - 1, w - 36 * s, 1), new Color(1, 1, 1, Glossy ? 0.1f : 0.05f));
                var ink = row.Dnf ? Muted : Ink;
                var pt = new Rect(x + 5 * s, ry + 3 * s, 24 * s, rh - 6 * s);
                Fill(pt, row.Pos == 1 ? Hex("#f2c94c") : Glossy ? Hex("#06102a", 0.85f) : Hex("#05070c", 0.8f), 2 * s);
                Text(pt, row.Pos.ToString(), F.Display, 14 * s, row.Pos == 1 ? Hex("#121722") : ink, TextAnchor.MiddleCenter);
                Fill(new Rect(x + 38 * s, ry + 5 * s, 6 * s, rh - 10 * s), Kit.C(Looks.Team(row.Team).Body), 1 * s);
                Text(new Rect(x + 50 * s, ry, 40 * s, rh), "#" + row.Number, F.MonoMed, 12 * s, row.IsMe ? Ink : Muted);
                Text(new Rect(x + 90 * s, ry, 96 * s, rh), row.IsMe ? "You" : row.Name, F.DisplayBold, 14 * s, ink);
                Text(new Rect(x + 150 * s, ry, w - 158 * s, rh), row.Gap, F.Mono, 12 * s, row.Dnf || row.InPit ? Amber : Muted, TextAnchor.MiddleRight);
                ry += rh;
            }
            pylonBottom = box.yMax;
        }

        /// <summary>Board Q171: the Championship 4 under the pylon in the season finale. Gold row = holds the title right now.</summary>
        void TitleBoxDraw(Race r)
        {
            TitleBox.Rows(r, titleRows);
            if (titleRows.Count == 0) return;
            float s = scale, x = 10 * s, y = pylonBottom + 8 * s, w = 236 * s, rh = 25 * s, hh = 26 * s;
            var box = new Rect(x, y, w, hh + titleRows.Count * rh + 4 * s);
            Shadow(box, 3 * s, s, 0.4f, 3);
            Fill(box, PanelC, 3 * s);
            Fill(new Rect(x, y, w, hh), Amber, 3 * s);
            Text(new Rect(x + 8 * s, y, w - 16 * s, hh), TitleBox.Header, F.Display, 13 * s, Hex("#121722"));
            float ry = y + hh;
            foreach (var t in titleRows)
            {
                if (t.Leads) Fill(new Rect(x, ry, w, rh), Hex("#f2c94c", 0.22f)); else if (t.IsMe) Fill(new Rect(x, ry, w, rh), MeRow);
                Text(new Rect(x + 6 * s, ry, 30 * s, rh), "P" + t.Pos, F.Display, 13 * s, t.Dnf ? Muted : Ink);
                Fill(new Rect(x + 40 * s, ry + 5 * s, 6 * s, rh - 10 * s), Kit.C(Looks.Team(t.Team).Body), 1 * s);
                Text(new Rect(x + 52 * s, ry, 100 * s, rh), (t.IsMe ? "YOU" : t.Name), F.DisplayBold, 13 * s, t.Dnf ? Muted : Ink);
                Text(new Rect(x + 140 * s, ry, w - 148 * s, rh), t.Dnf ? "OUT" : t.Leads ? "TITLE" : "", F.Display, 12 * s, t.Leads ? Amber : Muted, TextAnchor.MiddleRight);
                ry += rh;
            }
        }

        void Banner(RaceDriver d)
        {
            if (!(d.Banner is GreenFlag.View.Banner b)) return;
            float s = scale, w = 460 * s, h = 62 * s;
            var r = new Rect((Screen.width - w) / 2, 104 * s, w, h);
            // board Q189 art: the flag call on a big slanted plate in the flag's colour, as a TV score bug
            Slice(r, UiArt.Plate(Theme, b.Bg, 62), s, UiArt.PlateMargin);
            Text(r, b.Text, F.Display, 34 * s, Kit.C(b.Fg), TextAnchor.MiddleCenter);
        }

        void Booth(RaceDriver d)
        {
            if (d.Booth.Count == 0) return;
            float s = scale, w = 560 * s, lh = 21 * s, h = d.Booth.Count * lh + 14 * s;
            var r = new Rect(16 * s, Screen.height - h - 16 * s, w, h);
            if (view.Desk != null) { var b = view.Layout.Booth; w = Mathf.Min(w, (float)b.W); r = new Rect((float)b.X, (float)b.Bottom - h, w, h); }
            Slice(r, UiArt.Panel(Theme, tall: true), s, UiArt.PanelMargin);
            float tw = Width("BOOTH", F.Display, 12 * s) + 12 * s;
            for (int i = 0; i < d.Booth.Count; i++)
            {
                bool last = i == d.Booth.Count - 1;
                var lr = new Rect(r.x + 10 * s, r.y + 7 * s + i * lh, w - 20 * s, lh);
                if (last) Text(new Rect(lr.x, lr.y, tw, lh), "Booth", F.Display, 12 * s, Amber);
                Text(new Rect(lr.x + tw, lr.y, lr.width - tw, lh), d.Booth[i], last ? F.BodyBold : F.Body, 13 * s, last ? Ink : Muted);
            }
        }

        /// <summary>How many other cars get a number tag in the follow camera (the nearest to it).</summary>
        const int MaxTags = 6;
        readonly List<(CarPose p, Vector3 sp)> tags = new List<(CarPose, Vector3)>();

        void CarTags(RaceDriver d)
        {
            var cam = view.Cam;
            if (cam == null) return;
            bool close = view.Rig.Resolve(d.Race.Phase) == CameraMode.Follow;
            float s = scale;
            // board Q189 art: only the cars around you get a tag (the nearest few to the camera), each a small dark plate with
            // the team's colour down its side, so the pack far ahead no longer turns into a stack of numbers
            tags.Clear();
            foreach (var p in d.Poses)
            {
                if (p.IsPace || (!close && !p.IsMe) || (p.Dnf && !p.IsMe)) continue;
                var world = Kit.V(p.P, TrackLayout.CarH * 2.2);
                var sp = cam.WorldToViewportPoint(world);
                if (sp.z <= 0 || sp.x < 0 || sp.x > 1 || sp.y < 0 || sp.y > 1) continue;
                if (close && sp.z > 160) continue;   // far cars bunch up into unreadable stacks
                tags.Add((p, sp));
            }
            tags.Sort((a, b) => a.sp.z.CompareTo(b.sp.z));
            int shown = 0;
            foreach (var (p, sp) in tags)
            {
                if (!p.IsMe && shown >= MaxTags) continue;
                if (!p.IsMe) shown++;
                float gx = sp.x * Screen.width, gy = (1 - sp.y) * Screen.height;
                string text = p.IsMe ? "YOU" : NumberOf(d.Race, p.Id).ToString();
                float px = (p.IsMe ? 14 : 16) * s, tw = Width(text, F.Display, px) + 16 * s, th = 20 * s;
                var tr = new Rect(gx - tw / 2, gy - th - 6 * s, tw, th);
                Slice(tr, UiArt.Plate(Theme, p.IsMe ? new Rgb(Amber.r, Amber.g, Amber.b) : new Rgb(0.04f, 0.07f, 0.16f), 20), s, UiArt.PlateMargin);
                if (!p.IsMe) Fill(new Rect(tr.x + 5 * s, tr.y + 4 * s, 3 * s, th - 8 * s), Kit.C(Looks.Team(p.Team).Body), 1 * s);
                Text(new Rect(tr.x + (p.IsMe ? 0 : 4 * s), tr.y, tr.width, th), text, F.Display, px, p.IsMe ? Hex("#1a1300") : Ink, TextAnchor.MiddleCenter);
            }
        }

        static int NumberOf(Race r, int id)
        {
            foreach (var c in r.Cars) if (c.Id == id) return c.Ref.Number;
            return 0;
        }

        /// <summary>The slice's top bar: a row of dark keys along the top right (pause, speed, camera, autoplay, track, look,
        /// rewards or new race, skip), each with its keyboard key; the track, seed and clock under it.</summary>
        void Controls(RaceDriver d)
        {
            float s = scale, h = 40 * s, gap = 6 * s, y = 10 * s;
            bool cards = view.Desk != null;
            var keys = new List<(string label, string key, System.Action act, bool on, bool enabled)>
            {
                (d.Paused ? "Resume" : "Pause", cards ? "P" : "Space", () => { if (cards) view.Desk.TogglePause(); else d.Paused = !d.Paused; }, d.Paused, true),
                (d.Speed + "×", cards ? "[ ]" : "1-4", () => d.SpeedIndex = (d.SpeedIndex + 1) % RaceDriver.Speeds.Length, false, true),
                ("Cam: " + view.Rig.Mode, "C", () => view.Rig.Mode = CameraRig.Next(view.Rig.Mode), false, true),
            };
            if (cards) keys.Add(("Autoplay", "A", () => view.Autoplay = !view.Autoplay, view.Autoplay, true));
            if (!view.InCareer) keys.Add(("Track: " + Pylon.ShortName(d.Race.Track), "T", () => view.NextTrack(1), false, true));
            keys.Add(("TV look: " + (view.Look.Broadcast ? "On" : "Off"), "L", () => view.NextLook(), view.Look.Broadcast, true));
            if (view.InCareer) keys.Add(("Rewards", "Enter", () => view.FinishOrRestart(), d.Race.Done, d.Race.Done));
            else keys.Add(("New race", "R", () => view.Restart(true), false, true));
            keys.Add(("Skip to flag", "F", () => d.Finish(), false, true));

            float total = 0;
            var widths = new float[keys.Count];
            for (int i = 0; i < keys.Count; i++) { widths[i] = Mathf.Max(Width(keys[i].label, F.DisplayBold, 14 * s), Width(keys[i].key, F.Mono, 10 * s)) + 22 * s; total += widths[i] + gap; }
            float x = Screen.width - 10 * s - total + gap;
            for (int i = 0; i < keys.Count; i++)
            {
                var k = keys[i];
                var r = new Rect(x, y, widths[i], h);
                bool hover = k.enabled && Hover(r);
                // board Q189 art: key caps from the art kit (glossy on the broadcast)
                float f0 = Fade;
                if (!k.enabled) Fade = f0 * 0.5f;
                Slice(r, UiArt.Button(Theme, k.on ? UiButton.On : UiButton.Dash, null, hover && !k.on), s, UiArt.ButtonMargin);
                Fade = f0;
                var ink = k.on ? Bg : k.enabled ? Ink : A(Ink, 0.4f);
                Text(new Rect(r.x, r.y + 4 * s, r.width, 20 * s), k.label, F.DisplayBold, 14 * s, ink, TextAnchor.MiddleCenter);
                Text(new Rect(r.x, r.y + 22 * s, r.width, 14 * s), k.key, F.Mono, 10 * s, k.on ? A(Bg, 0.7f) : Muted, TextAnchor.MiddleCenter);
                if (k.enabled && PaintSurface.Current != null && PaintSurface.Current.Clicked(r)) k.act();
                x += widths[i] + gap;
            }
            Text(new Rect(0, y + h + 4 * s, Screen.width - 12 * s, 16 * s), $"{d.Race.Track.Name} · seed {d.Race.Seed} · {d.Race.T:F0} s",
                F.Mono, 11 * s, Muted, TextAnchor.MiddleRight);
        }

        Race resultFor;
        RaceResult res;
        string fingerprint;

        void Result(Race r)
        {
            if (resultFor != r) { resultFor = r; res = r.Result(); fingerprint = r.Fingerprint(); }
            float s = scale, w = 460 * s, h = 176 * s;
            var rect = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2 - 60 * s, w, h);
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.35f));
            Module(rect, s, "Checkered flag", "restart", res.MyDnf ? Red : Green, true);
            Text(new Rect(rect.x, rect.y + 16 * s, w, 46 * s), res.MyDnf ? "Out of the race" : "You finished P" + res.MyFinish, F.Display, 38 * s, res.MyDnf ? Hex("#ff7b7f") : Ink, TextAnchor.MiddleCenter);
            Text(new Rect(rect.x, rect.y + 64 * s, w, 20 * s), $"Started P{res.MyStart} · expected P{res.MyExpected} · {res.Cautions} caution(s)", F.Body, 14 * s, Muted, TextAnchor.MiddleCenter);
            Text(new Rect(rect.x, rect.y + 84 * s, w, 16 * s), "fingerprint " + fingerprint, F.Mono, 10 * s, A(Muted, 0.7f), TextAnchor.MiddleCenter);
            bool pad = view.Pad != null && view.Pad.Active;
            string go = view.InCareer ? (pad ? $"{PadGlyphs.Of(view.Pad.Style, PadButton.Confirm)} rewards" : "Rewards and the garage  (Enter)")
                : pad ? $"{PadGlyphs.Of(view.Pad.Style, PadButton.Confirm)} or {PadGlyphs.Of(view.Pad.Style, PadButton.Pause)} new race · T next track" : "New race  (R or Enter)";
            var br = new Rect(rect.x + 40 * s, rect.yMax - 56 * s, w - 80 * s, 40 * s);
            if (Button(br, go, s, B.Primary, true, null, null, 17 * s)) view.FinishOrRestart();
        }
    }
}
