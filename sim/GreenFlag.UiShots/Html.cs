using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace GreenFlag.UiShots
{
    /// <summary>
    /// Turns a shim UI Toolkit tree into one HTML page: every element a div with its style as CSS (the browser's flexbox lays it
    /// out as Yoga does in UI Toolkit: border-box, column by default, shrink 1), every Label a text box in its font, and every
    /// generateVisualContent mesh rasterised here into a PNG the way the GPU fills UI Toolkit's triangles (vertex colours,
    /// textures, straight alpha blending, no anti-aliasing), placed in draw order between the labels.
    /// </summary>
    public sealed class Html
    {
        readonly int W, H;
        readonly StringBuilder sb = new StringBuilder(1 << 20);
        readonly HashSet<string> fonts = new HashSet<string>();
        readonly Dictionary<Texture, string> texUrls = new Dictionary<Texture, string>();
        float[] buf;

        public Html(int w, int h) { W = w; H = h; }

        static string F(float v) => float.IsNaN(v) ? "0" : v.ToString("0.###", CultureInfo.InvariantCulture);
        static string Css(Color c) => string.Format(CultureInfo.InvariantCulture, "rgba({0},{1},{2},{3:0.###})", (int)Math.Round(Mathf.Clamp01(c.r) * 255), (int)Math.Round(Mathf.Clamp01(c.g) * 255), (int)Math.Round(Mathf.Clamp01(c.b) * 255), Mathf.Clamp01(c.a));
        static string Len(StyleLength l) => l.keyword == StyleKeyword.Auto ? "auto" : l.value.unit == LengthUnit.Percent ? F(l.value.value) + "%" : F(l.value.value) + "px";

        public string Page(string title, VisualElement root, string background = null)
        {
            sb.Clear();
            var body = new StringBuilder();
            var save = sb.ToString();
            Element(root, true);
            string tree = sb.ToString();
            sb.Clear();
            sb.Append("<!doctype html><meta charset=utf-8><title>").Append(Esc(title)).Append("</title><style>");
            foreach (var f in fonts)
                sb.Append("@font-face{font-family:'").Append(Path.GetFileNameWithoutExtension(f)).Append("';src:url(data:font/ttf;base64,").Append(Convert.ToBase64String(File.ReadAllBytes(f))).Append(")}");
            sb.Append("html,body{margin:0;padding:0}body{width:").Append(W).Append("px;height:").Append(H).Append("px;position:relative;overflow:hidden;background:#000}");
            sb.Append("div{display:flex;flex-direction:column;position:relative;box-sizing:border-box;flex-shrink:1;min-width:0;min-height:0;border-style:solid;border-width:0;font-kerning:normal}");
            sb.Append("div.l{white-space:normal;overflow-wrap:normal}img.m{position:absolute;pointer-events:none;image-rendering:pixelated}");
            sb.Append("</style>");
            if (background != null) sb.Append("<img style='position:absolute;left:0;top:0;width:").Append(W).Append("px;height:").Append(H).Append("px' src='").Append(background).Append("'>");
            sb.Append(tree);
            return sb.ToString();
        }

        static string Esc(string s) => System.Net.WebUtility.HtmlEncode(s ?? "");

        void Element(VisualElement e, bool top = false)
        {
            var s = e.style;
            if (s.display.set && s.display.value == DisplayStyle.None) return;
            var css = new StringBuilder();
            if (s.position.set && s.position.value == Position.Absolute) css.Append("position:absolute;");
            void L(string name, StyleLength l) { if (l.set) css.Append(name).Append(':').Append(Len(l)).Append(';'); }
            L("left", s.left); L("right", s.right); L("top", s.top); L("bottom", s.bottom);
            L("width", s.width); L("height", s.height); L("min-width", s.minWidth); L("min-height", s.minHeight);
            L("max-width", s.maxWidth); L("max-height", s.maxHeight); L("flex-basis", s.flexBasis);
            L("margin-left", s.marginLeft); L("margin-right", s.marginRight); L("margin-top", s.marginTop); L("margin-bottom", s.marginBottom);
            L("padding-left", s.paddingLeft); L("padding-right", s.paddingRight); L("padding-top", s.paddingTop); L("padding-bottom", s.paddingBottom);
            L("border-top-left-radius", s.borderTopLeftRadius); L("border-top-right-radius", s.borderTopRightRadius);
            L("border-bottom-left-radius", s.borderBottomLeftRadius); L("border-bottom-right-radius", s.borderBottomRightRadius);
            L("letter-spacing", s.letterSpacing);
            if (s.flexGrow.set) css.Append("flex-grow:").Append(F(s.flexGrow.value)).Append(';');
            if (s.flexShrink.set) css.Append("flex-shrink:").Append(F(s.flexShrink.value)).Append(';');
            if (s.opacity.set) css.Append("opacity:").Append(F(s.opacity.value)).Append(';');
            void B(string side, StyleFloat w, StyleColor c)
            {
                if (w.set) css.Append("border-").Append(side).Append("-width:").Append(F(w.value)).Append("px;");
                if (c.set) css.Append("border-").Append(side).Append("-color:").Append(Css(c.value)).Append(';');
            }
            B("left", s.borderLeftWidth, s.borderLeftColor); B("right", s.borderRightWidth, s.borderRightColor);
            B("top", s.borderTopWidth, s.borderTopColor); B("bottom", s.borderBottomWidth, s.borderBottomColor);
            if (s.backgroundColor.set) css.Append("background-color:").Append(Css(s.backgroundColor.value)).Append(';');
            if (s.backgroundImage.set && s.backgroundImage.value != null)
            {
                var tex = s.backgroundImage.value;
                if (s.unitySliceLeft.set || s.unitySliceTop.set || s.unitySliceRight.set || s.unitySliceBottom.set)
                {
                    // a 9-slice: CSS border-image draws the same nine parts (slices in texels, drawn at slice x scale)
                    float k = s.unitySliceScale.set ? s.unitySliceScale.value : 1;
                    int l = s.unitySliceLeft.value, t = s.unitySliceTop.value, r = s.unitySliceRight.value, b = s.unitySliceBottom.value;
                    css.Append("border-style:solid;border-image-source:url(").Append(TexUrl(tex)).Append(");border-image-slice:")
                       .Append(t).Append(' ').Append(r).Append(' ').Append(b).Append(' ').Append(l).Append(" fill;border-image-width:")
                       .Append(F(t * k)).Append("px ").Append(F(r * k)).Append("px ").Append(F(b * k)).Append("px ").Append(F(l * k)).Append("px;border-image-repeat:stretch;");
                }
                else css.Append("background-image:url(").Append(TexUrl(tex)).Append(");background-size:100% 100%;");
            }
            if (s.flexDirection.set) css.Append("flex-direction:").Append(s.flexDirection.value switch { FlexDirection.Row => "row", FlexDirection.RowReverse => "row-reverse", FlexDirection.ColumnReverse => "column-reverse", _ => "column" }).Append(';');
            if (s.flexWrap.set) css.Append("flex-wrap:").Append(s.flexWrap.value == Wrap.Wrap ? "wrap" : s.flexWrap.value == Wrap.WrapReverse ? "wrap-reverse" : "nowrap").Append(';');
            string A(Align a) => a switch { Align.FlexStart => "flex-start", Align.Center => "center", Align.FlexEnd => "flex-end", Align.Stretch => "stretch", _ => "auto" };
            if (s.alignItems.set) css.Append("align-items:").Append(A(s.alignItems.value)).Append(';');
            if (s.alignSelf.set) css.Append("align-self:").Append(A(s.alignSelf.value)).Append(';');
            if (s.justifyContent.set) css.Append("justify-content:").Append(s.justifyContent.value switch { Justify.Center => "center", Justify.FlexEnd => "flex-end", Justify.SpaceBetween => "space-between", Justify.SpaceAround => "space-around", Justify.SpaceEvenly => "space-evenly", _ => "flex-start" }).Append(';');
            if (s.overflow.set && s.overflow.value == Overflow.Hidden) css.Append("overflow:hidden;");
            if (s.visibility.set && s.visibility.value == Visibility.Hidden) css.Append("visibility:hidden;");
            if (s.scale.set)
            {
                var o = s.transformOrigin.set ? s.transformOrigin.value : default;
                css.Append("transform:scale(").Append(F(s.scale.value.value.x)).Append(',').Append(F(s.scale.value.value.y)).Append(");transform-origin:").Append(F(o.x)).Append("px ").Append(F(o.y)).Append("px;");
            }
            if (s.color.set) css.Append("color:").Append(Css(s.color.value)).Append(';');
            if (s.fontSize.set) css.Append("font-size:").Append(Len(s.fontSize)).Append(';');
            if (s.unityFontDefinition.set && s.unityFontDefinition.value.font != null)
            {
                var f = s.unityFontDefinition.value.font;
                fonts.Add(f.File);
                css.Append("font-family:'").Append(f.name).Append("';");
            }
            if (s.whiteSpace.set) css.Append("white-space:").Append(s.whiteSpace.value == WhiteSpace.NoWrap ? "nowrap" : "normal").Append(';');
            if (e is TextElement te)
            {
                var a = s.unityTextAlign.set ? s.unityTextAlign.value : TextAnchor.UpperLeft;
                int col = (int)a % 3, row = (int)a / 3;
                css.Append("text-align:").Append(col == 0 ? "left" : col == 1 ? "center" : "right").Append(';');
                css.Append("justify-content:").Append(row == 0 ? "flex-start" : row == 1 ? "center" : "flex-end").Append(';');
                if (!s.overflow.set) css.Append("overflow:visible;");
                if (s.textOverflow.set && s.textOverflow.value == TextOverflow.Ellipsis) css.Append("text-overflow:ellipsis;");
            }
            if (top && !s.position.set) css.Append("position:absolute;left:0;top:0;right:0;bottom:0;");
            sb.Append("<div").Append(e is TextElement ? " class=l" : "").Append(e.name != null ? " data-n='" + Esc(e.name) + "'" : "").Append(" style=\"").Append(css).Append("\">");
            if (e.generateVisualContent != null) Mesh(e);
            if (e is TextElement t2 && !string.IsNullOrEmpty(t2.text))
            {
                // one text box that stretches across the label, so text-align works inside the column flex
                sb.Append("<span style='display:block;width:100%'>").Append(Esc(t2.text).Replace("\n", "<br>")).Append("</span>");
            }
            foreach (var k in e.Children()) Element(k);
            sb.Append("</div>");
        }

        // ------------------------------------------------------------------ meshes

        void Mesh(VisualElement e)
        {
            var mgc = new MeshGenerationContext { visualElement = e };
            e.generateVisualContent(mgc);
            if (mgc.Meshes.Count == 0) return;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var m in mgc.Meshes)
                foreach (var v in m.V) { x0 = Math.Min(x0, v.position.x); y0 = Math.Min(y0, v.position.y); x1 = Math.Max(x1, v.position.x); y1 = Math.Max(y1, v.position.y); }
            if (x0 > x1) return;
            bool unit = x0 >= -0.01f && y0 >= -0.01f && x1 <= 1.01f && y1 <= 1.01f;
            if (unit)
            {
                // drawn in the element's own 0..1 box (contentRect is 0..1 here): paint at 256 x 256 and stretch over the box
                int n = 256;
                var png = Raster(mgc, n, n, n, n, 0, 0, n, n);
                if (png != null) sb.Append("<img class=m style='left:0;top:0;width:100%;height:100%;image-rendering:auto' src='").Append(png).Append("'>");
                return;
            }
            int bx = Math.Max(0, (int)Math.Floor(x0)), by = Math.Max(0, (int)Math.Floor(y0)), bx1 = Math.Min(W, (int)Math.Ceiling(x1) + 1), by1 = Math.Min(H, (int)Math.Ceiling(y1) + 1);
            if (bx1 <= bx || by1 <= by) return;
            var url = Raster(mgc, W, H, 1, 1, bx, by, bx1 - bx, by1 - by);
            if (url != null) sb.Append("<img class=m style='left:").Append(bx).Append("px;top:").Append(by).Append("px' src='").Append(url).Append("'>");
        }

        string TexUrl(Texture t)
        {
            if (texUrls.TryGetValue(t, out var u)) return u;
            if (!(t is Texture2D t2)) return texUrls[t] = "";
            // Unity rows go bottom up; a PNG's top down
            var px = new byte[t2.width * t2.height * 4];
            for (int y = 0; y < t2.height; y++) Array.Copy(t2.Px, (t2.height - 1 - y) * t2.width * 4, px, y * t2.width * 4, t2.width * 4);
            return texUrls[t] = "data:image/png;base64," + Convert.ToBase64String(Png.Encode(t2.width, t2.height, px));
        }

        /// <summary>Fills the triangles into a premultiplied buffer (sx, sy scale vertex units to pixels) and returns the
        /// crop (cx, cy, cw, ch) as a PNG data URL, or null when nothing was drawn.</summary>
        string Raster(MeshGenerationContext mgc, int bw, int bh, float sx, float sy, int cx, int cy, int cw, int ch)
        {
            int need = bw * bh * 4;
            if (buf == null || buf.Length < need) buf = new float[need];
            for (int y = cy; y < cy + ch; y++) Array.Clear(buf, (y * bw + cx) * 4, cw * 4);
            bool any = false;
            foreach (var m in mgc.Meshes)
            {
                var tex = m.Tex as Texture2D;
                for (int i = 0; i + 2 < m.I.Count; i += 3)
                {
                    var a = m.V[m.I[i]]; var b = m.V[m.I[i + 1]]; var c = m.V[m.I[i + 2]];
                    any |= Tri(a, b, c, tex, bw, bh, sx, sy);
                }
            }
            if (!any) return null;
            var px = new byte[cw * ch * 4];
            for (int y = 0; y < ch; y++)
                for (int x = 0; x < cw; x++)
                {
                    int s = ((y + cy) * bw + x + cx) * 4, d = (y * cw + x) * 4;
                    float al = buf[s + 3];
                    if (al <= 0) continue;
                    px[d] = (byte)Math.Round(Mathf.Clamp01(buf[s] / al) * 255);
                    px[d + 1] = (byte)Math.Round(Mathf.Clamp01(buf[s + 1] / al) * 255);
                    px[d + 2] = (byte)Math.Round(Mathf.Clamp01(buf[s + 2] / al) * 255);
                    px[d + 3] = (byte)Math.Round(Mathf.Clamp01(al) * 255);
                }
            return "data:image/png;base64," + Convert.ToBase64String(Png.Encode(cw, ch, px));
        }

        bool Tri(Vertex a, Vertex b, Vertex c, Texture2D tex, int bw, int bh, float sx, float sy)
        {
            float ax = a.position.x * sx, ay = a.position.y * sy, bx = b.position.x * sx, by = b.position.y * sy, cx = c.position.x * sx, cy = c.position.y * sy;
            float area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
            if (Math.Abs(area) < 1e-6f) return false;
            int x0 = Math.Max(0, (int)Math.Floor(Math.Min(ax, Math.Min(bx, cx)))), x1 = Math.Min(bw - 1, (int)Math.Ceiling(Math.Max(ax, Math.Max(bx, cx))));
            int y0 = Math.Max(0, (int)Math.Floor(Math.Min(ay, Math.Min(by, cy)))), y1 = Math.Min(bh - 1, (int)Math.Ceiling(Math.Max(ay, Math.Max(by, cy))));
            Color ca = a.tint, cb = b.tint, cc = c.tint;
            bool drew = false;
            for (int y = y0; y <= y1; y++)
            {
                float py = y + 0.5f;
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f;
                    float w0 = ((bx - px) * (cy - py) - (by - py) * (cx - px)) / area;
                    float w1 = ((cx - px) * (ay - py) - (cy - py) * (ax - px)) / area;
                    float w2 = 1 - w0 - w1;
                    // top-left-ish rule: a pixel centre exactly on a shared edge goes to one triangle only
                    if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                    if ((w0 == 0 && w1 + w2 < 1) || (w1 == 0 && w2 == 0)) continue;
                    float r = ca.r * w0 + cb.r * w1 + cc.r * w2, g = ca.g * w0 + cb.g * w1 + cc.g * w2, bl = ca.b * w0 + cb.b * w1 + cc.b * w2, al = ca.a * w0 + cb.a * w1 + cc.a * w2;
                    if (tex != null)
                    {
                        float u = a.uv.x * w0 + b.uv.x * w1 + c.uv.x * w2, v = a.uv.y * w0 + b.uv.y * w1 + c.uv.y * w2;
                        var t = Sample(tex, u, v);
                        r *= t.r; g *= t.g; bl *= t.b; al *= t.a;
                    }
                    if (al <= 0.0005f) continue;
                    int i = (y * bw + x) * 4;
                    float k = 1 - al;
                    buf[i] = r * al + buf[i] * k; buf[i + 1] = g * al + buf[i + 1] * k; buf[i + 2] = bl * al + buf[i + 2] * k; buf[i + 3] = al + buf[i + 3] * k;
                    drew = true;
                }
            }
            return drew;
        }

        static Color Sample(Texture2D t, float u, float v)
        {
            float fx = u * t.width - 0.5f, fy = v * t.height - 0.5f;
            if (t.filterMode == FilterMode.Point)
            {
                int x = Math.Clamp((int)Math.Floor(u * t.width), 0, t.width - 1), y = Math.Clamp((int)Math.Floor(v * t.height), 0, t.height - 1);
                return Px(t, x, y);
            }
            int ix = (int)Math.Floor(fx), iy = (int)Math.Floor(fy);
            float tx = fx - ix, ty = fy - iy;
            Color P(int x, int y) => Px(t, Math.Clamp(x, 0, t.width - 1), Math.Clamp(y, 0, t.height - 1));
            return Color.LerpUnclamped(Color.LerpUnclamped(P(ix, iy), P(ix + 1, iy), tx), Color.LerpUnclamped(P(ix, iy + 1), P(ix + 1, iy + 1), tx), ty);
        }

        static Color Px(Texture2D t, int x, int y)
        {
            int i = (y * t.width + x) * 4;
            return new Color(t.Px[i] / 255f, t.Px[i + 1] / 255f, t.Px[i + 2] / 255f, t.Px[i + 3] / 255f);
        }
    }

    public static class Png
    {
        static readonly uint[] crcTable = MakeCrc();
        static uint[] MakeCrc() { var t = new uint[256]; for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; t[n] = c; } return t; }

        /// <summary>An RGBA PNG (rows top down).</summary>
        public static byte[] Encode(int w, int h, byte[] rgba)
        {
            var raw = new MemoryStream();
            using (var z = new ZLibStream(raw, CompressionLevel.Fastest, true))
                for (int y = 0; y < h; y++) { z.WriteByte(0); z.Write(rgba, y * w * 4, w * 4); }
            var o = new MemoryStream();
            o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var hdr = new byte[13];
            BE(hdr, 0, (uint)w); BE(hdr, 4, (uint)h); hdr[8] = 8; hdr[9] = 6;
            Chunk(o, "IHDR", hdr);
            Chunk(o, "IDAT", raw.ToArray());
            Chunk(o, "IEND", new byte[0]);
            return o.ToArray();
        }

        static void BE(byte[] b, int o, uint v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

        static void Chunk(Stream o, string type, byte[] data)
        {
            var len = new byte[4]; BE(len, 0, (uint)data.Length); o.Write(len);
            var td = new byte[4 + data.Length];
            Encoding.ASCII.GetBytes(type).CopyTo(td, 0); data.CopyTo(td, 4);
            o.Write(td);
            uint c = 0xFFFFFFFF;
            foreach (var b in td) c = crcTable[(c ^ b) & 0xFF] ^ (c >> 8);
            var cb = new byte[4]; BE(cb, 0, c ^ 0xFFFFFFFF); o.Write(cb);
        }
    }
}
