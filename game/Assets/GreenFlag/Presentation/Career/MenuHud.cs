using GreenFlag.View;
using UnityEngine;
using static GreenFlag.Presentation.Skin;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// Draws a CareerMenu page in immediate-mode GUI (step 34), in the browser slice's look (Skin): a centred column on the
    /// slice's dark background, the mono eyebrow, the big condensed title with your bank, the sections as rounded panels in
    /// two columns on a wide screen (one on a narrow or Switch-sized one), list rows as the slice's dark row buttons with a
    /// family-colour edge, and the action bar along the bottom with the green primary button. The focused control gets an
    /// amber ring when the controller or the arrow keys are in use.
    /// </summary>
    public sealed class MenuHud
    {
        readonly CareerFlow flow;
        float scale = -1;
        Vector2 scroll;
        Rect focusRect;
        bool focusSeen;

        public MenuHud(CareerFlow flow) { this.flow = flow; }

        // text sizes at 1080p
        const float TextPx = 15, SmallPx = 13, RowPx = 15, BtnPx = 15, H3Px = 19;

        public void Draw()
        {
            scale = Mathf.Clamp(Screen.height / 1080f, 0.6f, 2f);
            var m = flow.Menu;
            var e = Event.current;
            if (e.type == EventType.KeyDown) Keys(e);
            if (e.type == EventType.MouseMove || e.type == EventType.MouseDown) flow.PadActive = false;
            var page = m.Page();
            if (flow.PadActive) flow.Focus.Current(page);
            float s = scale, W = Screen.width, H = Screen.height;
            Fill(new Rect(0, 0, W, H), Bg);
            // a faint green glow at the top, as the slice's body background
            Grad(new Rect(0, 0, W, 260 * s), Hex("#2fb36a", 0.05f), new Color(0, 0, 0, 0));

            // the column: the slice's pages are 1080 px wide, centred
            float colW = Mathf.Min(W - 48 * s, 1080 * s), L = (W - colW) / 2;

            // header
            float y = 26 * s;
            Text(new Rect(L, y, colW, 18 * s), (page.Eyebrow ?? "").ToUpperInvariant(), F.Mono, 12 * s, Muted);
            y += 20 * s;
            float moneyW = page.Money != null ? Width(page.Money, F.Display, 30 * s) + 10 * s : 0;
            bool titlePage = page.Screen == CareerScreen.Title;
            float tpx = titlePage ? 76 * s : 34 * s, th = titlePage ? 82 * s : 44 * s;
            var tc = page.TitleColor is Rgb tcol ? Kit.C(tcol) : Ink;
            string title = page.Title ?? "";
            if (titlePage && title.LastIndexOf(' ') > 0)
            {
                // GREEN FLAG DECK: the last word in green
                int k = title.LastIndexOf(' ');
                string a = title.Substring(0, k + 1), b = title.Substring(k + 1);
                float aw = Width(a, F.Display, tpx);
                Text(new Rect(L, y, aw + 4 * s, th), a, F.Display, tpx, tc);
                Text(new Rect(L + aw, y, colW - aw, th), b, F.Display, tpx, Green);
            }
            else Text(new Rect(L, y, colW - moneyW, th), title, F.Display, tpx, tc);
            if (page.Money != null) Text(new Rect(L + colW - moneyW, y, moneyW, th), page.Money, F.Display, 30 * s, Amber, TextAnchor.MiddleRight);
            y += th + 2 * s;
            if (!string.IsNullOrEmpty(page.Sub))
            {
                float sw = titlePage ? Mathf.Min(colW, 620 * s) : colW;
                float h = Height(page.Sub, F.Body, (titlePage ? 15 : 13) * s, sw);
                Text(new Rect(L, y, sw, h), page.Sub, F.Body, (titlePage ? 15 : 13) * s, Muted, TextAnchor.UpperLeft, true);
                y += h + 10 * s;
            }
            if (!string.IsNullOrEmpty(page.Notice))
            {
                float h = Height(page.Notice, F.BodyBold, TextPx * s, colW - 40 * s) + 16 * s;
                var nr = new Rect(L, y, colW, h);
                Fill(nr, Hex("#e9b52f", 0.1f), 6 * s);
                Stroke(nr, Hex("#e9b52f", 0.5f), 1, 6 * s);
                Fill(new Rect(nr.x, nr.y, 4 * s, nr.height), Amber, 2 * s);
                Text(new Rect(L + 16 * s, y + 8 * s, colW - 32 * s, h - 16 * s), page.Notice, F.BodyBold, TextPx * s, Amber, TextAnchor.UpperLeft, true);
                y += h + 10 * s;
            }

            // the action bar
            float barH = 72 * s, barY = H - barH;
            Fill(new Rect(0, barY, W, barH), Hex("#070a12", 0.96f));
            Fill(new Rect(0, barY, W, 1), LineC);
            float bx = L;
            foreach (var a in page.Actions)
            {
                float px = (a.Primary ? 20 : 15) * s;
                float bw = Mathf.Max(150 * s, Width(a.Label, F.DisplayBold, px) + 36 * s);
                var r = new Rect(bx, barY + 14 * s, bw, barH - 28 * s);
                if (Button(r, a.Label, s, a.Primary ? B.Primary : B.Normal, a.Pressable, null, null, px)) flow.Click(a.Id);
                if (flow.PadActive && a.Id == flow.Focus.Id) Ring(r, s);
                bx += bw + 10 * s;
                if (!a.Pressable && !string.IsNullOrEmpty(a.Note))
                {
                    var nw = Mathf.Min(420 * s, L + colW - bx);
                    Text(new Rect(bx, barY + 10 * s, nw, barH - 20 * s), a.Note, F.Body, SmallPx * s, Amber, TextAnchor.MiddleLeft, true);
                    bx += nw;
                }
            }
            string keys = flow.PadActive ? $"{PadGlyphs.Of(flow.PadStyle, PadButton.Confirm)} press · {PadGlyphs.Of(flow.PadStyle, PadButton.Back)} back · d-pad move" : "Arrows move · Enter press · Esc back";
            Text(new Rect(bx, barY, Mathf.Max(0, L + colW - bx), barH), keys, F.Mono, 11 * s, Muted, TextAnchor.MiddleRight);

            // sections
            bool two = colW >= 900 * s;
            float colGap = 20 * s, cw = two ? (colW - colGap) / 2 : colW;
            var view = new Rect(0, y, W, barY - y - 6 * s);
            focusSeen = false;
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, W - 20 * s, Mathf.Max(view.height, PageHeight(page, cw, two, s))), GUIStyle.none, GUIStyle.none);
            float[] cy = { 0, 0 };
            foreach (var sec in page.Sections)
            {
                int col = two ? sec.Column : 0;
                float x = L + col * (cw + colGap);
                cy[col] += DrawSection(sec, x, cy[col], cw, s) + 18 * s;
                if (!two) cy[1] = cy[0];
            }
            GUI.EndScrollView();
            // a thin scroll hint on the right when the page is longer than the screen
            float full = PageHeight(page, cw, two, s);
            if (full > view.height + 1)
            {
                float k = view.height / full, ty = view.y + scroll.y / full * view.height;
                Fill(new Rect(L + colW + 10 * s, ty, 4 * s, view.height * k), A(Muted, 0.4f), 2 * s);
            }
            if (e.type == EventType.ScrollWheel && view.Contains(e.mousePosition))
            {
                scroll.y = Mathf.Clamp(scroll.y + e.delta.y * 30 * s, 0, Mathf.Max(0, full - view.height));
                e.Use();
            }
            // keep the focused control on screen
            if (flow.PadActive && focusSeen && e.type == EventType.Repaint)
            {
                if (focusRect.y < scroll.y) scroll.y = Mathf.Max(0, focusRect.y - 20 * s);
                else if (focusRect.yMax > scroll.y + view.height) scroll.y = focusRect.yMax - view.height + 20 * s;
            }
        }

        static void Ring(Rect r, float s) => Stroke(new Rect(r.x - 3 * s, r.y - 3 * s, r.width + 6 * s, r.height + 6 * s), Amber, 3 * s, 7 * s);

        float PageHeight(MenuPage p, float cw, bool two, float s)
        {
            float[] h = { 0, 0 };
            foreach (var sec in p.Sections) { int col = two ? sec.Column : 0; h[col] += SectionHeight(sec, cw, s) + 18 * s; }
            return Mathf.Max(h[0], h[1]) + 20 * s;
        }

        float ItemHeight(MenuItem i, float w, float s)
        {
            switch (i.Kind)
            {
                case MenuKind.Text: return Height(i.Label, F.Body, TextPx * s, w) + 4 * s;
                case MenuKind.Row: { var (lw, vw) = RowSplit(i, w, s); return Mathf.Max(Mathf.Max(Height(i.Label, F.Body, RowPx * s, lw), Height(i.Value ?? "", F.MonoMed, 14 * s, vw)), 20 * s) + 8 * s; }
                case MenuKind.Card:
                case MenuKind.Part:
                    return 32 * s + (string.IsNullOrEmpty(i.Note) ? 0 : Height(i.Note, F.Body, 12 * s, w - 40 * s - (i.AltId != null ? 52 * s : 0))) + 10 * s;
                case MenuKind.Chip:
                    return 36 * s;
                default:
                    return ButtonH(i, w, s) + (string.IsNullOrEmpty(i.Note) ? 0 : Height(i.Note, F.Body, 12 * s, w) + 4 * s) + 2 * s;
            }
        }

        float ButtonH(MenuItem i, float w, float s)
        {
            float vw = i.Value != null ? Width(i.Value, F.MonoMed, 13 * s) + 16 * s : 0;
            return Mathf.Max(40 * s, Height(i.Label, F.BodyBold, BtnPx * s, w - 28 * s - vw) + 18 * s);
        }

        float SectionHeight(MenuSection sec, float w, float s)
        {
            float iw = w - 32 * s, h = 16 * s + 30 * s;
            if (!string.IsNullOrEmpty(sec.Note)) h += Height(sec.Note, F.Body, SmallPx * s, iw) + 8 * s;
            float chipX = 0; bool chipRow = false;
            foreach (var i in sec.Items)
            {
                if (i.Kind == MenuKind.Chip)
                {
                    float cw = ChipW(i, s);
                    if (!chipRow || chipX + cw > iw) { h += 36 * s + 6 * s; chipX = 0; chipRow = true; }
                    chipX += cw + 8 * s;
                    continue;
                }
                chipRow = false;
                h += ItemHeight(i, iw, s) + 6 * s;
            }
            return h + 10 * s;
        }

        float DrawSection(MenuSection sec, float x, float y, float w, float s)
        {
            float h = SectionHeight(sec, w, s);
            var box = new Rect(x, y, w, h);
            PanelBox(box, s, sec.Border is Rgb b ? Kit.C(b) : (Color?)null);
            float ix = x + 16 * s, iw = w - 32 * s, iy = y + 14 * s;
            Text(new Rect(ix, iy, iw, 26 * s), sec.Title, F.Display, H3Px * s, Ink); iy += 30 * s;
            if (!string.IsNullOrEmpty(sec.Note)) { float nh = Height(sec.Note, F.Body, SmallPx * s, iw); Text(new Rect(ix, iy, iw, nh), sec.Note, F.Body, SmallPx * s, Muted, TextAnchor.UpperLeft, true); iy += nh + 8 * s; }
            // chips sit in a row; everything else stacks
            float chipX = ix, chipY = -1;
            foreach (var i in sec.Items)
            {
                float ih = ItemHeight(i, iw, s);
                if (i.Kind == MenuKind.Chip)
                {
                    float cw = ChipW(i, s);
                    if (chipY < 0 || chipX + cw > ix + iw) { if (chipY >= 0) iy += 36 * s + 6 * s; chipX = ix; chipY = iy; }
                    DrawChip(i, new Rect(chipX, chipY, cw, 32 * s), s);
                    chipX += cw + 8 * s;
                    continue;
                }
                if (chipY >= 0) { iy += 36 * s + 6 * s; chipY = -1; }
                DrawItem(i, new Rect(ix, iy, iw, ih), s);
                iy += ih + 6 * s;
            }
            return h;
        }

        /// <summary>A row's label and value widths: the value gets what it needs (up to 60%), the label the rest.</summary>
        static (float label, float value) RowSplit(MenuItem i, float w, float s)
        {
            float vw = Mathf.Min(Width(i.Value ?? "", F.MonoMed, 14 * s) + 2 * s, w * 0.6f);
            return (w - vw - 12 * s, vw);
        }

        static float ChipW(MenuItem i, float s) => Width(i.Label, F.DisplayBold, 13 * s) + 28 * s;

        void DrawChip(MenuItem i, Rect r, float s)
        {
            Color? c = i.Color is Rgb rgb ? Kit.C(rgb) : (Color?)null;
            if (Button(r, i.Label, s, i.On ? B.ChipOn : B.Chip, i.Pressable, null, i.On ? c : null, 13 * s)) flow.Click(i.Id);
            Focus(i, r, s);
        }

        void DrawItem(MenuItem i, Rect r, float s)
        {
            Color? c = i.Color is Rgb rgb ? Kit.C(rgb) : (Color?)null;
            switch (i.Kind)
            {
                case MenuKind.Text:
                    Text(r, i.Label, F.Body, TextPx * s, c ?? Ink, TextAnchor.UpperLeft, true);
                    return;
                case MenuKind.Row:
                {
                    var (lw, vw) = RowSplit(i, r.width, s);
                    Text(new Rect(r.x, r.y + 2 * s, lw, r.height - 8 * s), i.Label, F.Body, RowPx * s, c ?? Ink, TextAnchor.UpperLeft, true);
                    Text(new Rect(r.xMax - vw, r.y + 2 * s, vw, r.height - 8 * s), i.Value ?? "", F.MonoMed, 14 * s, c ?? Ink, TextAnchor.UpperRight, true);
                    Fill(new Rect(r.x, r.yMax - 1, r.width, 1), new Color(1, 1, 1, 0.06f));
                    return;
                }
                case MenuKind.Card:
                case MenuKind.Part:
                {
                    // the slice's row buttons (rivals, cards, parts): dark, a colour edge on the left, name, value, note
                    bool alt = i.AltId != null;
                    var main = new Rect(r.x, r.y, r.width - (alt ? 52 * s : 0), r.height);
                    bool hover = i.Pressable && Hover(main);
                    Fill(main, i.On ? Hex("#2fb36a", 0.14f) : hover ? Hex("#202c4d") : Panel3, 4 * s);
                    Stroke(main, i.On ? Green : hover ? A(Accent, 0.6f) : LineC, 1, 4 * s);
                    Fill(new Rect(main.x + 8 * s, main.y + 8 * s, 4 * s, main.height - 16 * s), c ?? (i.Kind == MenuKind.Part ? Amber : Muted), 1 * s);
                    bool dim = i.Id != null && !i.Enabled;
                    string name = (i.Id != null && i.Kind == MenuKind.Card && alt ? "+ " : "") + i.Label;
                    float vw = Width(i.Value ?? "", F.Mono, 12 * s);
                    Text(new Rect(main.x + 22 * s, main.y + 6 * s, main.width - 36 * s - vw, 22 * s), name, F.BodyBold, RowPx * s, dim ? Muted : Ink);
                    Text(new Rect(main.xMax - 10 * s - vw, main.y + 7 * s, vw, 20 * s), i.Value ?? "", F.Mono, 12 * s, Muted, TextAnchor.MiddleRight);
                    if (!string.IsNullOrEmpty(i.Note)) Text(new Rect(main.x + 22 * s, main.y + 30 * s, main.width - 32 * s, main.height - 34 * s), i.Note, F.Body, 12 * s, Muted, TextAnchor.UpperLeft, true);
                    var was = GUI.enabled; GUI.enabled = was && i.Pressable;
                    if (GUI.Button(main, GUIContent.none, GUIStyle.none) && i.Id != null) flow.Click(i.Id);
                    GUI.enabled = was;
                    if (alt && Button(new Rect(r.xMax - 46 * s, r.y, 46 * s, r.height), i.AltLabel ?? "−", s, B.Normal, i.AltEnabled, null, null, 22 * s)) flow.Click(i.AltId);
                    Focus(i, main, s);
                    return;
                }
                default:
                {
                    float bh = ButtonH(i, r.width, s);
                    var br = new Rect(r.x, r.y, r.width, bh);
                    bool hover = i.Pressable && Hover(br);
                    if (i.Primary)
                    {
                        if (Button(br, i.Label + (i.Value != null ? "  ·  " + i.Value : ""), s, B.Primary, i.Pressable, null, null, 18 * s)) flow.Click(i.Id);
                    }
                    else
                    {
                        // a list button: the slice's dark row with the label left and the value right
                        Color fill = i.On ? Hex("#2fb36a", 0.16f) : hover ? Hex("#202c4d") : Panel3;
                        if (!i.Pressable) fill = A(fill, 0.55f);
                        Fill(br, fill, 4 * s);
                        Stroke(br, i.On ? Green : hover ? A(Accent, 0.6f) : LineC, i.On ? 1.5f * s : 1, 4 * s);
                        float vw = i.Value != null ? Width(i.Value, F.MonoMed, 13 * s) + 16 * s : 0;
                        var ink = !i.Pressable && i.Id != null ? Muted : i.On ? Hex("#7ee2a8") : c ?? Ink;
                        float lx = br.x + 14 * s;
                        if (i.On) { Fill(new Rect(lx, br.center.y - 4 * s, 8 * s, 8 * s), Green, 4 * s); lx += 16 * s; }
                        Text(new Rect(lx, br.y, br.xMax - 14 * s - vw - lx, bh), i.Label, F.BodyBold, BtnPx * s, ink, TextAnchor.MiddleLeft, true);
                        if (i.Value != null) Text(new Rect(br.xMax - 10 * s - vw, br.y, vw, bh), i.Value, F.MonoMed, 13 * s, i.On ? Hex("#7ee2a8") : Muted, TextAnchor.MiddleRight);
                        var was = GUI.enabled; GUI.enabled = was && i.Pressable;
                        if (GUI.Button(br, GUIContent.none, GUIStyle.none)) flow.Click(i.Id);
                        GUI.enabled = was;
                    }
                    if (!string.IsNullOrEmpty(i.Note)) Text(new Rect(r.x + 2 * s, r.y + bh + 4 * s, r.width - 4 * s, r.height - bh), i.Note, F.Body, 12 * s, Muted, TextAnchor.UpperLeft, true);
                    Focus(i, br, s);
                    return;
                }
            }
        }

        void Focus(MenuItem i, Rect r, float s)
        {
            if (!flow.PadActive || i.Id == null || i.Id != flow.Focus.Id) return;
            Ring(r, s);
            focusRect = r; focusSeen = true;
        }

        void Keys(Event e)
        {
            PadButton? b = null;
            switch (e.keyCode)
            {
                case KeyCode.UpArrow: b = PadButton.Up; break;
                case KeyCode.DownArrow: b = PadButton.Down; break;
                case KeyCode.LeftArrow: b = PadButton.Left; break;
                case KeyCode.RightArrow: b = PadButton.Right; break;
                case KeyCode.Return: case KeyCode.KeypadEnter: b = PadButton.Confirm; break;
                case KeyCode.Escape: case KeyCode.Backspace: b = PadButton.Back; break;
            }
            if (b == null) return;
            // Enter with no focus yet presses the first control (the main action), as the controller's A does
            flow.OnPad(PadStyle.Keyboard, b.Value, true);
            e.Use();
        }
    }
}
