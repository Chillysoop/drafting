using System.Collections.Generic;
using System.Text;
using GreenFlag.View;
using UnityEngine;
using UnityEngine.UIElements;
using static GreenFlag.Presentation.Skin;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// The career menus as UI Toolkit elements (board Q174; MenuHud drew them with OnGUI before). Every CareerMenu page (title,
    /// garage, deck builder, rewards, Crew HQ, driver sheet, events, season end, weekend...) is built into a tree of
    /// VisualElements and Labels in the browser slice's look: a centred column on the dark background, the mono eyebrow, the
    /// big condensed title with your bank on the right, sections as rounded panels in two columns on a wide screen (one on a
    /// narrow or Switch-sized one), list rows as the slice's dark row buttons, chips that wrap, and the action bar along the
    /// bottom with the green primary button.
    /// <para>The page is laid out by UI Toolkit's flex layout at 1080 lines and the whole frame is scaled to the screen height
    /// (0.6x to 2x, as before), so text wraps where the engine says it does and stays sharp at any size. The tree is rebuilt
    /// only when the page's content changes (a press, a toast); hover, the controller focus ring and the scroll position are
    /// changed in place. Mouse, keys (arrows, Enter, Esc) and the controller (through CareerFlow) all work.</para>
    /// </summary>
    public sealed class MenuView
    {
        readonly CareerFlow flow;
        public readonly VisualElement Root;
        readonly VisualElement frame, glow, column, header, viewport, content, bar, barRow, hint;
        readonly Label keysLabel;
        readonly Dictionary<string, VisualElement> byId = new Dictionary<string, VisualElement>();
        readonly Dictionary<string, VisualElement> rings = new Dictionary<string, VisualElement>();
        string signature;
        CareerScreen? lastScreen;
        float scrollY, lastW, lastH;
        string ringOn;
        bool ringFollow;

        // sizes at 1080 lines (the frame is scaled to the screen)
        const float TextPx = 15, SmallPx = 13, RowPx = 15, BtnPx = 15, H3Px = 19, BarH = 72;

        public MenuView(CareerFlow flow, VisualElement parent)
        {
            this.flow = flow;
            Root = new VisualElement { name = "menus", focusable = true };
            UiRoot.Fill(Root);
            Root.pickingMode = PickingMode.Position;
            parent.Add(Root);

            frame = new VisualElement { name = "menu-frame" };
            frame.style.position = Position.Absolute;
            frame.style.left = 0; frame.style.top = 0;
            frame.style.transformOrigin = new TransformOrigin(0, 0, 0);
            frame.style.backgroundColor = Bg;
            frame.style.flexDirection = FlexDirection.Column;
            frame.style.alignItems = Align.Center;
            Root.Add(frame);

            // a faint green glow at the top, as the slice's body background
            glow = new GradientBox(Hex("#2fb36a", 0.05f), new Color(0, 0, 0, 0));
            glow.style.position = Position.Absolute;
            glow.style.left = 0; glow.style.right = 0; glow.style.top = 0; glow.style.height = 260;
            frame.Add(glow);

            column = new VisualElement { name = "menu-column" };
            column.style.flexGrow = 1;
            column.style.flexDirection = FlexDirection.Column;
            column.style.paddingTop = 26;
            column.style.paddingBottom = BarH + 6;
            frame.Add(column);

            header = new VisualElement { name = "menu-header" };
            header.style.flexShrink = 0;
            column.Add(header);

            viewport = new VisualElement { name = "menu-viewport" };
            viewport.style.flexGrow = 1;
            viewport.style.flexShrink = 1;
            viewport.style.overflow = Overflow.Hidden;
            column.Add(viewport);
            content = new VisualElement { name = "menu-content" };
            content.style.position = Position.Absolute;
            content.style.left = 0; content.style.right = 0; content.style.top = 0;
            content.style.paddingBottom = 20;
            viewport.Add(content);
            // a thin scroll hint just right of the column when the page is longer than the screen
            hint = new VisualElement { name = "scroll-hint", pickingMode = PickingMode.Ignore };
            hint.style.position = Position.Absolute;
            hint.style.right = -14; hint.style.width = 4;
            hint.style.backgroundColor = A(Muted, 0.4f);
            Round(hint, 2);
            column.Add(hint);

            bar = new VisualElement { name = "action-bar" };
            bar.style.position = Position.Absolute;
            bar.style.left = 0; bar.style.right = 0; bar.style.bottom = 0; bar.style.height = BarH;
            bar.style.backgroundColor = Hex("#070a12", 0.96f);
            bar.style.borderTopWidth = 1; bar.style.borderTopColor = LineC;
            bar.style.alignItems = Align.Center;
            bar.style.justifyContent = Justify.Center;
            frame.Add(bar);
            barRow = new VisualElement { name = "action-row" };
            barRow.style.flexDirection = FlexDirection.Row;
            barRow.style.alignItems = Align.Center;
            barRow.style.height = BarH;
            bar.Add(barRow);
            keysLabel = Text("", F.Mono, 11, Muted);
            keysLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            keysLabel.style.flexGrow = 1;

            Root.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Root.RegisterCallback<NavigationMoveEvent>(e => e.StopPropagation(), TrickleDown.TrickleDown);
            Root.RegisterCallback<NavigationSubmitEvent>(e => e.StopPropagation(), TrickleDown.TrickleDown);
            Root.RegisterCallback<NavigationCancelEvent>(e => e.StopPropagation(), TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerMoveEvent>(e => { if (e.deltaPosition.sqrMagnitude > 4) flow.PadActive = false; }, TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerDownEvent>(e => { flow.PadActive = false; Root.Focus(); }, TrickleDown.TrickleDown);
            viewport.RegisterCallback<WheelEvent>(e => { Scroll(e.delta.y * 30); e.StopPropagation(); });
            Root.RegisterCallback<AttachToPanelEvent>(_ => Root.Focus());
        }

        public bool Visible
        {
            get => Root.style.display != DisplayStyle.None;
            set
            {
                if (value == Visible) return;
                Root.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                if (value) { signature = null; Root.Focus(); }
            }
        }

        static float ScaleNow => Mathf.Clamp(Screen.height / 1080f, 0.6f, 2f);

        // ------------------------------------------------------------------ the frame

        /// <summary>Once a frame while the menus show: fits the frame to the screen, rebuilds the page if it changed, moves the
        /// focus ring and the scroll.</summary>
        public void Frame()
        {
            if (!Visible) return;
            if (Root.focusController != null && Root.focusController.focusedElement != Root) Root.Focus();
            float s = ScaleNow, W = Screen.width / s, H = Screen.height / s;
            if (W != lastW || H != lastH)
            {
                lastW = W; lastH = H;
                frame.style.width = W; frame.style.height = H;
                frame.style.scale = new Scale(new Vector3(s, s, 1));
                float colW = Mathf.Min(W - 48, 1080);
                column.style.width = colW;
                barRow.style.width = colW;
                signature = null;   // one or two columns may change
            }
            var page = flow.Menu.Page();
            if (flow.PadActive) flow.Focus.Current(page);
            string sig = Signature(page);
            if (sig != signature)
            {
                if (lastScreen != page.Screen) { scrollY = 0; lastScreen = page.Screen; }
                signature = sig;
                Build(page);
            }
            UpdateRing();
            UpdateScroll();
            keysLabel.text = flow.PadActive ? $"{PadGlyphs.Of(flow.PadStyle, PadButton.Confirm)} press · {PadGlyphs.Of(flow.PadStyle, PadButton.Back)} back · d-pad move" : "Arrows move · Enter press · Esc back";
        }

        void OnKey(KeyDownEvent e)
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
            e.StopPropagation();
            // Enter with no focus yet presses the first control (the main action), as the controller's A does
            flow.OnPad(PadStyle.Keyboard, b.Value, true);
        }

        void Scroll(float dy)
        {
            scrollY += dy;
            ringFollow = false;
            UpdateScroll();
        }

        void UpdateScroll()
        {
            float view = viewport.layout.height, full = content.layout.height;
            if (float.IsNaN(view) || float.IsNaN(full)) return;
            // keep the focused control on screen while the controller drives
            if (flow.PadActive && ringFollow && ringOn != null && byId.TryGetValue(ringOn, out var f) && f.panel != null && content.Contains(f))
            {
                var wb = f.worldBound;
                float top = content.WorldToLocal(new Vector2(wb.xMin, wb.yMin)).y;
                float bottom = content.WorldToLocal(new Vector2(wb.xMax, wb.yMax)).y;
                if (top < scrollY) scrollY = Mathf.Max(0, top - 20);
                else if (bottom > scrollY + view) scrollY = bottom - view + 20;
            }
            scrollY = Mathf.Clamp(scrollY, 0, Mathf.Max(0, full - view));
            content.style.top = -scrollY;
            bool longer = full > view + 1;
            hint.style.display = longer ? DisplayStyle.Flex : DisplayStyle.None;
            if (longer)
            {
                hint.style.top = viewport.layout.y + scrollY / full * view;
                hint.style.height = view * view / full;
            }
        }

        void UpdateRing()
        {
            string want = flow.PadActive ? flow.Focus.Id : null;
            if (want == ringOn) return;
            if (ringOn != null && rings.TryGetValue(ringOn, out var old)) old.style.display = DisplayStyle.None;
            ringOn = want;
            ringFollow = true;
            if (want != null && rings.TryGetValue(want, out var now)) now.style.display = DisplayStyle.Flex;
        }

        // ------------------------------------------------------------------ building a page

        void Build(MenuPage page)
        {
            byId.Clear();
            rings.Clear();
            ringOn = null;
            header.Clear();
            content.Clear();
            barRow.Clear();

            // header: eyebrow, title (the title page's last word in green), bank, sub line and notice
            header.Add(Text((page.Eyebrow ?? "").ToUpperInvariant(), F.Mono, 12, Muted, 18));
            bool titlePage = page.Screen == CareerScreen.Title;
            float tpx = titlePage ? 76 : 34;
            var trow = new VisualElement();
            trow.style.flexDirection = FlexDirection.Row;
            trow.style.alignItems = Align.Center;
            trow.style.marginTop = 2;
            trow.style.height = titlePage ? 82 : 44;
            var tc = page.TitleColor is Rgb tcol ? Kit.C(tcol) : Ink;
            string title = page.Title ?? "";
            if (titlePage && title.LastIndexOf(' ') > 0)
            {
                int k = title.LastIndexOf(' ');
                trow.Add(Text(title.Substring(0, k + 1).Replace(' ', '\u00a0'), F.Display, tpx, tc));
                trow.Add(Text(title.Substring(k + 1), F.Display, tpx, Green));
            }
            else
            {
                var t = Text(title, F.Display, tpx, tc);
                t.style.flexShrink = 1;
                trow.Add(t);
            }
            if (page.Money != null)
            {
                var gap = new VisualElement();
                gap.style.flexGrow = 1;
                trow.Add(gap);
                trow.Add(Text(page.Money, F.Display, 30, Amber));
            }
            header.Add(trow);
            if (!string.IsNullOrEmpty(page.Sub))
            {
                var sub = Text(page.Sub, F.Body, titlePage ? 15 : 13, Muted, wrap: true);
                if (titlePage) sub.style.maxWidth = 620;
                sub.style.marginBottom = 10;
                header.Add(sub);
            }
            if (!string.IsNullOrEmpty(page.Notice))
            {
                var nb = new VisualElement();
                nb.style.backgroundColor = Hex("#e9b52f", 0.1f);
                Border(nb, Hex("#e9b52f", 0.5f), 1);
                nb.style.borderLeftWidth = 4; nb.style.borderLeftColor = Amber;
                Round(nb, 6);
                nb.style.paddingLeft = 14; nb.style.paddingRight = 16; nb.style.paddingTop = 8; nb.style.paddingBottom = 8;
                nb.style.marginBottom = 10;
                nb.Add(Text(page.Notice, F.BodyBold, TextPx, Amber, wrap: true));
                header.Add(nb);
            }

            // the sections: two columns on a wide screen
            float colW = Mathf.Min(lastW - 48, 1080);
            bool two = colW >= 900;
            var cols = new VisualElement();
            cols.style.flexDirection = FlexDirection.Row;
            cols.style.alignItems = Align.FlexStart;
            content.Add(cols);
            var left = new VisualElement();
            left.style.flexGrow = 1; left.style.flexBasis = 0;
            cols.Add(left);
            VisualElement right = left;
            if (two)
            {
                right = new VisualElement();
                right.style.flexGrow = 1; right.style.flexBasis = 0; right.style.marginLeft = 20;
                cols.Add(right);
            }
            foreach (var sec in page.Sections) (two && sec.Column == 1 ? right : left).Add(Section(sec));

            // the action bar
            foreach (var a in page.Actions)
            {
                var b = BarButton(a);
                barRow.Add(b);
                if (!a.Pressable && !string.IsNullOrEmpty(a.Note))
                {
                    var n = Text(a.Note, F.Body, SmallPx, Amber, wrap: true);
                    n.style.maxWidth = 420;
                    n.style.marginLeft = 2;
                    n.style.marginRight = 10;
                    n.style.flexShrink = 1;
                    barRow.Add(n);
                }
            }
            barRow.Add(keysLabel);
        }

        VisualElement Section(MenuSection sec)
        {
            var box = new VisualElement();
            box.style.backgroundColor = Panel2;
            Border(box, sec.Border is Rgb b ? Kit.C(b) : LineC, 1);
            Round(box, 6);
            box.style.paddingLeft = 16; box.style.paddingRight = 16; box.style.paddingTop = 14; box.style.paddingBottom = 10;
            box.style.marginBottom = 18;
            var h = Text(sec.Title, F.Display, H3Px, Ink, 26);
            h.style.marginBottom = 4;
            box.Add(h);
            if (!string.IsNullOrEmpty(sec.Note))
            {
                var n = Text(sec.Note, F.Body, SmallPx, Muted, wrap: true);
                n.style.marginBottom = 8;
                box.Add(n);
            }
            VisualElement chips = null;
            foreach (var i in sec.Items)
            {
                if (i.Kind == MenuKind.Chip)
                {
                    if (chips == null)
                    {
                        chips = new VisualElement();
                        chips.style.flexDirection = FlexDirection.Row;
                        chips.style.flexWrap = Wrap.Wrap;
                        chips.style.marginBottom = 6;
                        box.Add(chips);
                    }
                    chips.Add(Chip(i));
                    continue;
                }
                chips = null;
                var e = Item(i);
                e.style.marginBottom = 6;
                box.Add(e);
            }
            return box;
        }

        VisualElement Item(MenuItem i)
        {
            Color? c = i.Color is Rgb rgb ? Kit.C(rgb) : (Color?)null;
            switch (i.Kind)
            {
                case MenuKind.Text:
                    return Text(i.Label, F.Body, TextPx, c ?? Ink, wrap: true);
                case MenuKind.Row:
                {
                    var row = new VisualElement();
                    row.style.flexDirection = FlexDirection.Row;
                    row.style.alignItems = Align.FlexStart;
                    row.style.minHeight = 28;
                    row.style.paddingTop = 2; row.style.paddingBottom = 6;
                    row.style.borderBottomWidth = 1; row.style.borderBottomColor = new Color(1, 1, 1, 0.06f);
                    var l = Text(i.Label, F.Body, RowPx, c ?? Ink, wrap: true);
                    l.style.flexGrow = 1; l.style.flexShrink = 1; l.style.marginRight = 12;
                    var v = Text(i.Value ?? "", F.MonoMed, 14, c ?? Ink, wrap: true);
                    v.style.maxWidth = Length.Percent(60);
                    v.style.unityTextAlign = TextAnchor.UpperRight;
                    v.style.flexShrink = 0;
                    row.Add(l); row.Add(v);
                    return row;
                }
                case MenuKind.Card:
                case MenuKind.Part:
                    return Tile(i, c);
                default:
                    return ListButton(i, c);
            }
        }

        /// <summary>The slice's row buttons (rivals, cards, parts): dark, a colour edge on the left, name, value, note; a card in
        /// the deck builder has its minus button on the right.</summary>
        VisualElement Tile(MenuItem i, Color? c)
        {
            var line = new VisualElement();
            line.style.flexDirection = FlexDirection.Row;
            var main = new VisualElement();
            main.style.flexGrow = 1;
            main.style.flexDirection = FlexDirection.Row;
            Round(main, 4);
            main.style.paddingTop = 6; main.style.paddingBottom = 8; main.style.paddingRight = 10; main.style.paddingLeft = 8;
            main.style.minHeight = 32;
            var stripe = new VisualElement();
            stripe.style.width = 4; stripe.style.marginTop = 2; stripe.style.marginBottom = 0; stripe.style.marginRight = 10;
            stripe.style.backgroundColor = c ?? (i.Kind == MenuKind.Part ? Amber : Muted);
            Round(stripe, 1);
            main.Add(stripe);
            var body = new VisualElement();
            body.style.flexGrow = 1; body.style.flexShrink = 1;
            var top = new VisualElement();
            top.style.flexDirection = FlexDirection.Row;
            top.style.alignItems = Align.Center;
            bool alt = i.AltId != null;
            bool dim = i.Id != null && !i.Enabled;
            var name = Text((i.Id != null && i.Kind == MenuKind.Card && alt ? "+ " : "") + i.Label, F.BodyBold, RowPx, dim ? Muted : Ink, 22);
            name.style.flexGrow = 1; name.style.flexShrink = 1;
            top.Add(name);
            if (!string.IsNullOrEmpty(i.Value)) { var v = Text(i.Value, F.Mono, 12, Muted); v.style.marginLeft = 8; top.Add(v); }
            body.Add(top);
            if (!string.IsNullOrEmpty(i.Note)) { var n = Text(i.Note, F.Body, 12, Muted, wrap: true); n.style.marginTop = 2; body.Add(n); }
            main.Add(body);
            Color fill = i.On ? Hex("#2fb36a", 0.14f) : Panel3, edge = i.On ? Green : LineC;
            Paint(main, fill, edge, 1);
            if (i.Pressable) Hover(main, on => Paint(main, on ? (i.On ? fill : Hex("#202c4d")) : fill, on ? (i.On ? edge : A(Accent, 0.6f)) : edge, 1));
            Press(main, i.Pressable ? i.Id : null);
            line.Add(main);
            AddRing(i.Id, main, 7);
            if (alt)
            {
                var minus = SmallButton(i.AltLabel ?? "−", i.AltEnabled ? i.AltId : null, 22, B.Normal);
                minus.style.width = 46; minus.style.marginLeft = 6;
                line.Add(minus);
            }
            return line;
        }

        /// <summary>A list button: the slice's dark row with the label left and the value right (or the green primary).</summary>
        VisualElement ListButton(MenuItem i, Color? c)
        {
            var wrapEl = new VisualElement();
            VisualElement b;
            if (i.Primary)
            {
                b = SmallButton(i.Label + (i.Value != null ? "  ·  " + i.Value : ""), i.Pressable ? i.Id : null, 18, B.Primary);
                b.style.minHeight = 40;
            }
            else
            {
                b = new VisualElement();
                b.style.flexDirection = FlexDirection.Row;
                b.style.alignItems = Align.Center;
                b.style.minHeight = 40;
                b.style.paddingLeft = 14; b.style.paddingRight = 10; b.style.paddingTop = 8; b.style.paddingBottom = 8;
                Round(b, 4);
                Color fill = i.On ? Hex("#2fb36a", 0.16f) : Panel3;
                if (!i.Pressable) fill = A(fill, 0.55f);
                Color edge = i.On ? Green : LineC;
                float ew = i.On ? 1.5f : 1;
                Paint(b, fill, edge, ew);
                if (i.Pressable) Hover(b, on => Paint(b, on ? (i.On ? fill : Hex("#202c4d")) : fill, on && !i.On ? A(Accent, 0.6f) : edge, ew));
                if (i.On)
                {
                    var dot = new VisualElement();
                    dot.style.width = 8; dot.style.height = 8; dot.style.marginRight = 8;
                    dot.style.backgroundColor = Green;
                    Round(dot, 4);
                    b.Add(dot);
                }
                var ink = !i.Pressable && i.Id != null ? Muted : i.On ? Hex("#7ee2a8") : c ?? Ink;
                var l = Text(i.Label, F.BodyBold, BtnPx, ink, wrap: true);
                l.style.flexGrow = 1; l.style.flexShrink = 1;
                b.Add(l);
                if (i.Value != null) { var v = Text(i.Value, F.MonoMed, 13, i.On ? Hex("#7ee2a8") : Muted); v.style.marginLeft = 8; b.Add(v); }
                Press(b, i.Pressable ? i.Id : null);
            }
            wrapEl.Add(b);
            AddRing(i.Id, b, 7);
            if (!string.IsNullOrEmpty(i.Note))
            {
                var n = Text(i.Note, F.Body, 12, Muted, wrap: true);
                n.style.marginTop = 4; n.style.marginLeft = 2; n.style.marginRight = 2;
                wrapEl.Add(n);
            }
            return wrapEl;
        }

        VisualElement Chip(MenuItem i)
        {
            Color? c = i.Color is Rgb rgb ? Kit.C(rgb) : (Color?)null;
            var b = SmallButton(i.Label, i.Pressable ? i.Id : null, 13, i.On ? B.ChipOn : B.Chip, i.On ? c : null);
            b.style.height = 32;
            b.style.marginRight = 8; b.style.marginBottom = 6;
            b.style.paddingLeft = 14; b.style.paddingRight = 14;
            AddRing(i.Id, b, 7);
            return b;
        }

        VisualElement BarButton(MenuItem a)
        {
            var b = SmallButton(a.Label, a.Pressable ? a.Id : null, a.Primary ? 20 : 15, a.Primary ? B.Primary : B.Normal);
            b.style.minWidth = 150;
            b.style.height = BarH - 28;
            b.style.paddingLeft = 18; b.style.paddingRight = 18;
            b.style.marginRight = 10;
            b.style.flexShrink = 0;
            AddRing(a.Id, b, 7);
            return b;
        }

        /// <summary>A button in one of Skin's kinds (as Skin.ButtonFace): fill, 1px edge, a condensed bold label in the middle.</summary>
        VisualElement SmallButton(string label, string id, float px, B kind, Color? tint = null)
        {
            bool enabled = id != null;
            Color bg, edge, ink;
            switch (kind)
            {
                case B.Primary: bg = Green; edge = Green; ink = GreenInk; break;
                case B.On: bg = Ink; edge = Ink; ink = Bg; break;
                case B.ChipOn: bg = tint.HasValue ? A(tint.Value, 0.3f) : Ink; edge = tint ?? Ink; ink = tint.HasValue ? Ink : Bg; break;
                case B.Ghost: bg = new Color(0, 0, 0, 0); edge = LineC; ink = Muted; break;
                case B.Danger: bg = A(Red, 0.18f); edge = Red; ink = Ink; break;
                default: bg = Panel3; edge = LineC; ink = Ink; break;
            }
            if (!enabled) { bg = A(bg, 0.45f); edge = A(edge, 0.5f); ink = A(ink, 0.45f); }
            var b = new VisualElement();
            b.style.justifyContent = Justify.Center;
            b.style.alignItems = Align.Center;
            Round(b, kind == B.Chip || kind == B.ChipOn ? 3 : 4);
            Paint(b, bg, edge, 1);
            var l = Text(label, F.DisplayBold, px, ink);
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            b.Add(l);
            if (enabled)
            {
                Color hbg = kind == B.Primary ? Hex("#3cc77a") : Color.Lerp(bg, Color.white, 0.07f), hedge = kind == B.Primary ? edge : Color.Lerp(edge, Accent, 0.5f);
                Hover(b, on => Paint(b, on ? hbg : bg, on ? hedge : edge, 1));
            }
            Press(b, id);
            return b;
        }

        // ------------------------------------------------------------------ small helpers

        void Press(VisualElement e, string id)
        {
            if (id == null) return;
            byId[id] = e;
            e.AddManipulator(new Clickable(() => flow.Click(id)));
        }

        /// <summary>The amber controller focus ring around a control, hidden until the focus lands on it.</summary>
        void AddRing(string id, VisualElement target, float radius)
        {
            if (id == null || rings.ContainsKey(id)) return;
            var ring = new VisualElement { pickingMode = PickingMode.Ignore };
            ring.style.position = Position.Absolute;
            ring.style.left = -4; ring.style.right = -4; ring.style.top = -4; ring.style.bottom = -4;
            Border(ring, Amber, 3);
            Round(ring, radius);
            ring.style.display = DisplayStyle.None;
            target.Add(ring);
            rings[id] = ring;
            byId[id] = target;
        }

        static void Hover(VisualElement e, System.Action<bool> on)
        {
            e.RegisterCallback<PointerEnterEvent>(_ => on(true));
            e.RegisterCallback<PointerLeaveEvent>(_ => on(false));
        }

        static void Paint(VisualElement e, Color fill, Color edge, float width)
        {
            e.style.backgroundColor = fill;
            Border(e, edge, width);
        }

        static void Border(VisualElement e, Color c, float w)
        {
            var s = e.style;
            s.borderLeftWidth = s.borderRightWidth = s.borderTopWidth = s.borderBottomWidth = w;
            s.borderLeftColor = s.borderRightColor = s.borderTopColor = s.borderBottomColor = c;
        }

        static void Round(VisualElement e, float r)
        {
            var s = e.style;
            s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = r;
        }

        /// <summary>A label in one of the slice's faces (display faces upper case), wrapping or on one line.</summary>
        static Label Text(string text, F f, float px, Color c, float height = 0, bool wrap = false)
        {
            var l = new Label(Up(text ?? "", f)) { pickingMode = PickingMode.Ignore, enableRichText = false };
            var s = l.style;
            s.unityFontDefinition = UiRoot.FontDef(f);
            s.fontSize = px;
            s.color = c;
            s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = 0;
            s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 0;
            s.whiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap;
            s.unityTextAlign = TextAnchor.MiddleLeft;
            if (wrap) s.unityTextAlign = TextAnchor.UpperLeft;
            if (height > 0) s.height = height;
            return l;
        }

        /// <summary>Everything that decides how the page looks, so the tree is only rebuilt when the page really changed.</summary>
        static readonly StringBuilder sb = new StringBuilder(4096);

        static string Signature(MenuPage p)
        {
            sb.Clear();
            sb.Append((int)p.Screen).Append('|').Append(p.Eyebrow).Append('|').Append(p.Title).Append('|').Append(p.Sub).Append('|')
              .Append(p.Money).Append('|').Append(p.Notice).Append('|').Append(p.TitleColor?.ToString());
            foreach (var s in p.Sections)
            {
                sb.Append("\n§").Append(s.Title).Append('|').Append(s.Note).Append('|').Append(s.Column).Append('|').Append(s.Border?.ToString());
                foreach (var i in s.Items) Add(i);
            }
            sb.Append("\n¶");
            foreach (var a in p.Actions) Add(a);
            return sb.ToString();

            void Add(MenuItem i) => sb.Append('\n').Append((int)i.Kind).Append('|').Append(i.Id).Append('|').Append(i.Label).Append('|').Append(i.Value)
                .Append('|').Append(i.Note).Append('|').Append(i.Enabled).Append(i.On).Append(i.Primary).Append('|').Append(i.AltId).Append('|')
                .Append(i.AltLabel).Append(i.AltEnabled).Append('|').Append(i.Color?.ToString());
        }
    }

    /// <summary>A box filled with a vertical gradient (top colour to bottom colour), drawn as a mesh.</summary>
    public sealed class GradientBox : VisualElement
    {
        readonly Color top, bottom;

        public GradientBox(Color top, Color bottom)
        {
            this.top = top; this.bottom = bottom;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            var m = mgc.Allocate(4, 6);
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMin, Vertex.nearZ), tint = top });
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMin, Vertex.nearZ), tint = top });
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMax, Vertex.nearZ), tint = bottom });
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMax, Vertex.nearZ), tint = bottom });
            m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2);
            m.SetNextIndex(0); m.SetNextIndex(2); m.SetNextIndex(3);
        }
    }
}
