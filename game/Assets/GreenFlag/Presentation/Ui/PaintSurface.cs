using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// A full-screen UI Toolkit element that the race HUD, qualifying and the coach's tips paint on once a frame (board Q174).
    /// Those screens are layout-driven: where every card, chip and module sits comes from the engine-free HudLayout and
    /// QualiPanel, which are tested and shared with the harness, so they keep drawing "fill this box, write this text here"
    /// through Skin, and Skin now lands here instead of in OnGUI:
    /// <list type="bullet">
    /// <item>shapes (rounded boxes, gradients, outlines, arcs, the pixel icons, textures) become one mesh per layer, built with
    /// UI Toolkit's MeshGenerationContext (generateVisualContent) and anti-aliased by the panel;</item>
    /// <item>text becomes pooled UI Toolkit Labels at absolute positions, so it renders with TextCore (sharp at any size);</item>
    /// <item>a new layer starts when a shape would cover text already drawn, so a box drawn over a card's words still covers
    /// them, as the old draw order did.</item>
    /// </list>
    /// It also collects the panel's pointer, wheel and key events into a queue (UiEvent) that the owner hands to its screens
    /// before painting, and gives presses on Skin's buttons to those buttons (Dispatch).
    /// Begin() makes it Skin's target until End(). Nothing here allocates per frame once the pools have grown.
    /// </summary>
    public sealed class PaintSurface
    {
        /// <summary>Where Skin paints between Begin() and End().</summary>
        public static PaintSurface Current;

        public readonly VisualElement Root;
        readonly bool input;
        readonly List<Layer> layers = new List<Layer>();
        int used;
        Layer cur;

        // ------------------------------------------------------------------ input

        readonly List<UiEvent> queue = new List<UiEvent>(), pool = new List<UiEvent>();
        readonly List<(Vector2 down, Vector2 up)> clicks = new List<(Vector2, Vector2)>();
        List<Rect> buttons = new List<Rect>(), lastButtons = new List<Rect>();
        bool pressed;
        Vector2 pressAt;

        /// <summary>The pointer in screen pixels from the top left (where it was last seen over the panel).</summary>
        public Vector2 Mouse { get; private set; } = new Vector2(-1, -1);

        public PaintSurface(VisualElement parent, bool takesInput)
        {
            input = takesInput;
            Root = new VisualElement { name = "paint-surface" };
            UiRoot.Fill(Root);
            Root.pickingMode = takesInput ? PickingMode.Position : PickingMode.Ignore;
            parent.Add(Root);
            if (!takesInput) return;
            Root.focusable = true;
            Root.RegisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            Root.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
            Root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            Root.RegisterCallback<KeyUpEvent>(OnKeyUp, TrickleDown.TrickleDown);
            // Tab, arrows, Enter and Esc are the game's keys here, not UI Toolkit's focus navigation
            Root.RegisterCallback<NavigationMoveEvent>(StopNav, TrickleDown.TrickleDown);
            Root.RegisterCallback<NavigationSubmitEvent>(StopNav, TrickleDown.TrickleDown);
            Root.RegisterCallback<NavigationCancelEvent>(StopNav, TrickleDown.TrickleDown);
            Root.RegisterCallback<AttachToPanelEvent>(_ => Root.Focus());
        }

        /// <summary>Shows or hides the whole surface (a hidden one takes no input).</summary>
        public bool Visible
        {
            get => Root.style.display != DisplayStyle.None;
            set { Root.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; if (value && input) Root.Focus(); }
        }

        static void StopNav(EventBase e) => e.StopPropagation();

        UiEvent Next(UiEventType t)
        {
            UiEvent e;
            if (pool.Count > 0) { e = pool[pool.Count - 1]; pool.RemoveAt(pool.Count - 1); }
            else e = new UiEvent();
            e.type = t; e.button = 0; e.mousePosition = Mouse; e.keyCode = KeyCode.None; e.shift = false; e.delta = Vector2.zero; e.used = false;
            queue.Add(e);
            return e;
        }

        void OnDown(PointerDownEvent evt)
        {
            Root.Focus();
            Mouse = new Vector2(evt.position.x, evt.position.y);
            var e = Next(UiEventType.MouseDown);
            e.button = evt.button; e.shift = evt.shiftKey;
            if (evt.button == 0) Root.CapturePointer(evt.pointerId);
        }

        void OnMove(PointerMoveEvent evt)
        {
            Mouse = new Vector2(evt.position.x, evt.position.y);
            var e = Next((evt.pressedButtons & 1) != 0 ? UiEventType.MouseDrag : UiEventType.MouseMove);
            e.shift = evt.shiftKey;
        }

        void OnUp(PointerUpEvent evt)
        {
            Mouse = new Vector2(evt.position.x, evt.position.y);
            var e = Next(UiEventType.MouseUp);
            e.button = evt.button; e.shift = evt.shiftKey;
            if (Root.HasPointerCapture(evt.pointerId)) Root.ReleasePointer(evt.pointerId);
        }

        void OnWheel(WheelEvent evt)
        {
            var e = Next(UiEventType.ScrollWheel);
            e.delta = new Vector2(evt.delta.x, evt.delta.y);
        }

        void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.None) return;   // the character half of a key press
            var e = Next(UiEventType.KeyDown);
            e.keyCode = evt.keyCode; e.shift = evt.shiftKey;
            evt.StopPropagation();
        }

        void OnKeyUp(KeyUpEvent evt)
        {
            if (evt.keyCode == KeyCode.None) return;
            var e = Next(UiEventType.KeyUp);
            e.keyCode = evt.keyCode; e.shift = evt.shiftKey;
            evt.StopPropagation();
        }

        /// <summary>
        /// Hands this frame's events, oldest first, to the screens: 'first' (screens over the buttons, such as a tip box, and
        /// keys), then the buttons Skin.Button drew last frame, then 'rest' (such as the hand, which takes every release).
        /// A left press on an enabled button belongs to that button, as GUI.Button's did: 'rest' never sees it or its release,
        /// and a release still on the button is a click for this frame's Skin.Button.
        /// </summary>
        public void Dispatch(System.Action<UiEvent> first, System.Action<UiEvent> rest = null)
        {
            clicks.Clear();
            for (int i = 0; i < queue.Count; i++)
            {
                var e = queue[i];
                first?.Invoke(e);
                if (!e.used && e.button == 0)
                {
                    if (e.type == UiEventType.MouseDown && OnButton(e.mousePosition)) { pressed = true; pressAt = e.mousePosition; e.Use(); }
                    else if (e.type == UiEventType.MouseUp && pressed) { clicks.Add((pressAt, e.mousePosition)); pressed = false; e.Use(); }
                    else if (e.type == UiEventType.MouseDrag && pressed) e.Use();
                }
                if (!e.used) rest?.Invoke(e);
            }
            pool.AddRange(queue);
            queue.Clear();
            if (input && Visible && Root.focusController != null && Root.focusController.focusedElement != Root) Root.Focus();
        }

        bool OnButton(Vector2 p)
        {
            for (int i = 0; i < lastButtons.Count; i++) if (lastButtons[i].Contains(p)) return true;
            return false;
        }

        /// <summary>Skin.Button: an enabled button at r this frame. True once for a click that went down and up inside r.</summary>
        public bool Clicked(Rect r)
        {
            buttons.Add(r);
            for (int i = 0; i < clicks.Count; i++)
                if (r.Contains(clicks[i].down) && r.Contains(clicks[i].up)) { clicks.RemoveAt(i); return true; }
            return false;
        }

        // ------------------------------------------------------------------ painting

        /// <summary>Starts a frame: Skin paints here until End().</summary>
        public void Begin()
        {
            Current = this;
            used = 0;
            cur = null;
            NewLayer();
        }

        /// <summary>Ends the frame: hands the meshes to UI Toolkit and hides what this frame did not use.</summary>
        public void End()
        {
            for (int i = 0; i < layers.Count; i++)
            {
                var l = layers[i];
                if (i < used) { l.Finish(); l.Host.style.display = DisplayStyle.Flex; }
                else if (l.Host.style.display != DisplayStyle.None) { l.Clear(); l.Finish(); l.Host.style.display = DisplayStyle.None; }
            }
            if (Current == this) Current = null;
            var t = lastButtons; lastButtons = buttons; buttons = t;
            buttons.Clear();
        }

        void NewLayer()
        {
            if (used == layers.Count) { var l = new Layer(); layers.Add(l); Root.Add(l.Host); }
            cur = layers[used++];
            cur.Clear();
        }

        /// <summary>The layer a shape goes on: a fresh one only when it would cover text already on the current layer, so the
        /// text stays under it as in the old draw order (most shapes share a layer, which keeps the element count low).</summary>
        Layer ShapeLayer(Rect bounds)
        {
            if (cur.Covers(bounds)) NewLayer();
            return cur;
        }

        static Rect Bounds(List<Vector2> p)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < p.Count; i++) { var v = p[i]; if (v.x < x0) x0 = v.x; if (v.x > x1) x1 = v.x; if (v.y < y0) y0 = v.y; if (v.y > y1) y1 = v.y; }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        /// <summary>A convex polygon (points in order around it) with one colour per point.</summary>
        public void Poly(List<Vector2> pts, List<Color> cols)
        {
            if (pts.Count < 3) return;
            var b = ShapeLayer(Bounds(pts)).Batch(null, pts.Count, (pts.Count - 2) * 3);
            if (b == null) return;
            int o = b.V.Count;
            for (int i = 0; i < pts.Count; i++) b.Add(pts[i], cols[i], Vector2.zero);
            for (int i = 1; i < pts.Count - 1; i++) b.Tri(o, o + i, o + i + 1);
        }

        /// <summary>A band between two closed outlines with the same number of points (outer and inner of an outline).</summary>
        public void Band(List<Vector2> outer, List<Vector2> inner, Color c, bool closed = true)
        {
            int n = outer.Count;
            if (n < 2 || inner.Count != n) return;
            var b = ShapeLayer(Bounds(outer)).Batch(null, n * 2, n * 6);
            if (b == null) return;
            int o = b.V.Count;
            for (int i = 0; i < n; i++) { b.Add(outer[i], c, Vector2.zero); b.Add(inner[i], c, Vector2.zero); }
            int segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                int a0 = o + 2 * i, a1 = o + 2 * ((i + 1) % n);
                b.Tri(a0, a1, a1 + 1);
                b.Tri(a0, a1 + 1, a0 + 1);
            }
        }

        /// <summary>A quad with four corners and one colour each (a, b, c, d in order around it).</summary>
        public void Quad(Vector2 a, Vector2 b2, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            var bounds = Rect.MinMaxRect(Mathf.Min(Mathf.Min(a.x, b2.x), Mathf.Min(c.x, d.x)), Mathf.Min(Mathf.Min(a.y, b2.y), Mathf.Min(c.y, d.y)),
                Mathf.Max(Mathf.Max(a.x, b2.x), Mathf.Max(c.x, d.x)), Mathf.Max(Mathf.Max(a.y, b2.y), Mathf.Max(c.y, d.y)));
            var b = ShapeLayer(bounds).Batch(null, 4, 6);
            if (b == null) return;
            int o = b.V.Count;
            b.Add(a, ca, Vector2.zero); b.Add(b2, cb, Vector2.zero); b.Add(c, cc, Vector2.zero); b.Add(d, cd, Vector2.zero);
            b.Tri(o, o + 1, o + 2);
            b.Tri(o, o + 2, o + 3);
        }

        /// <summary>A textured rectangle; uv is the part of the texture shown (0..1, y up as in Unity textures).</summary>
        public void Image(Rect r, Texture tex, Rect uv, Color tint)
        {
            if (tex == null) return;
            var b = ShapeLayer(r).Batch(tex, 4, 6);
            if (b == null) return;
            int o = b.V.Count;
            b.Add(new Vector2(r.xMin, r.yMin), tint, new Vector2(uv.xMin, uv.yMax));
            b.Add(new Vector2(r.xMax, r.yMin), tint, new Vector2(uv.xMax, uv.yMax));
            b.Add(new Vector2(r.xMax, r.yMax), tint, new Vector2(uv.xMax, uv.yMin));
            b.Add(new Vector2(r.xMin, r.yMax), tint, new Vector2(uv.xMin, uv.yMin));
            b.Tri(o, o + 1, o + 2);
            b.Tri(o, o + 2, o + 3);
        }

        /// <summary>Text in a box: one line, or lines already broken with '\n' (Skin does the wrapping, so it can measure).</summary>
        public void Text(Rect r, string s, Font font, StyleFontDefinition fontDef, float px, Color c, TextAnchor a)
        {
            cur.Label(r, s, font, fontDef, px, c, a);
        }

        // ------------------------------------------------------------------ a layer: one mesh element and its labels

        sealed class Batch
        {
            public Texture Tex;
            public readonly List<Vertex> V = new List<Vertex>();
            public readonly List<ushort> I = new List<ushort>();

            public void Add(Vector2 p, Color c, Vector2 uv) => V.Add(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = c, uv = uv });

            /// <summary>A triangle, wound clockwise on screen (y down) whichever way it was given: UI Toolkit culls the other.</summary>
            public void Tri(int a, int b, int c)
            {
                Vector3 pa = V[a].position, pb = V[b].position, pc = V[c].position;
                float cross = (pb.x - pa.x) * (pc.y - pa.y) - (pb.y - pa.y) * (pc.x - pa.x);
                if (cross < 0) { int t = b; b = c; c = t; }
                I.Add((ushort)a); I.Add((ushort)b); I.Add((ushort)c);
            }
        }

        struct LabelState
        {
            public string Text;
            public Rect R;
            public Color C;
            public Font Font;
            public float Px;
            public TextAnchor A;
            public bool Lines;
        }

        sealed class Layer
        {
            public readonly VisualElement Host = new VisualElement(), Canvas = new VisualElement(), Texts = new VisualElement();
            readonly List<Batch> batches = new List<Batch>();
            int batchCount;
            readonly List<Label> labels = new List<Label>();
            readonly List<LabelState> states = new List<LabelState>();
            int labelCount;
            readonly List<Rect> textRects = new List<Rect>();

            /// <summary>Would a shape in these bounds cover text already on this layer?</summary>
            public bool Covers(Rect r)
            {
                for (int i = 0; i < textRects.Count; i++) if (textRects[i].Overlaps(r)) return true;
                return false;
            }

            public Layer()
            {
                foreach (var e in new[] { Host, Canvas, Texts }) { UiRoot.Fill(e); e.pickingMode = PickingMode.Ignore; }
                Host.Add(Canvas);
                Host.Add(Texts);
                Canvas.generateVisualContent += Generate;
            }

            public void Clear()
            {
                for (int i = 0; i < batchCount; i++) { batches[i].V.Clear(); batches[i].I.Clear(); batches[i].Tex = null; }
                batchCount = 0;
                labelCount = 0;
                textRects.Clear();
            }

            /// <summary>The batch to add to: the last one if it has the same texture and room, else a new one.</summary>
            public Batch Batch(Texture tex, int verts, int idx)
            {
                if (verts > 60000) return null;
                if (batchCount > 0)
                {
                    var last = batches[batchCount - 1];
                    if (last.Tex == tex && last.V.Count + verts <= 60000) return last;
                }
                if (batchCount == batches.Count) batches.Add(new Batch());
                var b = batches[batchCount++];
                b.Tex = tex;
                return b;
            }

            public void Label(Rect r, string s, Font font, StyleFontDefinition fontDef, float px, Color c, TextAnchor a)
            {
                if (labelCount == labels.Count)
                {
                    var l = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
                    var st = l.style;
                    st.position = Position.Absolute;
                    st.marginLeft = st.marginRight = st.marginTop = st.marginBottom = 0;
                    st.paddingLeft = st.paddingRight = st.paddingTop = st.paddingBottom = 0;
                    st.borderLeftWidth = st.borderRightWidth = st.borderTopWidth = st.borderBottomWidth = 0;
                    st.whiteSpace = WhiteSpace.NoWrap;
                    st.overflow = Overflow.Hidden;
                    st.textOverflow = TextOverflow.Clip;
                    labels.Add(l);
                    states.Add(default);
                    Texts.Add(l);
                }
                textRects.Add(r);
                int i = labelCount++;
                var lab = labels[i];
                var old = states[i];
                var style = lab.style;
                if (old.Text == null) style.display = DisplayStyle.Flex;
                if (old.Text != s) lab.text = s;
                if (old.R != r) { style.left = r.x; style.top = r.y; style.width = r.width; style.height = r.height; }
                if (old.C != c) style.color = c;
                if (old.Font != font || old.Text == null) style.unityFontDefinition = fontDef;
                if (old.Px != px) style.fontSize = px;
                if (old.A != a || old.Text == null) style.unityTextAlign = a;
                // one line is clipped to its box as before; wrapped lines are not, so a font whose line height is a little
                // taller than Skin's measure never loses the last line
                bool lines = s.IndexOf('\n') >= 0;
                if (lines != old.Lines || old.Text == null) style.overflow = lines ? Overflow.Visible : Overflow.Hidden;
                states[i] = new LabelState { Text = s, R = r, C = c, Font = font, Px = px, A = a, Lines = lines };
            }

            public void Finish()
            {
                for (int i = labelCount; i < labels.Count; i++)
                {
                    if (states[i].Text == null) continue;
                    labels[i].style.display = DisplayStyle.None;
                    states[i] = default;
                }
                Canvas.MarkDirtyRepaint();
            }

            void Generate(MeshGenerationContext mgc)
            {
                for (int k = 0; k < batchCount; k++)
                {
                    var b = batches[k];
                    if (b.V.Count == 0 || b.I.Count == 0) continue;
                    var mwd = mgc.Allocate(b.V.Count, b.I.Count, b.Tex);
                    if (b.Tex != null)
                    {
                        // a texture may be put in the panel's atlas: map our 0..1 coordinates into its region
                        var reg = mwd.uvRegion;
                        for (int i = 0; i < b.V.Count; i++)
                        {
                            var v = b.V[i];
                            v.uv = new Vector2(reg.x + v.uv.x * reg.width, reg.y + v.uv.y * reg.height);
                            mwd.SetNextVertex(v);
                        }
                    }
                    else for (int i = 0; i < b.V.Count; i++) mwd.SetNextVertex(b.V[i]);
                    for (int i = 0; i < b.I.Count; i++) mwd.SetNextIndex(b.I[i]);
                }
            }
        }
    }
}
