using GreenFlag.View;
using UnityEngine;
using static GreenFlag.Presentation.Skin;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// Draws the coach box over the race (board Q162: the slice's first-time tips and first-lap tutorial in Unity): an amber
    /// ring around the module it is about, and a panel with a title, a few short paragraphs, what to do next and its buttons.
    /// A box with a button holds the race and takes the mouse and keys (Enter or the pad's A presses the button, Esc the
    /// second one); a box that waits for an action lets the hand work under it. Input runs before the rest of the HUD so the
    /// box gets its clicks first; Paint runs last so it sits on top.
    /// </summary>
    public sealed class CoachHud
    {
        readonly RaceView view;
        Rect box, ok, alt, spot;
        bool hasSpot;
        float s = 1;

        public CoachHud(RaceView view) { this.view = view; }

        static Rect R(Box b) => new Rect((float)b.X, (float)b.Y, (float)b.W, (float)b.H);

        Rect? SpotRect(CoachSpot k)
        {
            var lay = view.Layout;
            Box b;
            switch (k)
            {
                case CoachSpot.Hand: b = lay.Hand; break;
                case CoachSpot.Console: b = lay.Console; break;
                case CoachSpot.FocusBar: b = lay.FocusBar; break;
                case CoachSpot.ComboBar: b = lay.ComboBar; break;
                case CoachSpot.Gauge: b = lay.Gauge; break;
                case CoachSpot.Clock: b = lay.Clock; break;
                case CoachSpot.PitDock: b = lay.PitDock; break;
                case CoachSpot.PitStop: b = lay.PitStop; break;
                case CoachSpot.Radio: b = lay.Radio; break;
                default: return null;
            }
            return b.W > 2 && b.H > 2 ? R(b) : (Rect?)null;
        }

        /// <summary>Works out where the box goes this frame (the slice's tipShow: above the module it is about, else high in the middle).</summary>
        void Place(CoachBox c)
        {
            s = (float)view.Layout.S;
            float W = Screen.width, H = Screen.height;
            var sr = SpotRect(c.Spot);
            hasSpot = sr != null && !c.Center;
            spot = hasSpot ? sr.Value.Expand(6 * s) : default;
            float bw = Mathf.Min(c.Banner ? 760 * s : 520 * s, W - 24 * s), pad = 18 * s, tw = bw - 2 * pad;
            float h = pad + 16 * s + 6 * s + 30 * s;
            if (!c.Banner || c.Body.Length > 0) foreach (var p in c.Body) h += Height(p, F.Body, 15 * s, tw) + 8 * s;
            if (c.Act != null) h += Height(c.Act, F.BodyBold, 15 * s, tw - 16 * s) + 18 * s;
            h += (c.Button != null || c.Alt != null ? 46 * s : 0) + pad;
            float x = (W - bw) / 2, y = Mathf.Max(12 * s, Mathf.Min(H * 0.18f, H - h - 12 * s));
            if (c.Banner) y = 64 * s;
            else if (hasSpot && spot.y - h - 20 * s >= 0) { x = Mathf.Clamp(spot.center.x - bw / 2, 12 * s, W - bw - 12 * s); y = spot.y - h - 20 * s; }
            else if (c.Center) y = (H - h) / 2;
            box = new Rect(x, y, bw, h);
            float by = box.yMax - pad - 38 * s;
            ok = c.Button != null ? new Rect(box.xMax - pad - Mathf.Max(130 * s, Width(c.Button, F.DisplayBold, 18 * s) + 36 * s), by, 0, 38 * s) : default;
            if (c.Button != null) ok.width = box.xMax - pad - ok.x;
            alt = c.Alt != null ? new Rect(box.x + pad, by + 4 * s, Width(c.Alt, F.DisplayBold, 13 * s) + 26 * s, 30 * s) : default;
        }

        /// <summary>Mouse and keys for the box. Call before the rest of the HUD draws.</summary>
        public void Input()
        {
            var coach = view.Coach;
            var desk = view.Desk;
            if (coach?.Box == null || desk == null) return;
            var c = coach.Box;
            var e = Event.current;
            Place(c);
            switch (e.type)
            {
                case EventType.MouseDown when e.button == 0:
                    if (c.Button != null && ok.Contains(e.mousePosition)) { coach.Ok(desk); e.Use(); }
                    else if (c.Alt != null && alt.Contains(e.mousePosition)) { coach.AltPressed(desk); e.Use(); }
                    else if (coach.Modal || box.Contains(e.mousePosition)) e.Use();
                    break;
                case EventType.MouseUp:
                case EventType.MouseDrag:
                    if (coach.Modal) e.Use();
                    break;
                case EventType.KeyDown:
                case EventType.KeyUp:
                    if (!coach.Modal) break;
                    if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) coach.Ok(desk);
                    else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && coach is FirstTips) coach.Ok(desk);   // Esc closes a tip; the tutorial only leaves on its button
                    // the camera and look keys still work under a tip; everything else waits for the box
                    if (e.keyCode != KeyCode.C && e.keyCode != KeyCode.L && e.keyCode != KeyCode.LeftBracket && e.keyCode != KeyCode.RightBracket) e.Use();
                    break;
            }
        }

        /// <summary>Paints the ring and the box. Call after the rest of the HUD.</summary>
        public void Paint()
        {
            var coach = view.Coach;
            if (coach?.Box == null || Event.current.type != EventType.Repaint) return;
            var c = coach.Box;
            Place(c);
            Fade = 1;
            if (coach.Modal && !c.Banner) Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.06f, 0.35f));
            if (hasSpot)
            {
                Stroke(spot, Amber, 3 * s, 8 * s);
                Stroke(spot.Expand(3 * s), A(Amber, 0.35f), 2 * s, 10 * s);
            }
            Shadow(box, 8 * s, s, 0.55f, 6);
            PanelBox(box, s, Amber, Hex("#101828", 0.97f));
            float pad = 18 * s, x = box.x + pad, w = box.width - 2 * pad, y = box.y + pad;
            Text(new Rect(x, y, w, 16 * s), c.Eyebrow, F.DisplaySemi, 13 * s, Amber);
            y += 22 * s;
            Text(new Rect(x, y, w, 30 * s), c.Title, F.Display, 26 * s, Ink);
            y += 34 * s;
            foreach (var p in c.Body)
            {
                float h = Height(p, F.Body, 15 * s, w);
                Text(new Rect(x, y, w, h), p, F.Body, 15 * s, Hex("#d5dbe8"), TextAnchor.UpperLeft, true);
                y += h + 8 * s;
            }
            if (c.Act != null)
            {
                float h = Height(c.Act, F.BodyBold, 15 * s, w - 16 * s);
                var r = new Rect(x, y + 2 * s, w, h + 12 * s);
                Fill(r, A(Amber, 0.14f), 4 * s);
                Fill(new Rect(r.x, r.y, 3 * s, r.height), Amber);
                Text(new Rect(r.x + 10 * s, r.y + 6 * s, w - 16 * s, h), c.Act, F.BodyBold, 15 * s, Ink, TextAnchor.UpperLeft, true);
            }
            var mp = Event.current.mousePosition;
            if (c.Button != null) ButtonFace(ok, c.Button, s, B.Primary, true, null, null, ok.Contains(mp));
            if (c.Alt != null) ButtonFace(alt, c.Alt, s, B.Ghost, true, null, null, alt.Contains(mp), 13 * s);
        }
    }
}
