using GreenFlag.Sim;
using GreenFlag.View;
using UnityEngine;
using static GreenFlag.Presentation.Skin;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// The hand and beats HUD (roadmap step 31), painted on the race's UI Toolkit PaintSurface (board Q174): the hand of up to eight
    /// odds-first cards with sort and filter chips under them, the console (Focus bar, combo meter, toss bin) and toss tiles
    /// above, the car dash bottom left, the live odds gauge with its hold-to-play button bottom right, the beat clock and pit
    /// module above it, the pit stop hand while you are in the stall, the draw-beat pause and toasts. Where things sit comes
    /// from HudLayout and what they say from HudReadouts (both engine-free and tested); pointer and key events go to HudInput.
    /// The look is the browser slice's (Skin): white cards with a family-colour top edge and the big odds number, dark dash
    /// modules with yellow plates, LCD readouts and the slice's fonts and pixel icons. The retro art pass (step 45) reskins it.
    /// </summary>
    public sealed class HandHud
    {
        readonly RaceView view;
        float sc = 1;
        bool mouseHeld;
        Vector2 lastMouse = new Vector2(-1, -1);
        readonly System.Collections.Generic.HashSet<KeyCode> keysDown = new System.Collections.Generic.HashSet<KeyCode>();

        public HandHud(RaceView view) { this.view = view; }

        static Rect R(Box b) => new Rect((float)b.X, (float)b.Y, (float)b.W, (float)b.H);
        static Color C(Rgb c) => Kit.C(c);
        static readonly Rgb AmberRgb = Rgb.Hex("#e9b52f");
        static string Fam(CardFamily f) => f.ToString().ToLowerInvariant();

        /// <summary>The big odds number's colour on a white card (pc hi/md/lo).</summary>
        static Color OddsInk(double succ) => succ >= 0.695 ? OddsHi : succ >= 0.395 ? OddsMid : OddsLo;

        /// <summary>The five outcome bands, critical success on the left as on the slice's cards.</summary>
        void Bands(Rect r, Odds o, int baseSucc = -1, bool onCard = false)
        {
            float s = sc;
            Fill(r, onCard ? Hex("#dde1ea") : new Color(1, 1, 1, 0.08f), 2 * s);
            float x = r.x;
            for (int i = 4; i >= 0; i--)
            {
                float w = (float)(o.P[i]) * r.width;
                if (w <= 0) continue;
                Fill(new Rect(x, r.y, w, r.height), C(CardStyle.Tier((Tier)i)));
                x += w;
            }
            if (baseSucc >= 0 && Mathf.Abs(baseSucc - (float)o.Succ * 100) >= 3)
            {
                var t = new Rect(r.x + baseSucc / 100f * r.width - 1 * s, r.y - 3 * s, 2 * s, r.height + 6 * s);
                Fill(new Rect(t.x - 1, t.y - 1, t.width + 2, t.height + 2), Color.white);
                Fill(t, Hex("#121722"));
            }
        }

        // ------------------------------------------------------------------ the frame

        public void Draw()
        {
            var desk = view.Desk;
            if (desk == null || !desk.Race.CardsOn) return;
            var lay = view.Layout;
            var ro = view.Readouts;
            lay.Update(Screen.width, Screen.height, desk, ro);
            sc = (float)lay.S;
            var pad = view.Pad;
            var mp = PaintSurface.Current != null ? PaintSurface.Current.Mouse : lastMouse;
            // a pointer that moves takes over from the pad: the focus ring hides and hover follows the mouse again
            if (lastMouse.x >= 0 && (mp - lastMouse).sqrMagnitude > 9 && pad != null) pad.Active = false;
            lastMouse = mp;
            if (!mouseHeld && !view.Autoplay && (pad == null || !pad.Active)) view.HudInput.Move(mp.x, mp.y);

            Fade = 1;
            if (desk.Slowing) SlowTint();
            Dash(ro.Dash, lay);
            Gauge(ro.Gauge, lay);
            Clock(ro.Clock, lay);
            PitDock(ro.Pit, lay);
            SkipKey(desk, lay);
            Console(desk, ro, lay);
            Chips(desk, lay);
            Hand(desk, lay);
            Radio(ro.Radio, lay);
            if (ro.Pit.Stop != null && (ro.Pit.Stop != PitGamePhase.Done || ro.Pit.Result != null)) PitStop(ro.Pit, lay);
            Pause(desk, lay);
            ToastBox(desk, lay);
            DragGhost(desk, lay);
            if (pad != null && pad.Active && !view.Autoplay) { FocusRing(desk, pad, lay); Prompts(desk, pad, lay); }
            Fade = 1;
        }

        /// <summary>A pointer or key event from the race's panel (after the coach's box and the race keys had it).</summary>
        public void Input(UiEvent e)
        {
            var desk = view.Desk;
            if (desk == null || !desk.Race.CardsOn || e.used) return;
            var lay = view.Layout;
            lay.Update(Screen.width, Screen.height, desk, view.Readouts);
            Events(desk, lay, e);
        }

        void Events(PlayDesk desk, HudLayout lay, UiEvent e)
        {
            var inp = view.HudInput;
            if (view.Autoplay) return;
            switch (e.type)
            {
                case UiEventType.MouseDown when e.button == 0:
                    if (view.Pad != null) view.Pad.Active = false;
                    mouseHeld = true; inp.Move(e.mousePosition.x, e.mousePosition.y); inp.Down(e.mousePosition.x, e.mousePosition.y);
                    if (lay.HitTest(e.mousePosition.x, e.mousePosition.y, desk).Kind != HitKind.None || desk.Drag != null || desk.Aim != null) e.Use();
                    break;
                case UiEventType.MouseDrag when e.button == 0:
                    inp.Move(e.mousePosition.x, e.mousePosition.y); e.Use(); break;
                case UiEventType.MouseUp when e.button == 0:
                    mouseHeld = false; inp.Up(e.mousePosition.x, e.mousePosition.y); e.Use(); break;
                case UiEventType.KeyDown:
                case UiEventType.KeyUp:
                    bool down = e.type == UiEventType.KeyDown;
                    var pad = view.Pad;
                    // arrows repeat while held (the OS key repeat); the other keys act once per press
                    void Kb(PadButton b)
                    {
                        if (pad == null) return;
                        e.Use();
                        bool dir = b == PadButton.Up || b == PadButton.Down || b == PadButton.Left || b == PadButton.Right;
                        if (!dir && down && !keysDown.Add(e.keyCode)) return;
                        if (!down) keysDown.Remove(e.keyCode);
                        pad.Style = PadStyle.Keyboard;
                        pad.Press(b, down);
                    }
                    switch (e.keyCode)
                    {
                        // keyboard-only play (step 32): arrows move the focus, Enter does what a click would (it drops the
                        // jack in the stall, where RELEASE is all there is), X tosses, Tab sorts, Q filters
                        case KeyCode.UpArrow: Kb(PadButton.Up); break;
                        case KeyCode.DownArrow: Kb(PadButton.Down); break;
                        case KeyCode.LeftArrow: Kb(PadButton.Left); break;
                        case KeyCode.RightArrow: Kb(PadButton.Right); break;
                        case KeyCode.Return: case KeyCode.KeypadEnter: if (pad != null) Kb(PadButton.Confirm); else { inp.Key(HudKey.Release, down); e.Use(); } break;
                        case KeyCode.X: Kb(PadButton.Toss); break;
                        case KeyCode.Tab: Kb(PadButton.Sort); break;
                        case KeyCode.Q: Kb(PadButton.Filter); break;
                        case KeyCode.Escape: if (pad != null) { pad.Press(PadButton.Back, down, false); e.Use(); } else { inp.Key(HudKey.Escape, down); e.Use(); } break;
                        case KeyCode.Space: inp.Key(HudKey.Space, down, e.shift); e.Use(); break;
                        case KeyCode.LeftShift: case KeyCode.RightShift: inp.Key(HudKey.Shift, down); break;
                        case KeyCode.P: inp.Key(HudKey.Pause, down); e.Use(); break;
                        case KeyCode.O: inp.Key(HudKey.Odds, down); e.Use(); break;
                        case KeyCode.B: inp.Key(HudKey.Pit, down); e.Use(); break;
                        // the slice answers the radio with A / X; here A is autoplay and X tosses, so Y tries the call and N turns it down
                        case KeyCode.Y: inp.Key(HudKey.RadioTake, down); e.Use(); break;
                        case KeyCode.N: inp.Key(HudKey.RadioPass, down); e.Use(); break;
                        // board Q173: skip to the next battle (once per press: the OS key repeat would toggle it back)
                        case KeyCode.K:
                            e.Use();
                            if (down && !keysDown.Add(e.keyCode)) break;
                            if (!down) { keysDown.Remove(e.keyCode); break; }
                            inp.Key(HudKey.Skip, true);
                            break;
                        default:
                            if (e.keyCode >= KeyCode.Alpha1 && e.keyCode <= KeyCode.Alpha9) { inp.Key(HudKey.Digit, down, false, e.keyCode - KeyCode.Alpha0); e.Use(); }
                            break;
                    }
                    break;
            }
        }

        /// <summary>The window lost focus: drop a held card or a held Play button.</summary>
        public void LostFocus() { mouseHeld = false; keysDown.Clear(); view.HudInput?.Cancel(); }

        // ------------------------------------------------------------------ controller focus and prompts (step 32)

        void FocusRing(PlayDesk desk, PadInput pad, HudLayout lay)
        {
            if (!(pad.FocusBox is Box fb)) return;
            float s = sc;
            // a card is drawn lifted when it is hovered or picked, so ring the card where it is drawn
            var b = pad.Focus.Kind == HitKind.Card && lay.CardBox(pad.Focus.Arg) is Box cb ? cb : fb;
            var r = R(b.Inflate(4 * s));
            float pulse = 0.65f + 0.35f * Mathf.Sin((float)desk.Clock * 6f);
            Stroke(r, A(Color.white, pulse), 3 * s, 8 * s);
            Stroke(new Rect(r.x - 3 * s, r.y - 3 * s, r.width + 6 * s, r.height + 6 * s), A(FocusBlue, 0.5f * pulse), 2 * s, 10 * s);
        }

        /// <summary>The button prompts for what the focus is on, in a strip under the top bar (above the race banners).</summary>
        void Prompts(PlayDesk desk, PadInput pad, HudLayout lay)
        {
            float s = sc, h = 24 * s;
            var list = PadPrompts.For(pad, desk, lay);
            float x = 0;
            var widths = new float[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var (g, l) = list[i];
                widths[i] = Width(g, F.Display, 13 * s) + 12 * s + 6 * s + Width(l, F.BodyBold, 13 * s) + 18 * s;
                x += widths[i];
            }
            var strip = new Rect((Screen.width - x) / 2 - 8 * s, 62 * s, x + 16 * s, h + 10 * s);
            if (strip.x < (float)lay.Dash.X + 290 * s) strip.x = (float)lay.Dash.X + 290 * s;   // keep clear of the pylon
            Fill(strip, Hex("#090d18", 0.92f), 6 * s);
            Stroke(strip, LineC, 1, 6 * s);
            float cx = strip.x + 8 * s;
            for (int i = 0; i < list.Count; i++)
            {
                var (g, l) = list[i];
                float gw = Width(g, F.Display, 13 * s) + 12 * s;
                var gr = new Rect(cx, strip.y + 5 * s, gw, h);
                Fill(gr, Plate, 3 * s);
                Text(gr, g, F.Display, 13 * s, PlateInk, TextAnchor.MiddleCenter);
                Text(new Rect(gr.xMax + 6 * s, gr.y, widths[i] - gw - 6 * s, h), l, F.BodyBold, 13 * s, Ink);
                cx += widths[i];
            }
        }

        void SlowTint()
        {
            float s = sc;
            var c = new Color(0.3f, 0.6f, 1f, 0.10f);
            Fill(new Rect(0, 0, Screen.width, 10 * s), c);
            Fill(new Rect(0, Screen.height - 10 * s, Screen.width, 10 * s), c);
            Fill(new Rect(0, 0, 10 * s, Screen.height), c);
            Fill(new Rect(Screen.width - 10 * s, 0, 10 * s, Screen.height), c);
            Text(new Rect(0, 100 * s, Screen.width, 28 * s), "SLOW-MO", F.Display, 22 * s, A(FocusBlue, 0.85f), TextAnchor.MiddleCenter);
        }

        // ------------------------------------------------------------------ the hand

        void Hand(PlayDesk desk, HudLayout lay)
        {
            int? top = desk.Race.Selected;
            foreach (var (uid, box) in lay.CardBoxes) if (uid != top) Card(desk, desk.Face(uid), R(box));
            if (top is int t && lay.CardBox(t) is Box tb) Card(desk, desk.Face(t), R(tb));
            if (desk.Hover is int h && desk.Drag == null && desk.Aim == null && lay.CardBox(h) is Box hb) Tip(desk, desk.Face(h), R(hb));
        }

        /// <summary>One card face, as the slice's .hcard: white, a family-colour top edge, the family tile and costs, the big
        /// odds number, the outcome bands, wreck risk and the odds changers, the name, what it does and what it sets up. The
        /// ghost is the card under the pointer while it is dragged, drawn at full strength (the copy left in the hand is
        /// faded).</summary>
        void Card(PlayDesk desk, CardFace f, Rect r, bool ghost = false)
        {
            if (f == null) return;
            float s = sc;
            bool dragging = !ghost && desk.Drag != null && desk.Drag.On && desk.Drag.Uid == f.Uid;
            Fade = ghost ? 1 : dragging ? 0.3f : f.Faded ? 0.42f : f.Off ? 0.55f : 1;
            var fam = C(f.Color);
            float rad = 8 * s;

            // state rings outside the card (picked amber, best green, combo blue), then the face
            Shadow(r, rad, s, 0.5f, 4);
            if (f.Selected) Stroke(r.Expand(4 * s), Amber, 3 * s, rad + 4 * s);
            else if (f.Combo > 0) Stroke(r.Expand(4 * s), ComboBlue, 3 * s, rad + 4 * s);
            else if (f.Best) Stroke(r.Expand(4 * s), Green, 3 * s, rad + 4 * s);
            // the face (board Q189 art): card stock with the family band and racing stripes, the footer strip and the rim of
            // its rarity (gold rare, holo signature), painted by UiArt and stretched as a 9-slice
            Slice(r, UiArt.CardFace(f.Color, UiArt.RimOf(f.Def)), s);
            // odds changers net +5 or more / -5 or less: a corner flag (mb / mp) in the band's top right
            if (f.Net >= 5 || f.Net <= -5)
            {
                var fc = f.Net >= 5 ? Hex("#ffc83d") : Red;
                float t = 16 * s;
                for (float i = 0; i < t; i += 1) Fill(new Rect(r.xMax - t + i - 2 * s, r.y + 2 * s + i, t - i, 1), fc);
            }

            float x = r.x + 7 * s, w = r.width - 14 * s, y = r.y + 6 * s;
            // top row, on the band: the family tile (white, the icon in the family colour), then costs (tires, Momentum, Heat)
            var tile = new Rect(x, y, 19 * s, 19 * s);
            Fill(new Rect(tile.x, tile.y + 1.5f * s, tile.width, tile.height), new Color(0, 0, 0, 0.3f), 4 * s);
            Fill(tile, Color.white, 4 * s);
            Icon(new Rect(tile.x + 3.5f * s, tile.y + 3.5f * s, 12 * s, 12 * s), Fam(f.Family), fam.grayscale > 0.8f ? CardInk : fam);
            float cx = r.xMax - 9 * s;
            if (f.Heats) cx = CostChip(cx, y + 2 * s, "heat", "+1", Hex("#ffe1d6"), Hex("#a3330d"));
            if (f.MomCost > 0) cx = CostChip(cx, y + 2 * s, "mom", "-" + f.MomCost, CardChip, CardChipInk);
            if (f.TireCost > 0) cx = CostChip(cx, y + 2 * s, "tire", f.TireCost + "%", CardChip, CardChipInk);
            y = r.y + 31 * s;

            // the odds: the big number, the bands, wreck risk, the odds changers
            if (f.Block != null) Text(new Rect(x, y + 4 * s, w, 50 * s), f.Block, F.BodyBold, 12.5f * s, CardMuted, TextAnchor.MiddleCenter, true);
            else if (!desk.ShowOdds) Text(new Rect(x, y, w, 46 * s), "?", F.Display, 44 * s, CardMuted, TextAnchor.MiddleCenter);
            else
            {
                // the number with a soft drop under it, as printed card stock
                var nr = new Rect(r.x, y - 2 * s, r.width, 48 * s);
                Text(new Rect(nr.x, nr.y + 2 * s, nr.width, nr.height), f.Succ + "%", F.Display, 44 * s, new Color(0.07f, 0.09f, 0.14f, 0.14f), TextAnchor.MiddleCenter);
                Text(nr, f.Succ + "%", F.Display, 44 * s, OddsInk(f.Odds.Succ), TextAnchor.MiddleCenter);
                var band = new Rect(x, y + 48 * s, w, 6 * s);
                if (f.Wreck >= 5)
                {
                    string wt = f.Wreck + "%";
                    float ww = Width(wt, F.MonoMed, 10 * s) + 18 * s;
                    var wr = new Rect(r.xMax - 7 * s - ww, y + 45 * s, ww, 13 * s);
                    Fill(wr, OddsLo, 2 * s);
                    Icon(new Rect(wr.x + 3 * s, wr.y + 2.5f * s, 8 * s, 8 * s), "wreck", Color.white);
                    Text(new Rect(wr.x + 13 * s, wr.y, ww - 14 * s, wr.height), wt, F.MonoMed, 10 * s, Color.white);
                    band.width = wr.x - 5 * s - band.x;
                }
                Bands(band, f.Odds, f.BaseSucc, true);
                // the three biggest odds changers, as coloured chips with their icons
                float tot = 0;
                foreach (var m in f.Chips) tot += ModW(m) + 3 * s;
                float mx = r.center.x - (tot - 3 * s) / 2, my = y + 61 * s;
                foreach (var m in f.Chips)
                {
                    float mw = ModW(m);
                    if (mx + mw > r.xMax - 4 * s) break;
                    bool up = m.Value > 0;
                    var mr = new Rect(mx, my, mw, 15 * s);
                    Fill(mr, up ? Hex("#d7f3e2") : Hex("#ffe1e1"), 3 * s);
                    Icon(new Rect(mr.x + 3 * s, mr.y + 3.5f * s, 8 * s, 8 * s), IconFor(m.Kind), up ? Hex("#0f5e34") : Hex("#a32020"));
                    Text(new Rect(mr.x + 13 * s, mr.y, mw - 14 * s, mr.height), (up ? "+" : "") + m.Value, F.Display, 12 * s, up ? Hex("#0f5e34") : Hex("#a32020"));
                    mx += mw + 3 * s;
                }
            }

            // bottom: the name, what it does (kept above the footer: it shrinks, then ends in an ellipsis), and in the footer
            // what it sets up
            float ny = r.y + 112 * s;
            float nh = Height(f.Name, F.Display, 15 * s, w) > 20 * s ? 34 * s : 18 * s;
            Text(new Rect(x - 2 * s, ny, w + 4 * s, nh), f.Name, F.Display, 15 * s, CardInk, TextAnchor.MiddleCenter, true);
            ny += nh + 1 * s;
            float foot = r.yMax - UiArt.CardFoot * s;
            TextFit(new Rect(x, ny, w, foot - 2 * s - ny), f.Text ?? "", F.Body, 10.5f * s, 9 * s, CardMuted);
            if (f.SetsUp.Count > 0)
            {
                int n = Mathf.Min(3, f.SetsUp.Count);
                float iw = 11 * s, lw = 10 * s + n * (iw + 3 * s);
                float lx = r.center.x - lw / 2, ly = foot + (UiArt.CardFoot * s - iw) / 2;
                Text(new Rect(lx, ly, 10 * s, iw), "▸", F.Mono, 10 * s, CardMuted);
                for (int i = 0; i < n; i++) Icon(new Rect(lx + 10 * s + i * (iw + 3 * s), ly, iw, iw), Fam(f.SetsUp[i]), C(CardStyle.Family(f.SetsUp[i])));
            }

            // badges over the top edge: the shortcut key, combo, a waiting boost, follow-up and best
            if (f.Key > 0)
            {
                var k = new Rect(r.x - 6 * s, r.y - 10 * s, 18 * s, 18 * s);
                Fill(k, Panel3, 3 * s); Stroke(k, LineC, 1, 3 * s);
                Text(k, f.Key.ToString(), F.MonoMed, 11 * s, Ink, TextAnchor.MiddleCenter);
            }
            if (f.Combo > 0)
            {
                string t = "COMBO ×" + (f.Combo + 1);
                float bw = Width(t, F.Display, 12 * s) + 12 * s;
                var b = new Rect(r.center.x - bw / 2, r.y - 12 * s, bw, 17 * s);
                Fill(b, ComboBlue, 3 * s);
                Text(b, t, F.Display, 12 * s, Hex("#03141d"), TextAnchor.MiddleCenter);
            }
            if (f.Boost > 0)
            {
                string t = "+" + f.Boost;
                float bw = Width(t, F.Display, 12 * s) + 10 * s;
                var b = new Rect(r.xMax + 6 * s - bw, r.y - 10 * s, bw, 17 * s);
                Fill(b, Amber, 3 * s);
                Text(b, t, F.Display, 12 * s, Hex("#241a00"), TextAnchor.MiddleCenter);
            }
            if (f.Follow) Tag(r.xMax - 58 * s, r.y + 24 * s, "Follow-up", Hex("#ffd23f"), Hex("#241a00"), s, 9);
            if (f.Best && !f.Selected && f.Combo == 0)
            {
                float bw = Width("BEST", F.Display, 11 * s) + 10 * s;
                var b = new Rect(r.center.x - bw / 2, r.yMax + 1 * s, bw, 14 * s);
                Fill(b, Green, 3 * s);
                Text(b, "BEST", F.Display, 11 * s, GreenInk, TextAnchor.MiddleCenter);
            }
            Fade = 1;
        }

        float ModW(ModChip m) => Width((m.Value > 0 ? "+" : "") + m.Value, F.Display, 12 * sc) + 17 * sc;

        /// <summary>A grey cost chip on the card's top row, right-aligned at x; returns the next x to the left.</summary>
        float CostChip(float right, float y, string icon, string text, Color bg, Color ink)
        {
            float s = sc, w = Width(text, F.MonoMed, 10 * s) + 18 * s;
            var r = new Rect(right - w, y, w, 15 * s);
            Fill(r, bg, 2 * s);
            Icon(new Rect(r.x + 3 * s, r.y + 3.5f * s, 8 * s, 8 * s), icon, ink);
            Text(new Rect(r.x + 13 * s, r.y, w - 14 * s, r.height), text, F.MonoMed, 10 * s, ink);
            return r.x - 3 * s;
        }

        /// <summary>The hover tooltip above a card: name, what it does, the toss, the five outcome chances and the odds
        /// changers (the slice's card tip).</summary>
        void Tip(PlayDesk desk, CardFace f, Rect card)
        {
            if (f == null) return;
            float s = sc, w = 300 * s, pad = 12 * s, iw = w - 2 * pad;
            string toss = f.Special ? "Can't be tossed" : "Toss: " + f.TossText;
            float th = Height(f.Text ?? "", F.Body, 13 * s, iw), toh = Height(toss, F.Body, 12 * s, iw);
            bool odds = f.Block == null && desk.ShowOdds;
            float h = pad + 24 * s + th + 6 * s + toh + 8 * s + (odds ? 5 * 19 * s + 6 * s : 0) + (odds && f.Chips.Count > 0 ? 22 * s : 0) + pad;
            var r = new Rect(Mathf.Clamp(card.center.x - w / 2, 4, Screen.width - w - 4), card.y - h - 24 * s, w, h);
            if (r.y < 4) r.y = 4;
            Shadow(r, 6 * s, s, 0.5f, 4);
            Fill(r, Hex("#0f1524", 0.97f), 6 * s);
            Stroke(r, LineC, 1, 6 * s);
            float y = r.y + pad, x = r.x + pad;
            Icon(new Rect(x, y + 4 * s, 14 * s, 14 * s), Fam(f.Family), C(CardStyle.FamilyInk(f.Family)));
            Text(new Rect(x + 20 * s, y, iw - 20 * s, 22 * s), f.Name, F.Display, 18 * s, Ink);
            y += 24 * s;
            Text(new Rect(x, y, iw, th), f.Text ?? "", F.Body, 13 * s, Ink, TextAnchor.UpperLeft, true); y += th + 6 * s;
            Text(new Rect(x, y, iw, toh), toss, F.Body, 12 * s, f.TossLive ? Accent : Muted, TextAnchor.UpperLeft, true); y += toh + 8 * s;
            if (!odds) return;
            string[] names = { "Critical failure", "Failure", "Neutral", "Success", "Critical success" };
            for (int i = 4; i >= 0; i--)
            {
                Fill(new Rect(x, y + 5 * s, 9 * s, 9 * s), C(CardStyle.Tier((Tier)i)), 2 * s);
                Text(new Rect(x + 16 * s, y, iw * 0.7f, 19 * s), names[i], F.Mono, 12 * s, Ink);
                Text(new Rect(x, y, iw, 19 * s), $"{f.Odds.P[i] * 100:F0}%", F.Mono, 12 * s, Ink, TextAnchor.MiddleRight);
                y += 19 * s;
            }
            y += 6 * s;
            float mx = x;
            foreach (var m in f.Chips)
            {
                string t = (m.Value > 0 ? "▲ " : "▼ ") + m.Name + " " + (m.Value > 0 ? "+" : "") + m.Value;
                float mw = Width(t, F.Mono, 11 * s) + 10 * s;
                if (mx + mw > r.xMax - pad) break;
                var mr = new Rect(mx, y, mw, 18 * s);
                Fill(mr, m.Value > 0 ? A(Green, 0.15f) : A(Red, 0.15f), 3 * s);
                Text(new Rect(mr.x + 5 * s, mr.y, mw - 5 * s, mr.height), t, F.Mono, 11 * s, m.Value > 0 ? Hex("#7ee2a8") : Hex("#ff8a8a"));
                mx += mw + 4 * s;
            }
        }

        void DragGhost(PlayDesk desk, HudLayout lay)
        {
            var d = desk.Drag;
            if (d == null || !d.On) return;
            var f = desk.Face(d.Uid);
            if (f == null) return;
            float w = (float)lay.CardW, h = (float)lay.CardH, s = sc;
            var r = new Rect((float)d.X - w / 2, (float)d.Y - h * 0.55f, w, h);
            Card(desk, f, r, true);
            var c = d.OverBin ? ComboBlue : d.OverPlay ? Green : Muted;
            Stroke(r.Expand(3 * s), c, 3 * s, 10 * s);
            string t = d.OverBin ? "Let go to toss" : d.OverPlay ? "Let go to play" : "Drag up to play";
            float tw = Width(t, F.Display, 13 * s) + 14 * s;
            var tr = new Rect(r.center.x - tw / 2, r.yMax + 6 * s, tw, 20 * s);
            Fill(tr, Hex("#090d18", 0.9f), 3 * s);
            Text(tr, t, F.Display, 13 * s, c, TextAnchor.MiddleCenter);
        }

        // ------------------------------------------------------------------ chips

        static string SortIcon(HandSort h) => h == HandSort.BestOdds ? "focus" : h == HandSort.Safest ? "shield" : "combo";

        void Chips(PlayDesk desk, HudLayout lay)
        {
            float s = sc;
            foreach (var (hit, box, label) in lay.ChipBoxes)
            {
                bool on = hit.Kind == HitKind.Sort ? (int)desk.Sort == hit.Arg
                        : hit.Kind == HitKind.AllFamilies ? desk.Filter == null
                        : hit.Kind == HitKind.Family ? desk.Filter == (CardFamily)hit.Arg
                        : hit.Kind == HitKind.FadeRisk && desk.FadeRisk;
                var r = R(box);
                string icon = hit.Kind == HitKind.Sort ? SortIcon((HandSort)hit.Arg) : hit.Kind == HitKind.Family ? Fam((CardFamily)hit.Arg) : hit.Kind == HitKind.FadeRisk ? "wreck" : null;
                bool hover = !view.Autoplay && Hover(r) && desk.Drag == null;
                if (hit.Kind == HitKind.Family && !on)
                {
                    // a family chip carries its colour on the icon, as on the slice
                    ButtonFace(r, label, s, B.Dash, true, null, null, hover, 13 * s);
                    float tw = Width(label, F.DisplayBold, 13 * s), ix = r.center.x - (tw + 15 * s) / 2;
                    Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Hex("#111725"), 3 * s);
                    Icon(new Rect(ix, r.center.y - 5.5f * s, 11 * s, 11 * s), icon, C(CardStyle.FamilyInk((CardFamily)hit.Arg)));
                    Text(new Rect(ix + 15 * s, r.y, tw + 4 * s, r.height), label, F.DisplayBold, 13 * s, Ink);
                }
                else ButtonFace(r, label, s, on ? B.On : B.Dash, true, icon, null, hover, 13 * s);
            }
        }

        // ------------------------------------------------------------------ the console: Focus, combo, toss bin, tiles

        void Console(PlayDesk desk, HudReadouts ro, HudLayout lay)
        {
            float s = sc;
            var con = R(lay.Console);
            Module(con, s, "Focus", "focus");
            var fo = ro.Focus;
            var fb = R(lay.FocusBar);
            // Focus: eight cells, the LCD percentage, then what it is doing
            float lcdW = 74 * s, cellsW = Mathf.Min(fb.width * 0.52f, 520 * s);
            var fc = fo.Free ? Green : fo.Low ? Red : fo.Mid ? Amber : Hex("#4fcf86");
            if (fo.Slowing) fc = FocusBlue;
            var cells = new Rect(fb.x, fb.y + 4 * s, cellsW, fb.height - 8 * s);
            Cells(cells, 8, (float)fo.Fill * 8, fc, s);
            if (fo.NextBeat > 0 && !fo.Free)
            {
                float a = cells.x + cells.width * (float)fo.Fill, b = Mathf.Min(cells.xMax, a + cells.width * (float)fo.NextBeat);
                Fill(new Rect(a, cells.y, b - a, cells.height), new Color(1, 1, 1, 0.16f), 2 * s);
            }
            LcdBox(new Rect(cells.xMax + 10 * s, fb.y, lcdW, fb.height), fo.Pct, 30 * s, s, fo.Low ? Hex("#ff7b7f") : (Color?)null);
            float nx = cells.xMax + 20 * s + lcdW;
            Text(new Rect(nx, fb.y, fb.xMax - nx, fb.height), fo.Note, F.DisplayBold, 14 * s, fo.Refill ? Green : fo.Slowing ? FocusBlue : Ink, TextAnchor.MiddleLeft, true);

            // the combo row
            var co = ro.Combo;
            var cb = R(lay.ComboBar);
            Fill(new Rect(cb.x, cb.y - 3 * s, cb.width, 1), new Color(1, 1, 1, 0.06f));
            Icon(new Rect(cb.x + 2 * s, cb.center.y - 7 * s, 14 * s, 14 * s), "combo", co.Live ? ComboBlue : Muted);
            if (co.Live)
            {
                var fam = co.Family is CardFamily cf ? C(CardStyle.FamilyInk(cf)) : ComboBlue;
                string t = $"COMBO ×{co.Link + 1}";
                float tw = Width(t, F.Display, 16 * s);
                Text(new Rect(cb.x + 22 * s, cb.y, tw + 4 * s, cb.height), t, F.Display, 16 * s, ComboBlue);
                var mr = new Rect(cb.x + 32 * s + tw, cb.center.y - 5 * s, Mathf.Min(320 * s, cb.width * 0.5f), 10 * s);
                Fill(mr, new Color(1, 1, 1, 0.08f), 3 * s);
                Fill(new Rect(mr.x, mr.y, mr.width * (float)co.Frac, mr.height), fam, 3 * s);
                LcdBox(new Rect(mr.xMax + 10 * s, cb.y + 1 * s, 56 * s, cb.height - 2 * s), co.Left.ToString("F1"), 22 * s, s, ComboBlue);
            }
            else
            {
                Text(new Rect(cb.x + 22 * s, cb.y, 90 * s, cb.height), "No combo", F.Display, 14 * s, Muted);
                Text(new Rect(cb.x + 110 * s, cb.y, cb.width * 0.55f, cb.height), "Land a card, then play one that glows blue ▸", F.Body, 13 * s, Muted);
            }
            if (co.BoardMax > 0 && !co.Live)
            {
                float bx = cb.xMax - co.BoardMax * 16 * s;
                Text(new Rect(bx - 96 * s, cb.y, 90 * s, cb.height), "Crew board", F.Display, 12 * s, Muted, TextAnchor.MiddleRight);
                for (int i = 0; i < co.BoardMax; i++)
                    Fill(new Rect(bx + i * 16 * s, cb.center.y - 5 * s, 11 * s, 10 * s), i < co.Board ? Amber : new Color(1, 1, 1, 0.12f), 2 * s);
            }

            // the toss bin: a dashed well, blue when a dragged card can land in it
            var bin = R(lay.TossBin);
            bool over = desk.Drag != null && desk.Drag.On && desk.Drag.OverBin;
            bool live = co.BinLive && desk.Drag != null;
            Fill(bin, over ? A(ComboBlue, 0.35f) : live ? A(ComboBlue, 0.18f) : new Color(0, 0, 0, 0.3f), 4 * s);
            Dashed(bin, over || co.BinLive ? ComboBlue : Hex("#4a5570"), s);
            Icon(new Rect(bin.center.x - 9 * s, bin.y + 10 * s, 18 * s, 18 * s), "draw", over ? Color.white : Muted);
            Text(new Rect(bin.x, bin.y + 30 * s, bin.width, 18 * s), "Toss", F.Display, 14 * s, over ? Color.white : Ink, TextAnchor.MiddleCenter);
            Text(new Rect(bin.x + 4 * s, bin.y + 46 * s, bin.width - 8 * s, 14 * s), "+1 board charge", F.Mono, 9 * s, Muted, TextAnchor.MiddleCenter);
            if (desk.Drag != null && desk.Drag.On)
                Text(new Rect(con.x, con.yMax + 2 * s, con.width, 14 * s), co.BinText, F.Mono, 11 * s, co.BinLive ? ComboBlue : Muted, TextAnchor.MiddleCenter);

            // toss tiles above the console: a countdown, or READY for a banked buff
            float tx = (float)lay.Tiles.X;
            foreach (var t in co.Tiles)
            {
                string label = t.Ready ? t.Text : $"{t.Text}  {t.Left:F0}s";
                float w = Width(label, F.DisplayBold, 13 * s) + (t.Ready ? 58 * s : 20 * s);
                var tr = new Rect(tx, (float)lay.Tiles.Y, w, (float)lay.Tiles.H);
                if (t.Glow) Stroke(tr.Expand(3 * s), A(ComboBlue, 0.5f), 3 * s, 7 * s);
                Fill(tr, t.Glow ? Hex("#123047") : Hex("#111725", 0.95f), 4 * s);
                Stroke(tr, t.Ready ? Amber : ComboBlue, 1.5f * s, 4 * s);
                Text(new Rect(tr.x + 10 * s, tr.y, w, tr.height), label, F.DisplayBold, 13 * s, Ink);
                if (t.Ready) Tag(tr.xMax - 50 * s, tr.y + (tr.height - 15 * s) / 2, "Ready", Amber, PlateInk, s, 9);
                tx += w + 6 * s;
            }
        }

        static void Dashed(Rect r, Color c, float s)
        {
            float d = 6 * s, g = 4 * s, t = Mathf.Max(1, 1.5f * s);
            for (float x = r.x + 4 * s; x < r.xMax - 4 * s; x += d + g)
            {
                float w = Mathf.Min(d, r.xMax - 4 * s - x);
                Fill(new Rect(x, r.y, w, t), c); Fill(new Rect(x, r.yMax - t, w, t), c);
            }
            for (float y = r.y + 4 * s; y < r.yMax - 4 * s; y += d + g)
            {
                float h = Mathf.Min(d, r.yMax - 4 * s - y);
                Fill(new Rect(r.x, y, t, h), c); Fill(new Rect(r.xMax - t, y, t, h), c);
            }
        }

        // ------------------------------------------------------------------ dash: car, position, Momentum, Heat

        static Color Threatened(Threat? t, Color normal, double clock) =>
            t is Threat th && Mathf.Repeat((float)clock, 0.8f) < 0.5f ? (th.Red ? Hex("#ff6b70") : Amber) : normal;

        void Dash(DashReadout d, HudLayout lay)
        {
            float s = sc;
            var r = R(lay.Dash);
            double clock = view.Desk.Clock;
            float gap = 10 * s, carW = r.width * 0.42f;
            var car = new Rect(r.x, r.y + 8 * s, carW, r.height - 8 * s);
            float rx = car.xMax + gap, rw = r.xMax - rx, mh = (r.height - 8 * s - 2 * 14 * s) / 3;
            var pos = new Rect(rx, r.y + 8 * s, rw, mh);
            var mom = new Rect(rx, pos.yMax + 14 * s, rw, mh);
            var heat = new Rect(rx, mom.yMax + 14 * s, rw, mh);

            // CAR: a top-down car in the condition colours, tires at the corners
            var carEdge = d.CarThreat is Threat ct ? Threatened(ct, ModEdge, clock) : ModEdge;
            Module(car, s, d.Kart ? "Kart" : "Car", "car", carEdge, d.CarThreat != null);
            var tc = C(CardStyle.Condition(d.Tires)); var bc = C(CardStyle.Condition(d.Body));
            if (d.Tires < 20 && Mathf.Repeat((float)clock, 0.6f) < 0.3f) tc = A(tc, 0.4f);
            float bw = car.width * 0.5f, bh = car.height - 84 * s;
            var body = new Rect(car.center.x - bw / 2, car.y + 22 * s, bw, bh);
            float tw = 10 * s, th = 30 * s;
            foreach (var (tx, ty) in new[] { (body.x - tw + 2 * s, body.y + 14 * s), (body.xMax - 2 * s, body.y + 14 * s), (body.x - tw + 2 * s, body.yMax - 14 * s - th), (body.xMax - 2 * s, body.yMax - 14 * s - th) })
            {
                Fill(new Rect(tx, ty, tw, th), A(tc, 0.85f), 3 * s);
                Stroke(new Rect(tx, ty, tw, th), new Color(0, 0, 0, 0.5f), 1, 3 * s);
            }
            // board Q189 art: the painted top-down car (UiArt.CarTop), tinted with the body's condition colour
            Art(body, UiArt.CarTop(d.Kart), bc);
            float cy = body.y + bh * 0.12f;
            var tl = new Rect(body.x - 6 * s, cy, bw + 12 * s, 38 * s);
            Fill(tl, Hex("#0d1a12", 0.92f), 4 * s); Stroke(tl, A(tc, 0.8f), 1, 4 * s);
            Text(new Rect(tl.x, tl.y + 2 * s, tl.width, 12 * s), "Tires", F.Display, 10 * s, Muted, TextAnchor.MiddleCenter);
            Text(new Rect(tl.x, tl.y + 12 * s, tl.width, 26 * s), d.Tires + "%", F.Display, 22 * s, tc, TextAnchor.MiddleCenter);
            var bl = new Rect(body.x - 6 * s, body.y + bh * 0.62f, bw + 12 * s, 38 * s);
            Text(new Rect(bl.x, bl.y, bl.width, 12 * s), "Body", F.Display, 10 * s, Muted, TextAnchor.MiddleCenter);
            Text(new Rect(bl.x, bl.y + 10 * s, bl.width, 26 * s), d.Body + "%", F.Display, 22 * s, bc, TextAnchor.MiddleCenter);
            // the change flash, the threat tag and the condition legend under the car
            Flash(car, d.TiresD != 0 && clock - d.TiresAt < clock - d.BodyAt ? d.TiresAt : d.BodyAt, d.TiresD != 0 && clock - d.TiresAt < clock - d.BodyAt ? d.TiresD : d.BodyD);
            float ly = car.yMax - 48 * s;
            if (d.CarThreat is Threat ctt) Text(new Rect(car.x + 6 * s, ly, car.width - 12 * s, 16 * s), ctt.Tag, F.Display, 12 * s, ctt.Red ? Hex("#ff6b70") : Amber, TextAnchor.MiddleCenter);
            var leg = new Rect(car.x + 10 * s, car.yMax - 26 * s, car.width - 20 * s, 5 * s);
            for (int i = 0; i < 20; i++) Fill(new Rect(leg.x + leg.width * i / 20f, leg.y, leg.width / 20f + 0.5f, leg.height), C(CardStyle.Condition(i * 5.26)));
            Text(new Rect(leg.x, leg.yMax + 1 * s, leg.width, 12 * s), "0%", F.Mono, 9 * s, Muted);
            Text(new Rect(leg.x, leg.yMax + 1 * s, leg.width, 12 * s), "100%", F.Mono, 9 * s, Muted, TextAnchor.MiddleRight);

            // POSITION: the LCD, expected and the gap ahead / behind
            var pe = d.PosThreat is Threat ptt ? Threatened(ptt, ModEdge, clock) : ModEdge;
            Module(pos, s, "Position", "pos", pe, d.PosThreat != null);
            var lcd = new Rect(pos.x + 10 * s, pos.y + 14 * s, pos.width * 0.52f, pos.height - 24 * s);
            LcdBox(lcd, "P" + d.Pos, 46 * s, s, d.Pos <= d.Expected ? LcdInk : Ink, TextAnchor.MiddleLeft, "P88");
            float ex = lcd.xMax + 8 * s, ew = pos.xMax - 10 * s - ex;
            Text(new Rect(ex, pos.y + 12 * s, ew, 14 * s), "Exp", F.Display, 11 * s, Muted, TextAnchor.MiddleRight);
            Text(new Rect(ex, pos.y + 22 * s, ew, 26 * s), "P" + d.Expected, F.Lcd, 28 * s, Ink, TextAnchor.MiddleRight);
            string sub = d.PosThreat is Threat pt ? pt.Tag : d.Pos <= d.Expected ? d.Behind : d.Ahead;
            Color subC = d.PosThreat is Threat pt2 ? (pt2.Red ? Hex("#ff7b7f") : Amber) : d.Pos <= d.Expected ? Green : Hex("#ff7b7f");
            Text(new Rect(ex - 30 * s, pos.yMax - 24 * s, ew + 30 * s, 16 * s), sub, F.DisplayBold, 12 * s, subC, TextAnchor.MiddleRight);
            Flash(pos, d.PosAt, d.PosD);

            // MOMENTUM and HEAT: state word, LCD count, five cells
            Meter5(mom, "Momentum", "mom", d.Momentum, Amber, d.MomThreat, d.MomAt, d.MomD, d.Momentum >= 5, d.Momentum == 0 ? "Flat" : d.Momentum >= 4 ? "Rolling" : "Building",
                d.Kart ? $"Tow {d.Tow}/3" : d.Banked);
            Meter5(heat, "Heat", "heat", d.Heat, d.Heat >= 3 ? Red : Orange, d.HeatThreat, d.HeatAt, d.HeatD, d.Heat >= 5, d.Heat == 0 ? "Cool" : d.Heat >= 3 ? "Hot" : "Warm", d.Stance);
        }

        void Meter5(Rect r, string label, string icon, int n, Color on, Threat? threat, double at, int delta, bool full, string state, string note)
        {
            float s = sc;
            double clock = view.Desk.Clock;
            var edge = threat is Threat t ? Threatened(t, ModEdge, clock) : full ? on : ModEdge;
            Module(r, s, label, icon, edge, threat != null || full);
            Text(new Rect(r.x + 12 * s, r.y + 12 * s, r.width * 0.6f, 20 * s), state, F.Display, 12 * s, threat is Threat tt ? (tt.Red ? Hex("#ff7b7f") : Amber) : Muted);
            if (threat is Threat t3) Text(new Rect(r.x + 50 * s, r.y + 12 * s, r.width - 90 * s, 20 * s), t3.Tag, F.Display, 11 * s, t3.Red ? Hex("#ff7b7f") : Amber);
            Text(new Rect(r.xMax - 40 * s, r.y + 8 * s, 30 * s, 26 * s), n.ToString(), F.Lcd, 26 * s, Ink, TextAnchor.MiddleRight);
            Cells(new Rect(r.x + 10 * s, r.y + 36 * s, r.width - 20 * s, 15 * s), 5, n, on, s);
            if (!string.IsNullOrEmpty(note))
            {
                float w = Mathf.Min(r.width - 20 * s, Width(note, F.Display, 10 * s) + 12 * s);
                var nr = new Rect(r.xMax - 8 * s - w, r.yMax - 9 * s, w, 15 * s);
                Fill(nr, Hex("#111725"), 2 * s); Stroke(nr, Amber, 1, 2 * s);
                Text(nr, note, F.Display, 10 * s, Amber, TextAnchor.MiddleCenter);
            }
            Flash(r, at, delta);
        }

        /// <summary>A module's outline flashes green or red for a moment when its number changes, with the change floating up.</summary>
        void Flash(Rect r, double at, int delta)
        {
            if (delta == 0) return;
            double age = view.Desk.Clock - at;
            if (age >= 1.2 || age < 0) return;
            float s = sc, k = (float)(1 - age / 1.2);
            var c = delta > 0 ? Green : Red;
            Stroke(r.Expand(2 * s), A(c, k), 3 * s, 9 * s);
            Text(new Rect(r.xMax - 54 * s, r.y + 4 * s - (float)(age * 24 * s), 46 * s, 20 * s), (delta > 0 ? "+" : "") + delta, F.Display, 18 * s, A(c, k), TextAnchor.MiddleRight);
        }

        // ------------------------------------------------------------------ the live odds gauge and the beat clock

        void Gauge(GaugeReadout g, HudLayout lay)
        {
            float s = sc;
            var r = R(lay.Gauge);
            Module(r, s, "Live odds", "focus", g.Armed ? Amber : (Color?)null, g.Armed);
            float x = r.x + 12 * s, w = r.width - 24 * s, y = r.y + 12 * s;
            Text(new Rect(x, y, w, 16 * s), g.Status, F.Display, 11 * s, g.Armed ? Amber : Muted, TextAnchor.MiddleRight);
            y += 14 * s;
            Text(new Rect(x, y, w, 24 * s), g.Title, F.Display, 20 * s, g.Has ? Amber : Muted);
            y += 26 * s;
            var arc = new Rect(r.center.x - 92 * s, y, 184 * s, 98 * s);
            Art(arc, UiArt.GaugeFace(Theme));
            GaugeArc(arc);
            if (g.Has && view.Desk.ShowOdds)
            {
                // the needle sweeps the half ring from red (0%) to green (100%)
                var c = new Vector2(arc.center.x, arc.y + arc.height * 0.94f);
                float ang = Mathf.PI * (1 - (float)g.Odds.Succ), len = arc.width * 0.46f;
                var tip = c + new Vector2(Mathf.Cos(ang), -Mathf.Sin(ang)) * len;
                LineSeg(c, tip, 5 * s, new Color(0, 0, 0, 0.5f));
                LineSeg(c, tip, 3 * s, Color.white);
                Fill(new Rect(c.x - 6 * s, c.y - 6 * s, 12 * s, 12 * s), Ink, 6 * s);
                Text(new Rect(x, arc.y + 40 * s, w, 46 * s), g.Succ + "%", F.Display, 44 * s, Ink, TextAnchor.MiddleCenter);
                y = arc.yMax + 2 * s;
                Text(new Rect(x, y, w, 14 * s), $"success · wreck {g.Wreck}%", F.Mono, 11 * s, Muted, TextAnchor.MiddleCenter);
                y += 16 * s;
                Bands(new Rect(x, y, w, 7 * s), g.Odds);
                y += 11 * s;
                foreach (var t in g.Tags)
                {
                    if (y > lay.PlayButton.Y - 16 * s) break;
                    Text(new Rect(x, y, w, 14 * s), $"{(t.Value > 0 ? "▲" : "▼")} {t.Label} {(t.Value > 0 ? "+" : "")}{t.Value:F0}", F.Mono, 11 * s, t.Value > 0 ? Hex("#7ee2a8") : Hex("#ff8a8a"));
                    y += 14 * s;
                }
            }
            else Text(new Rect(x, arc.y + 40 * s, w, 46 * s), g.Has ? "?" : "—", F.Display, 44 * s, Muted, TextAnchor.MiddleCenter);
            var pb = R(lay.PlayButton);
            var aim = view.Desk.Aim;
            if (aim != null) { ButtonFace(pb, aim.Out ? "Let go to cancel" : g.PlayLabel, s, aim.Out ? B.Danger : B.Primary, true, null, null, true, 16 * s); }
            else ButtonFace(pb, g.PlayLabel, s, g.CanPlay ? B.Primary : B.Dash, g.CanPlay, null, null, Hover(pb), 16 * s);
        }

        void Clock(BeatClockReadout c, HudLayout lay)
        {
            float s = sc;
            var r = R(lay.Clock);
            var col = c.State == ClockState.Draw ? Amber : c.State == ClockState.Soon ? (Mathf.Repeat((float)view.Desk.Clock, 0.5f) < 0.25f ? Red : Amber)
                    : c.State == ClockState.Mid ? Amber : c.State == ClockState.Idle ? Muted : Green;
            Module(r, s, "Beat clock", "clock", c.Slow ? FocusBlue : (Color?)null, c.Slow);
            // the dial: a ring with a sweeping hand
            float d = r.height - 34 * s;
            var dial = new Rect(r.x + 12 * s, r.y + 12 * s, d, d);
            Art(dial, UiArt.Dial(Theme));
            Ring(dial.Expand(-4 * s), A(col, 0.9f));
            float ang = Mathf.PI / 2 - Mathf.PI * 2 * (float)c.Frac;
            LineSeg(dial.center, dial.center + new Vector2(Mathf.Cos(ang), -Mathf.Sin(ang)) * (d * 0.38f), 3 * s, Ink);
            Fill(new Rect(dial.center.x - 3 * s, dial.center.y - 3 * s, 6 * s, 6 * s), Ink, 3 * s);
            var lcd = new Rect(dial.xMax + 8 * s, r.y + 12 * s, 78 * s, d);
            LcdBox(lcd, c.Num, 46 * s, s, col == Muted ? (Color?)Muted : col == Green ? LcdInk : col, TextAnchor.MiddleCenter, "88");
            float tx = lcd.xMax + 8 * s, tw = r.xMax - 10 * s - tx;
            Text(new Rect(tx, r.y + 12 * s, tw, 18 * s), c.Unit, F.Mono, 10 * s, Muted);
            Text(new Rect(tx, r.y + 24 * s, tw, 34 * s), c.Label, F.Display, 16 * s, Ink, TextAnchor.UpperLeft, true);
            Text(new Rect(tx, r.y + 56 * s, tw, 16 * s), c.Sub, F.Display, 11 * s, c.Slow ? FocusBlue : Amber, TextAnchor.UpperLeft, true);
            Cells(new Rect(r.x + 12 * s, r.yMax - 16 * s, r.width - 24 * s, 7 * s), 12, (float)c.Frac * 12, col, s);
        }

        // ------------------------------------------------------------------ pit road

        void PitDock(PitReadout p, HudLayout lay)
        {
            if (!p.Show) return;
            float s = sc;
            var r = R(lay.PitDock);
            Module(r, s, "Pit stop", "pit", p.Caution ? Amber : (Color?)null, p.Caution);
            Text(new Rect(r.x + 12 * s, r.y + 10 * s, r.width - 24 * s, 20 * s), p.Title, F.Display, 14 * s, p.Caution ? Amber : Ink);
            foreach (var (hit, box, label) in lay.PitBoxes)
            {
                if (hit.Kind == HitKind.Skip) continue;
                var b = R(box);
                bool on = hit.Kind == HitKind.Strategy ? (int)p.Strategy == hit.Arg
                        : hit.Kind == HitKind.CautionCall ? (int)p.Mine == hit.Arg
                        : hit.Kind == HitKind.PitButton && p.Requested;
                bool chief = hit.Kind == HitKind.CautionCall && (int)p.Chief == hit.Arg;
                bool live = hit.Kind != HitKind.PitButton || p.CanPress;
                bool hover = live && Hover(b);
                if (hit.Kind == HitKind.PitButton)
                {
                    // the big PIT key: amber on dark, lit when requested
                    float f0 = Fade;
                    if (!live) Fade = f0 * 0.5f;
                    Slice(b, UiArt.Button(Theme, on ? UiButton.Primary : UiButton.ChipOn, AmberRgb, hover && !on), s, UiArt.ButtonMargin);
                    Fade = f0;
                    Text(b, label, F.Display, 18 * s, on ? PlateInk : live ? Amber : A(Amber, 0.5f), TextAnchor.MiddleCenter);
                }
                else
                {
                    ButtonFace(b, label, s, on ? B.On : B.Dash, true, null, null, hover, 12 * s);
                    if (on) Stroke(b, Amber, 1.5f * s, 3 * s);
                }
                if (chief) Tag(b.center.x - 18 * s, b.yMax - 4 * s, "Chief", Accent, Bg, s, 8);
            }
            Text(new Rect(r.x + 12 * s, r.yMax - 44 * s, r.width - 24 * s, 16 * s), p.Plan, F.Mono, 11 * s, Muted);
            Text(new Rect(r.x + 12 * s, r.yMax - 25 * s, r.width - 24 * s, 16 * s), p.Fuel, F.Mono, 11 * s, Muted);
        }

        /// <summary>Board Q173: the skip key over the pit module. Dark with a blue edge when the race is quiet; lit blue while it
        /// fast-forwards (press again to take over).</summary>
        void SkipKey(PlayDesk desk, HudLayout lay)
        {
            if (!lay.SkipShown) return;
            float s = sc;
            var b = R(lay.SkipButton);
            bool on = desk.Skipping, hover = Hover(b);
            float pulse = on ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6) : 1;
            float f0 = Fade;
            if (on) Fade = f0 * pulse;
            Slice(b, UiArt.Button(Theme, on ? UiButton.Primary : UiButton.ChipOn, new Rgb(FocusBlue.r, FocusBlue.g, FocusBlue.b), hover && !on), s, UiArt.ButtonMargin);
            Fade = f0;
            var key = view.Pad != null && view.Pad.Active ? PadGlyphs.Of(view.Pad.Style, PadButton.Skip) : "K";
            Text(new Rect(b.x + 12 * s, b.y, b.width - 60 * s, b.height), on ? "SKIPPING » TAKE OVER" : desk.Race.SkipToRestart ? "SKIP TO THE RESTART »" : "SKIP TO NEXT BATTLE »", F.Display, 14 * s, on ? Bg : FocusBlue);
            Text(new Rect(b.x, b.y, b.width - 10 * s, b.height), key, F.Mono, 11 * s, on ? Bg : Muted, TextAnchor.MiddleRight);
        }

        void PitStop(PitReadout p, HudLayout lay)
        {
            float s = sc;
            var r = R(lay.PitStop);
            if (p.Stop == PitGamePhase.Done)
            {
                var rr = new Rect(r.center.x - 220 * s, r.yMax - 60 * s, 440 * s, 48 * s);
                Module(rr, s, null, null, p.Result.StartsWith("Perfect") ? Green : (Color?)null);
                Text(rr, p.Result, F.Display, 18 * s, p.Result.StartsWith("Perfect") ? Green : Ink, TextAnchor.MiddleCenter);
                return;
            }
            Module(r, s, "Pit stop", "pit", Amber);
            if (p.Stop == PitGamePhase.Plan)
            {
                Text(new Rect(r.x + 14 * s, r.y + 12 * s, r.width - 28 * s, 22 * s), $"Plan your stop · {p.PlanLeft:F0} s", F.Display, 18 * s, Ink);
                Text(new Rect(r.x + 14 * s, r.y + 12 * s, r.width - 28 * s, 22 * s), $"Tires {p.Tire:F1} s · Fuel {p.FuelLane:F1} s · Adjust {p.Adjust:F1} s = {p.Total:F1} s", F.Mono, 12 * s, Muted, TextAnchor.MiddleRight);
                int i = 0;
                foreach (var (hit, box, _) in lay.StopBoxes)
                {
                    var b = R(box);
                    if (hit.Kind == HitKind.PitCard)
                    {
                        var c = p.Hand[i++];
                        Shadow(b, 6 * s, s, 0.4f, 3);
                        if (c.on) Stroke(b.Expand(3 * s), Green, 3 * s, 9 * s);
                        Fill(b, Skin.Card, 6 * s);
                        Fill(new Rect(b.x, b.y, b.width, 12 * s), C(CardStyle.Family(CardFamily.Pit)), 6 * s);
                        Fill(new Rect(b.x, b.y + 6 * s, b.width, 6 * s), Skin.Card);
                        Text(new Rect(b.x + 6 * s, b.y + 12 * s, b.width - 12 * s, 20 * s), c.name, F.Display, 14 * s, CardInk);
                        Tag(b.x + 6 * s, b.y + 34 * s, c.lane + (c.prep ? " · Prep" : ""), CardChip, CardChipInk, s, 9);
                        Text(new Rect(b.x + 6 * s, b.y + 54 * s, b.width - 12 * s, b.height - 76 * s), c.text ?? "", F.Body, 11 * s, CardMuted, TextAnchor.UpperLeft, true);
                        Text(new Rect(b.x + 6 * s, b.yMax - 20 * s, b.width - 12 * s, 16 * s), c.on ? "IN" : c.block ?? "Click to use", F.Display, 11 * s, c.on ? OddsHi : c.block != null ? OddsLo : CardMuted);
                    }
                    else
                    {
                        bool go = hit.Kind == HitKind.PitGo;
                        ButtonFace(b, go ? "Go" : "Crew chief's plan", s, go ? B.Primary : B.Normal, true, null, null, Hover(b), go ? 20 * s : 14 * s);
                    }
                }
            }
            else if (p.Stop == PitGamePhase.Work)
            {
                Text(new Rect(r.x + 14 * s, r.y + 12 * s, r.width - 28 * s, 40 * s), "Drop the jack when the slowest lane is done: early risks a loose wheel, late loses time (Enter)", F.BodyBold, 14 * s, Ink, TextAnchor.UpperLeft, true);
                double span = p.Total + p.Window * 2.5 + 0.5;
                var bar = new Rect(r.x + 20 * s, r.y + 90 * s, r.width - 40 * s, 26 * s);
                Fill(bar, new Color(0, 0, 0, 0.4f), 4 * s);
                Fill(new Rect(bar.x + bar.width * (float)(p.Total / span), bar.y, bar.width * (float)(p.Window / span), bar.height), A(Green, 0.7f), 3 * s);
                Fill(new Rect(bar.x, bar.y + bar.height * 0.35f, bar.width * Mathf.Clamp01((float)(p.Elapsed / span)), bar.height * 0.3f), Ink, 2 * s);
                Fill(new Rect(bar.x + bar.width * Mathf.Clamp01((float)(p.Elapsed / span)) - 2 * s, bar.y - 5 * s, 4 * s, bar.height + 10 * s), Amber, 2 * s);
                Text(new Rect(bar.x, bar.yMax + 6 * s, bar.width, 18 * s), $"{p.Elapsed:F1} s of {p.Total:F1} s", F.Mono, 12 * s, Muted, TextAnchor.MiddleCenter);
                foreach (var (hit, box, _) in lay.StopBoxes)
                {
                    var b = R(box);
                    bool inWin = p.Elapsed >= p.Total && p.Elapsed <= p.Total + p.Window;
                    Slice(b, UiArt.Button(Theme, inWin ? UiButton.Primary : UiButton.ChipOn, inWin ? (Rgb?)null : AmberRgb, false, 7), s, UiArt.ButtonMargin);
                    Text(b, "Release", F.Display, 24 * s, inWin ? GreenInk : Amber, TextAnchor.MiddleCenter);
                }
            }
        }

        // ------------------------------------------------------------------ the radio lane

        static readonly Color AmberBox = Hex("#e9b52f", 0.97f), AdviceBox = Hex("#dfe6f3", 0.97f), RadioInk = Hex("#241a00");

        /// <summary>The slice's amber radio box just above the hand: who's talking, the call, Try it / No thanks with the odds,
        /// what it pays and costs, the crew level, and the countdown. Advice is pale blue; the pit call has no buttons.</summary>
        void Radio(RadioReadout rr, HudLayout lay)
        {
            if (!rr.Show) return;
            float s = sc;
            var r = R(lay.Radio);
            Shadow(r, 6 * s, s, 0.5f, 4);
            Fill(r, rr.Advice || rr.PitCall ? AdviceBox : AmberBox, 6 * s);
            Fill(new Rect(r.x, r.y, 5 * s, r.height), RadioInk, 2 * s);
            float x = r.x + 14 * s, w = r.width - 26 * s;
            Icon(new Rect(x, r.y + 10 * s, 12 * s, 12 * s), "crew", RadioInk);
            Text(new Rect(x + 16 * s, r.y + 8 * s, w, 16 * s), "Radio · " + rr.Who, F.Display, 13 * s, RadioInk);
            Text(new Rect(x, r.y + 8 * s, w, 16 * s), rr.Tag + (rr.Wits != null ? " · " + rr.Wits : "") + (rr.Left != null ? " · " + rr.Left : ""), F.Mono, 11 * s, A(RadioInk, 0.85f), TextAnchor.MiddleRight);
            Text(new Rect(x, r.y + 28 * s, w, 30 * s), rr.Line, F.BodyBold, 15 * s, RadioInk, TextAnchor.UpperLeft, true);
            foreach (var (hit, box, label) in lay.RadioBoxes)
            {
                var b = R(box);
                bool take = hit.Kind == HitKind.RadioTake;
                bool hover = Hover(b);
                Fill(b, take ? (hover ? Hex("#3a2c05") : RadioInk) : (hover ? A(RadioInk, 0.12f) : new Color(0, 0, 0, 0)), 4 * s);
                Stroke(b, RadioInk, 1.5f * s, 4 * s);
                Text(b, label + (take ? "  (Y)" : "  (N)"), F.Display, 14 * s, take ? Amber : RadioInk, TextAnchor.MiddleCenter);
            }
            if (rr.Risky)
            {
                var last = lay.RadioBoxes[lay.RadioBoxes.Count - 1].box;
                Text(new Rect((float)last.Right + 10 * s, r.y + 60 * s, r.xMax - (float)last.Right - 22 * s, 32 * s), $"{rr.Win} / risk: {rr.Risk.ToLowerInvariant()}", F.Body, 12 * s, RadioInk, TextAnchor.UpperLeft, true);
                Text(new Rect(x, r.y + 98 * s, w, 16 * s), rr.Crew, F.Mono, 11 * s, A(RadioInk, 0.8f));
            }
            if (rr.Frac > 0) Fill(new Rect(r.x, r.yMax - 4 * s, r.width * (float)rr.Frac, 4 * s), RadioInk, 2 * s);
        }

        // ------------------------------------------------------------------ pauses and toasts

        void Pause(PlayDesk desk, HudLayout lay)
        {
            if (!desk.Driver.Paused || desk.Race.Done) return;
            float s = sc;
            var r = R(lay.PauseBox);
            Module(r, s, desk.BeatPaused ? "Draw beat" : "Paused", desk.BeatPaused ? "draw" : "clock", desk.BeatPaused ? Amber : (Color?)null, desk.BeatPaused);
            Text(new Rect(r.x, r.y + 10 * s, r.width, 40 * s), desk.BeatPaused ? "Draw" : "Paused", F.Display, 34 * s, desk.BeatPaused ? Amber : Ink, TextAnchor.MiddleCenter);
            Text(new Rect(r.x + 14 * s, r.y + 50 * s, r.width - 28 * s, 40 * s), PauseText(desk), F.Body, 13 * s, Muted, TextAnchor.MiddleCenter, true);
        }

        string PauseText(PlayDesk desk)
        {
            var pad = view.Pad;
            if (pad == null || !pad.Active)
                return desk.BeatPaused ? "Plan your next move. Play a card, hold Space, or press P (or click here) to go green." : "Pick cards and watch their odds. P resumes.";
            string G(PadButton b) => PadGlyphs.Of(pad.Style, b);
            return desk.BeatPaused ? $"Plan your next move. Play a card ({G(PadButton.Confirm)} twice), hold {G(PadButton.Aim)}, or press {G(PadButton.Pause)} to go green."
                                   : $"Pick cards and watch their odds. {G(PadButton.Pause)} resumes.";
        }

        void ToastBox(PlayDesk desk, HudLayout lay)
        {
            if (!(desk.Toast is Toast t)) return;
            float s = sc;
            double age = desk.Clock - t.At;
            float a = (float)Mathf.Clamp01((float)((PlayDesk.ToastSec - age) / 0.4));
            var r = R(lay.Toast);
            Fade = a;
            Shadow(r, 6 * s, s, 0.5f, 4);
            Fill(r, A(C(t.Bg), 0.96f), 6 * s);
            Fill(new Rect(r.x + 8 * s, r.y + 1, r.width - 16 * s, 1), new Color(1, 1, 1, 0.25f));
            Text(new Rect(r.x, r.y + 5 * s, r.width, 26 * s), t.Title, F.Display, 22 * s, Color.white, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(t.Sub)) Text(new Rect(r.x, r.y + 31 * s, r.width, 20 * s), t.Sub, F.BodyBold, 13 * s, A(Color.white, 0.88f), TextAnchor.MiddleCenter);
            Fade = 1;
        }
    }

}
