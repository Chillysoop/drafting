using GreenFlag.Sim;
using GreenFlag.View;
using UnityEngine;
using static GreenFlag.Presentation.Skin;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// The qualifying run screen (roadmap step 37), painted on a UI Toolkit PaintSurface (board Q174) in the slice's look (Skin): the real track's outline with your car
    /// and the corners on it, the brake bar with its OK, Good and Perfect zones and the sweeping needle, the corner and what to
    /// do, the last mark, your chain, Focus and lap times, and a BRAKE button. Brake is Space, Enter, the controller's A, or the
    /// BRAKE button held with the mouse; CareerFlow reads them into Held and ticks the run. QualiPanel (engine-free) has the
    /// numbers.
    /// </summary>
    public sealed class QualiHud
    {
        readonly CareerFlow flow;
        QualiPanel panel;
        System.Collections.Generic.List<(double x, double y)> outline;
        /// <summary>Brake held with the mouse on the BRAKE button, or with Space or Enter.</summary>
        public bool MouseHeld, KeyHeld;
        float scale = 1;

        public QualiHud(CareerFlow flow) { this.flow = flow; }

        public void Draw()
        {
            var run = flow.Menu.Quali;
            if (run == null) return;
            scale = Mathf.Clamp(Screen.height / 1080f, 0.6f, 2f);
            float s = scale, W = Screen.width, H = Screen.height, pad = 24 * s;
            if (panel == null || panel.Track != run.Plan.Track) { panel = new QualiPanel(run.Plan.Track); outline = panel.Outline(); }
            Fill(new Rect(0, 0, W, H), Bg);

            Text(new Rect(pad, pad, W - 2 * pad, 16 * s), "QUALIFYING · TIMED RUN", F.Mono, 12 * s, Muted, TextAnchor.MiddleCenter);
            Text(new Rect(pad, pad + 16 * s, W - 2 * pad, 40 * s), run.Plan.Track.Name, F.Display, 34 * s, Ink, TextAnchor.MiddleCenter);

            // the map
            float ms = Mathf.Min(W * 0.5f, H * 0.42f);
            var map = new Rect((W - ms) / 2, pad + 66 * s, ms, ms);
            Module(map, s, "Track", "shape");
            var inner = new Rect(map.x + 16 * s, map.y + 16 * s, ms - 32 * s, ms - 32 * s);
            float isz = inner.width;
            foreach (var p in outline) Fill(new Rect(inner.x + (float)p.x * isz - 2.5f * s, inner.y + (float)p.y * isz - 2.5f * s, 5 * s, 5 * s), Hex("#3b4458"), 2.5f * s);
            foreach (var c in run.Plan.Checks)
            {
                if (c.Lap != (run.Current?.Lap ?? run.Plan.Laps - 1)) continue;
                var q = panel.At(c.U);
                var col = c.Res is QualiMark m ? Kit.C(QualiPanel.MarkColor(m)) : (c == run.Current ? Amber : Ink);
                Fill(new Rect(inner.x + (float)q.x * isz - 6 * s, inner.y + (float)q.y * isz - 6 * s, 12 * s, 12 * s), col, 6 * s);
            }
            var car = panel.At(run.CarU);
            var cr = new Rect(inner.x + (float)car.x * isz - 8 * s, inner.y + (float)car.y * isz - 8 * s, 16 * s, 16 * s);
            Fill(cr.Expand(3 * s), A(Green, 0.3f), 11 * s);
            Fill(cr, Green, 8 * s);

            // the brake bar
            float by = map.yMax + 46 * s, bw = Mathf.Min(W - 2 * pad, 900 * s), bx = (W - bw) / 2, bh = 46 * s;
            var bar = new Rect(bx, by, bw, bh);
            Fill(bar, Hex("#111725"), 6 * s);
            Stroke(bar, ModEdge, 2 * s, 6 * s);
            var cur = run.Current;
            if (cur != null)
            {
                var z = QualiPanel.Zones(cur);
                Color[] zc = { Hex("#6ea8ff", 0.35f), A(Green, 0.65f), A(Amber, 0.95f) };
                for (int i = 0; i < z.Length; i++) Fill(new Rect(bx + (float)z[i].a * bw, by + 3 * s, (float)(z[i].b - z[i].a) * bw, bh - 6 * s), zc[i], 2 * s);
                if (run.InSweep)
                {
                    float nx = bx + (float)run.Needle * bw;
                    Fill(new Rect(nx - 3 * s, by - 10 * s, 6 * s, bh + 20 * s), new Color(0, 0, 0, 0.5f), 3 * s);
                    Fill(new Rect(nx - 2 * s, by - 9 * s, 4 * s, bh + 18 * s), Ink, 2 * s);
                }
            }
            Text(new Rect(pad, by + bh + 8 * s, W - 2 * pad, 44 * s), QualiPanel.Prompt(run), F.Display, 30 * s, Ink, TextAnchor.MiddleCenter);
            var pp = QualiPanel.Pop(run);
            if (pp != null) Text(new Rect(pad, by - 52 * s, W - 2 * pad, 40 * s), pp, F.Display, 30 * s, Kit.C(QualiPanel.MarkColor(run.Last.Saved ? QualiMark.Ok : run.Last.Res.Value)), TextAnchor.MiddleCenter);

            // chain, Focus, laps
            var sc = run.Score;
            float iy = by + bh + 62 * s, third = bw / 3;
            var chain = new Rect(bx, iy, third - 10 * s, 58 * s);
            Module(chain, s, "Chain", "combo");
            Text(new Rect(chain.x + 12 * s, chain.y + 12 * s, 60 * s, 36 * s), "×" + sc.Chain, F.Lcd, 34 * s, LcdInk);
            Text(new Rect(chain.x + 70 * s, chain.y + 12 * s, chain.width - 80 * s, 36 * s), $"{run.Plan.Checks.FindAll(c => c.Res != null).Count} of {run.Plan.Checks.Count} corners", F.DisplayBold, 13 * s, Muted, TextAnchor.MiddleRight);
            var foc = new Rect(bx + third, iy, third - 10 * s, 58 * s);
            Module(foc, s, "Focus", "focus", run.Slowed ? FocusBlue : (Color?)null, run.Slowed);
            Cells(new Rect(foc.x + 12 * s, foc.y + 16 * s, foc.width - 24 * s, 14 * s), 6, (float)System.Math.Min(1.5, run.Focus) / 1.5f * 6, run.Slowed ? FocusBlue : Hex("#4fcf86"), s);
            Text(new Rect(foc.x + 12 * s, foc.y + 34 * s, foc.width - 24 * s, 16 * s), "Hold for slow-mo", F.Mono, 10 * s, Muted);
            var laps = new Rect(bx + 2 * third, iy, third - 10 * s, 58 * s);
            Module(laps, s, "Laps", "clock");
            string lt = "";
            for (int i = 0; i < run.LapTimes.Count; i++) lt += $"L{i + 1} {run.LapTimes[i]:0.000}   ";
            Text(new Rect(laps.x + 12 * s, laps.y + 12 * s, laps.width - 24 * s, 36 * s), lt.Length > 0 ? lt : "—", F.Lcd, 24 * s, LcdInk);

            // BRAKE: hold with the mouse
            var brake = brakeRect = new Rect((W - 280 * s) / 2, H - 118 * s, 280 * s, 72 * s);
            Shadow(brake, 8 * s, s, 0.5f, 4);
            Fill(brake, MouseHeld ? Amber : Hex("#c62b2b"), 8 * s);
            Stroke(brake, MouseHeld ? Hex("#ffd86b") : Hex("#ff7b7f"), 2 * s, 8 * s);
            Text(brake, "Brake", F.Display, 36 * s, MouseHeld ? PlateInk : Color.white, TextAnchor.MiddleCenter);
            Text(new Rect(pad, H - 36 * s, W - 2 * pad, 24 * s), flow.PadActive ? $"Hold {PadGlyphs.Of(flow.PadStyle, PadButton.Confirm)}, let go in the zone · {PadGlyphs.Of(flow.PadStyle, PadButton.Back)} gives up (average lap)" : "Hold Space, let go in the zone · Esc gives up (average lap)", F.Mono, 12 * s, Muted, TextAnchor.MiddleCenter);
        }

        Rect brakeRect;

        /// <summary>The run screen's pointer and keys: the BRAKE button held with the mouse, Space or Enter held, Esc gives up.</summary>
        public void Input(UiEvent e)
        {
            if (e.type == UiEventType.MouseDown && e.button == 0 && brakeRect.Contains(e.mousePosition)) { MouseHeld = true; flow.PadActive = false; e.Use(); return; }
            if (e.type == UiEventType.MouseUp && e.button == 0 && MouseHeld) { MouseHeld = false; e.Use(); return; }
            if (e.type != UiEventType.KeyDown && e.type != UiEventType.KeyUp) return;
            bool down = e.type == UiEventType.KeyDown;
            switch (e.keyCode)
            {
                case KeyCode.Space: case KeyCode.Return: case KeyCode.KeypadEnter: KeyHeld = down; flow.PadActive = false; e.Use(); break;
                case KeyCode.Escape: if (down) flow.Click("quali.giveup"); e.Use(); break;
            }
        }
    }
}
