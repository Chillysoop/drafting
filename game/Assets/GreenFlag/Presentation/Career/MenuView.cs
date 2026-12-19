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

        /// <summary>The menus follow the race's TV broadcast switch (board Q189 art): glossy broadcast panels when it is on.</summary>
        UiTheme Theme => flow.Menu != null && flow.Menu.BroadcastOn ? UiTheme.Broadcast : UiTheme.Clean;
        static bool tvNow;
        /// <summary>Secondary text: the slice's grey in Clean, a pale blue that reads on the broadcast's blue glass.</summary>
        static Color Dim => tvNow ? Hex("#b4c3e8") : Muted;
        /// <summary>A colour text is written in (a family's, a rival's): lifted toward white on the broadcast's blue so it reads.</summary>
        static Color Lift(Color c) => tvNow ? Color.Lerp(c, Color.white, 0.45f) : c;
        UiTheme builtTheme = (UiTheme)(-1);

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
            // the flag motif: a strip of checks along the top of the action bar
            var checks = new VisualElement { name = "bar-checks", pickingMode = PickingMode.Ignore };
            checks.style.position = Position.Absolute;
            checks.style.left = 0; checks.style.right = 0; checks.style.top = -7; checks.style.height = 6;
            checks.style.backgroundImage = Kit.Tex(UiArt.Checker(3840, 12, 6, 0.85f));
            checks.style.opacity = 0.55f;
            bar.Add(checks);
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
            string sig = Signature(page) + "|" + Theme;
            if (Theme != builtTheme) Backdrop(Theme);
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

        /// <summary>The frame's backdrop and the action bar's fill for a look (board Q189 art: UiArt images).</summary>
        void Backdrop(UiTheme th)
        {
            builtTheme = th;
            tvNow = th == UiTheme.Broadcast;
            frame.style.backgroundImage = Kit.Tex(UiArt.Backdrop(th));
            glow.style.display = DisplayStyle.None;
            bar.style.backgroundImage = Kit.Tex(UiArt.Bar(th));
            bar.style.borderTopColor = tvNow ? Hex("#9cbcff", 0.6f) : LineC;
            keysLabel.style.color = Dim;
        }

        void Build(MenuPage page)
        {
            tvNow = Theme == UiTheme.Broadcast;
            byId.Clear();
            rings.Clear();
            ringOn = null;
            header.Clear();
            content.Clear();
            barRow.Clear();

            // header: eyebrow, title (the title page's last word in green), bank, sub line and notice
            bool titlePage = page.Screen == CareerScreen.Title;
            if (!string.IsNullOrEmpty(page.Eyebrow)) header.Add(PlateLabel(page.Eyebrow, 12, null));
            float tpx = titlePage ? 76 : 34;
            var trow = new VisualElement();
            trow.style.flexDirection = FlexDirection.Row;
            trow.style.alignItems = Align.Center;
            trow.style.marginTop = 2;
            trow.style.height = titlePage ? 82 : 48;
            var tc = page.TitleColor is Rgb tcol ? Kit.C(tcol) : Ink;
            string title = page.Title ?? "";
            if (titlePage)
            {
                // the game's flag mark beside the name
                var mark = new VisualElement { pickingMode = PickingMode.Ignore };
                var mt = UiArt.FlagMark(76);
                mark.style.width = mt.W / UiArt.D; mark.style.height = mt.H / UiArt.D;
                mark.style.backgroundImage = Kit.Tex(mt);
                mark.style.marginRight = 14; mark.style.flexShrink = 0;
                trow.Add(mark);
            }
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
                // the bank on a scoreboard: amber figures behind LCD glass
                var bank = new VisualElement { pickingMode = PickingMode.Ignore };
                bank.style.paddingLeft = 14; bank.style.paddingRight = 14; bank.style.height = 40; bank.style.justifyContent = Justify.Center;
                Backing(bank, UiArt.Lcd(Theme), UiArt.LcdMargin);
                bank.Add(Text(page.Money, F.Display, 28, Amber));
                trow.Add(bank);
            }
            header.Add(trow);
            if (!string.IsNullOrEmpty(page.Sub))
            {
                var sub = Text(page.Sub, F.Body, titlePage ? 15 : 13, Dim, wrap: true);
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
            // board Q189 art: a UiArt panel (cut corners, glossy blue glass on the broadcast), the title on a slanted plate
            // across its top edge as on the HUD's dash modules
            var box = new VisualElement();
            Backing(box, UiArt.Panel(Theme, sec.Border, tall: true), UiArt.PanelMargin);
            box.style.paddingLeft = 16; box.style.paddingRight = 16; box.style.paddingTop = 24; box.style.paddingBottom = 10;
            box.style.marginBottom = 24; box.style.marginTop = 6;
            var h = PlateLabel(sec.Title, H3Px - 3, sec.Border);
            h.style.position = Position.Absolute;
            h.style.left = 12; h.style.top = -12;
            box.Add(h);
            if (!string.IsNullOrEmpty(sec.Note))
            {
                var n = Text(sec.Note, F.Body, SmallPx, Dim, wrap: true);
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
                    return Text(i.Label, F.Body, TextPx, c.HasValue ? Lift(c.Value) : Ink, wrap: true);
                case MenuKind.Row:
                {
                    var row = new VisualElement();
                    row.style.flexDirection = FlexDirection.Row;
                    row.style.alignItems = Align.FlexStart;
                    row.style.minHeight = 28;
                    row.style.paddingTop = 2; row.style.paddingBottom = 6;
                    row.style.borderBottomWidth = 1; row.style.borderBottomColor = new Color(1, 1, 1, 0.06f);
                    var l = Text(i.Label, F.Body, RowPx, c.HasValue ? Lift(c.Value) : Ink, wrap: true);
                    l.style.flexGrow = 1; l.style.flexShrink = 1; l.style.marginRight = 12;
                    var v = Text(i.Value ?? "", F.MonoMed, 14, c.HasValue ? Lift(c.Value) : Ink, wrap: true);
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
            main.style.flexGrow = 1; main.style.flexBasis = 0;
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
            var name = Text((i.Id != null && i.Kind == MenuKind.Card && alt ? "+ " : "") + i.Label, F.BodyBold, RowPx, dim ? Dim : Ink, 22);
            name.style.flexGrow = 1; name.style.flexShrink = 1;
            top.Add(name);
            if (!string.IsNullOrEmpty(i.Value)) { var v = Text(i.Value, F.Mono, 12, Dim); v.style.marginLeft = 8; top.Add(v); }
            body.Add(top);
            if (!string.IsNullOrEmpty(i.Note)) { var n = Text(i.Note, F.Body, 12, Dim, wrap: true); n.style.marginTop = 2; body.Add(n); }
            main.Add(body);
            var kind = i.On ? UiButton.ChipOn : UiButton.Dash;
            Rgb? tint = i.On ? new Rgb(Green.r, Green.g, Green.b) : (Rgb?)null;
            var art = Backing(main, UiArt.Button(Theme, kind, tint, false, 4), UiArt.ButtonMargin);
            if (i.Pressable) Hover(main, on => Skin9(art, UiArt.Button(Theme, kind, tint, on && !i.On, 4)));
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
                var kind = i.On ? UiButton.ChipOn : UiButton.Normal;
                Rgb? tint = i.On ? new Rgb(Green.r, Green.g, Green.b) : (Rgb?)null;
                var art = Backing(b, UiArt.Button(Theme, kind, tint, false, 4), UiArt.ButtonMargin);
                if (!i.Pressable) art.style.opacity = 0.55f;
                if (i.Pressable) Hover(b, on => Skin9(art, UiArt.Button(Theme, kind, tint, on && !i.On, 4)));
                if (i.On)
                {
                    var dot = new VisualElement();
                    dot.style.width = 8; dot.style.height = 8; dot.style.marginRight = 8;
                    dot.style.backgroundColor = Green;
                    Round(dot, 4);
                    b.Add(dot);
                }
                var ink = !i.Pressable && i.Id != null ? Dim : i.On ? Hex("#7ee2a8") : c.HasValue ? Lift(c.Value) : Ink;
                var l = Text(i.Label, F.BodyBold, BtnPx, ink, wrap: true);
                l.style.flexGrow = 1; l.style.flexShrink = 1;
                b.Add(l);
                if (i.Value != null) { var v = Text(i.Value, F.MonoMed, 13, i.On ? Hex("#7ee2a8") : Dim); v.style.marginLeft = 8; b.Add(v); }
                Press(b, i.Pressable ? i.Id : null);
            }
            wrapEl.Add(b);
            AddRing(i.Id, b, 7);
            if (!string.IsNullOrEmpty(i.Note))
            {
                var n = Text(i.Note, F.Body, 12, Dim, wrap: true);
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
            Color ink;
            switch (kind)
            {
                case B.Primary: ink = GreenInk; break;
                case B.On: ink = Bg; break;
                case B.ChipOn: ink = tint.HasValue ? Ink : Bg; break;
                case B.Ghost: ink = Dim; break;
                case B.Chip: ink = tvNow ? Hex("#dce6ff") : Ink; break;
                default: ink = Ink; break;
            }
            if (!enabled) ink = A(ink, 0.45f);
            var b = new VisualElement();
            b.style.justifyContent = Justify.Center;
            b.style.alignItems = Align.Center;
            // board Q189 art: a UiArt key face (cut corners, glossy on the broadcast); hover swaps in the lit face
            var uk = (UiButton)(int)kind;
            Rgb? t = tint.HasValue ? new Rgb(tint.Value.r, tint.Value.g, tint.Value.b) : (Rgb?)null;
            int cut = kind == B.Chip || kind == B.ChipOn ? 4 : 5;
            var art = Backing(b, UiArt.Button(Theme, uk, t, false, cut), UiArt.ButtonMargin);
            if (!enabled) art.style.opacity = 0.5f;
            var l = Text(label, F.DisplayBold, px, ink);
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            b.Add(l);
            if (enabled) Hover(b, on => Skin9(art, UiArt.Button(Theme, uk, t, on, cut)));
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

        /// <summary>
        /// Puts a UiArt 9-slice behind an element (board Q189 art): an absolutely placed child at the back, grown by the image's
        /// margin (its shadow or glow) on every side, so the element's own box is what the art frames. Returns the child.
        /// </summary>
        static VisualElement Backing(VisualElement e, Slice9 s9, float margin)
        {
            var art = new VisualElement { name = "art", pickingMode = PickingMode.Ignore };
            art.style.position = Position.Absolute;
            art.style.left = -margin; art.style.right = -margin; art.style.top = -margin; art.style.bottom = -margin;
            Skin9(art, s9);
            e.Insert(0, art);
            return art;
        }

        /// <summary>Sets an element's background to a 9-slice image (texels; drawn at 1/Density on Unity 6).</summary>
        static void Skin9(VisualElement e, Slice9 s9)
        {
            var st = e.style;
            st.backgroundImage = Kit.Tex(s9.Tex);
            st.unitySliceLeft = s9.L; st.unitySliceTop = s9.T; st.unitySliceRight = s9.R; st.unitySliceBottom = s9.B;
#if UNITY_6000_0_OR_NEWER
            st.unitySliceScale = 1f / s9.Density;
#endif
        }

        /// <summary>A slanted plate with a label on it (eyebrows, section titles): red with white text on the broadcast, the
        /// slice's yellow with dark text in Clean, or the given colour.</summary>
        VisualElement PlateLabel(string text, float px, Rgb? fill)
        {
            var p = new VisualElement { pickingMode = PickingMode.Ignore };
            p.style.alignSelf = Align.FlexStart;
            p.style.flexDirection = FlexDirection.Row;
            p.style.height = px + 10;
            p.style.paddingLeft = 10 + px * 0.2f; p.style.paddingRight = 12 + px * 0.2f;
            p.style.justifyContent = Justify.Center;
            p.style.marginBottom = 4;
            Backing(p, UiArt.Plate(Theme, fill, Mathf.RoundToInt(px + 10)), UiArt.PlateMargin);
            Color ink;
            if (fill is Rgb f) ink = 0.299f * f.R + 0.587f * f.G + 0.114f * f.B > 0.55f ? PlateInk : Color.white;
            else ink = tvNow ? Color.white : PlateInk;
            var l = Text(text, F.Display, px, ink);
            l.style.unityTextAlign = TextAnchor.MiddleLeft;
            p.Add(l);
            return p;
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
