using System.Collections.Generic;
using GreenFlag.Sim;
using GreenFlag.View;
using UnityEngine;
using static GreenFlag.Presentation.Skin;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// The race view's on-screen layer, in immediate-mode GUI so it needs no prefabs or fonts: the scoring pylon, flag banners,
    /// the booth ticker, car numbers, the result card and the controls, in the browser slice's look (Skin). The hand and beats HUD (step 31) is HandHud, drawn on
    /// top. Keys are read here too (GUI events work whichever input backend the project uses); with a hand in play the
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

        public void Draw()
        {
            var d = view.Driver;
            if (d == null) return;
            if (Event.current.type == EventType.KeyDown) Keys(Event.current);
            if (Event.current.type == EventType.Repaint && view.LowRes != null)
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), view.LowRes, ScaleMode.StretchToFill, false);
            scale = Mathf.Clamp(Screen.height / 1080f, 0.6f, 2f);
            // the 90s TV broadcast layer (board Q37/Q38): scanlines and vignette under the HUD, glossy blue HUD panels, LIVE bug
            Skin.Glossy = view.Look.Broadcast;
            // board Q168: rain streaks over the view on a wet track, under the broadcast layer and the HUD
            if (d.Race.Track.Cond == GreenFlag.Sim.TrackCond.Rain && Event.current.type == EventType.Repaint) Rain();
            if (view.Look.Broadcast && Event.current.type == EventType.Repaint) Crt();
            CarTags(d);
            PylonBox(d.Race);
            TitleBoxDraw(d.Race);
            Banner(d);
            Booth(d);
            Controls(d);
            if (view.Look.Broadcast && Event.current.type == EventType.Repaint) LiveBug();
            if (d.Race.Done) Result(d.Race);
        }

        static Texture2D scan, vignette, bug, rain;

        /// <summary>Board Q168: the rain layer, tiled about one texel per two pixels and falling down the screen.</summary>
        void Rain()
        {
            if (rain == null) { rain = Kit.Tex(RainLayer.Streaks()); rain.wrapMode = TextureWrapMode.Repeat; }
            float tw = rain.width * 2f, th = rain.height * 2f, fall = Time.time * RainLayer.Fall * Screen.height / th;
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, Screen.width, Screen.height), rain, new Rect(0, fall % 1f, Screen.width / tw, Screen.height / th));
        }

        /// <summary>CRT scanlines (one texel per screen pixel, point sampled) and the dark corners, over the 3D view.</summary>
        void Crt()
        {
            if (scan == null) scan = Kit.Tex(Broadcast.Scanlines());
            if (vignette == null) vignette = Kit.Tex(Broadcast.Vignette());
            var all = new Rect(0, 0, Screen.width, Screen.height);
            GUI.DrawTextureWithTexCoords(all, scan, new Rect(0, 0, Screen.width / (float)scan.width, Screen.height / (float)scan.height));
            GUI.DrawTexture(all, vignette, ScaleMode.StretchToFill, true);
        }

        /// <summary>The red LIVE bug at the top centre, as on the slice.</summary>
        void LiveBug()
        {
            if (bug == null) { bug = Kit.Tex(Broadcast.LiveBug()); bug.filterMode = FilterMode.Point; }
            float k = Mathf.Max(1, Mathf.Round(scale * 2));
            GUI.DrawTexture(new Rect((Screen.width - bug.width * k) / 2, 14 * scale, bug.width * k, bug.height * k), bug, ScaleMode.StretchToFill, true);
        }

        void Keys(Event e)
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
            Shadow(box, 3 * s, s, 0.4f, 3);
            Fill(box, PanelC, 3 * s);
            Color head = flag == PylonFlag.Green ? Green : flag == PylonFlag.Caution ? Amber : flag == PylonFlag.Final ? Ink : Hex("#3b4458");
            Color hi = flag == PylonFlag.Green ? GreenInk : flag == PylonFlag.Caution || flag == PylonFlag.Final ? Hex("#121722") : Ink;
            Fill(new Rect(x, y, w, hh), head, 3 * s);
            Fill(new Rect(x, y + hh - 3 * s, w, 3 * s), head);
            Text(new Rect(x + 8 * s, y, w - 16 * s, hh), trk, F.Display, 14 * s, hi);
            Text(new Rect(x + 8 * s, y, w - 16 * s, hh), right, F.Display, 14 * s, hi, TextAnchor.MiddleRight);
            float ry = y + hh;
            foreach (var row in rows)
            {
                if (row.Pos == 0) { Fill(new Rect(x, ry + rh / 2 - 2 * s, w, 4 * s), new Color(1, 1, 1, 0.08f)); ry += rh; continue; }
                if (row.IsMe) Fill(new Rect(x, ry, w, rh), MeRow); else if (row.Pos % 2 == 0) Fill(new Rect(x, ry, w, rh), Row);
                var ink = row.Dnf ? Muted : Ink;
                Text(new Rect(x + 6 * s, ry, 22 * s, rh), row.Pos.ToString(), F.Display, 14 * s, ink);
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
            Shadow(r, 6 * s, s, 0.5f, 4);
            Fill(r, Kit.C(b.Bg), 6 * s);
            Stroke(r, new Color(0, 0, 0, 0.35f), 2 * s, 6 * s);
            Fill(new Rect(r.x + 8 * s, r.y + 2 * s, r.width - 16 * s, 1), new Color(1, 1, 1, 0.3f));
            Text(r, b.Text, F.Display, 34 * s, Kit.C(b.Fg), TextAnchor.MiddleCenter);
        }

        void Booth(RaceDriver d)
        {
            if (d.Booth.Count == 0) return;
            float s = scale, w = 560 * s, lh = 21 * s, h = d.Booth.Count * lh + 14 * s;
            var r = new Rect(16 * s, Screen.height - h - 16 * s, w, h);
            if (view.Desk != null) { var b = view.Layout.Booth; w = Mathf.Min(w, (float)b.W); r = new Rect((float)b.X, (float)b.Bottom - h, w, h); }
            Fill(r, PanelC, 4 * s);
            Stroke(r, LineC, 1, 4 * s);
            float tw = Width("BOOTH", F.Display, 12 * s) + 12 * s;
            for (int i = 0; i < d.Booth.Count; i++)
            {
                bool last = i == d.Booth.Count - 1;
                var lr = new Rect(r.x + 10 * s, r.y + 7 * s + i * lh, w - 20 * s, lh);
                if (last) Text(new Rect(lr.x, lr.y, tw, lh), "Booth", F.Display, 12 * s, Amber);
                Text(new Rect(lr.x + tw, lr.y, lr.width - tw, lh), d.Booth[i], last ? F.BodyBold : F.Body, 13 * s, last ? Ink : Muted);
            }
        }

        void CarTags(RaceDriver d)
        {
            var cam = view.Cam;
            if (cam == null) return;
            bool close = view.Rig.Resolve(d.Race.Phase) == CameraMode.Follow;
            float s = scale;
            foreach (var p in d.Poses)
            {
                if (p.IsPace || (!close && !p.IsMe) || (p.Dnf && !p.IsMe)) continue;
                var world = Kit.V(p.P, TrackLayout.CarH * 2.2);
                var sp = cam.WorldToViewportPoint(world);
                if (sp.z <= 0 || sp.x < 0 || sp.x > 1 || sp.y < 0 || sp.y > 1) continue;
                float gx = sp.x * Screen.width, gy = (1 - sp.y) * Screen.height;
                if (close && sp.z > 160) continue;   // far cars bunch up into unreadable stacks
                string text = p.IsMe ? "YOU" : NumberOf(d.Race, p.Id).ToString();
                var tr = new Rect(gx - 40 * s, gy - 26 * s, 80 * s, 24 * s);
                Text(new Rect(tr.x + 1.5f * s, tr.y + 1.5f * s, tr.width, tr.height), text, F.Display, (p.IsMe ? 16 : 22) * s, new Color(0, 0, 0, 0.65f), TextAnchor.MiddleCenter);
                Text(tr, text, F.Display, (p.IsMe ? 16 : 22) * s, p.IsMe ? Amber : Ink, TextAnchor.MiddleCenter);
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
                Shadow(r, 4 * s, s, 0.3f, 2);
                Fill(r, k.on ? Ink : hover ? Hex("#1b2333") : Hex("#111725", 0.95f), 4 * s);
                Stroke(r, k.on ? Ink : hover ? Accent : ModEdge, Mathf.Max(1, 1.5f * s), 4 * s);
                var ink = k.on ? Bg : k.enabled ? Ink : A(Ink, 0.4f);
                Text(new Rect(r.x, r.y + 4 * s, r.width, 20 * s), k.label, F.DisplayBold, 14 * s, ink, TextAnchor.MiddleCenter);
                Text(new Rect(r.x, r.y + 22 * s, r.width, 14 * s), k.key, F.Mono, 10 * s, k.on ? A(Bg, 0.7f) : Muted, TextAnchor.MiddleCenter);
                var was = GUI.enabled; GUI.enabled = was && k.enabled;
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) k.act();
                GUI.enabled = was;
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
