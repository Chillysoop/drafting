// A stand-in for the part of UI Toolkit the screens use. Elements keep their style and children; UiShots turns the tree into
// HTML (flex layout done by the browser, which follows the same CSS flexbox rules as UI Toolkit's Yoga) and every
// generateVisualContent mesh into WebGL triangles, so the real MenuView, PaintSurface and Skin code can be looked at.
using System;
using System.Collections.Generic;

namespace UnityEngine.UIElements
{
    public enum LengthUnit { Pixel, Percent }
    public struct Length
    {
        public float value; public LengthUnit unit;
        public Length(float v, LengthUnit u = LengthUnit.Pixel) { value = v; unit = u; }
        public static Length Percent(float v) => new Length(v, LengthUnit.Percent);
        public static implicit operator Length(float v) => new Length(v);
    }

    public enum StyleKeyword { Undefined, Null, Auto, None, Initial }

    public struct StyleLength
    {
        public Length value; public StyleKeyword keyword; public bool set;
        public StyleLength(float v) { value = new Length(v); keyword = StyleKeyword.Undefined; set = true; }
        public StyleLength(Length v) { value = v; keyword = StyleKeyword.Undefined; set = true; }
        public StyleLength(StyleKeyword k) { value = default; keyword = k; set = true; }
        public static implicit operator StyleLength(float v) => new StyleLength(v);
        public static implicit operator StyleLength(Length v) => new StyleLength(v);
        public static implicit operator StyleLength(StyleKeyword k) => new StyleLength(k);
    }

    public struct StyleFloat
    {
        public float value; public bool set;
        public StyleFloat(float v) { value = v; set = true; }
        public static implicit operator StyleFloat(float v) => new StyleFloat(v);
        public static implicit operator StyleFloat(StyleKeyword k) => default;
    }

    public struct StyleInt
    {
        public int value; public bool set;
        public static implicit operator StyleInt(int v) => new StyleInt { value = v, set = true };
    }

    public struct StyleColor
    {
        public Color value; public bool set;
        public StyleColor(Color c) { value = c; set = true; }
        public static implicit operator StyleColor(Color c) => new StyleColor(c);
        public static implicit operator StyleColor(StyleKeyword k) => default;
    }

    public struct StyleEnum<T> where T : struct, IConvertible
    {
        public T value; public bool set;
        public StyleEnum(T v) { value = v; set = true; }
        public static implicit operator StyleEnum<T>(T v) => new StyleEnum<T>(v);
        public static implicit operator StyleEnum<T>(StyleKeyword k) => default;
        public static bool operator ==(StyleEnum<T> a, T b) => a.set ? a.value.Equals(b) : default(T).Equals(b);
        public static bool operator !=(StyleEnum<T> a, T b) => !(a == b);
        public override bool Equals(object o) => o is StyleEnum<T> s && s.value.Equals(value) && s.set == set;
        public override int GetHashCode() => value.GetHashCode();
    }

    public struct Scale { public Vector3 value; public Scale(Vector3 v) { value = v; } }
    public struct StyleScale { public Scale value; public bool set; public static implicit operator StyleScale(Scale s) => new StyleScale { value = s, set = true }; }
    public struct TransformOrigin { public float x, y; public TransformOrigin(Length x, Length y, float z = 0) { this.x = x.value; this.y = y.value; } }
    public struct StyleTransformOrigin { public TransformOrigin value; public bool set; public static implicit operator StyleTransformOrigin(TransformOrigin t) => new StyleTransformOrigin { value = t, set = true }; }

    public sealed class FontAsset { }
    public struct FontDefinition
    {
        public Font font;
        public static FontDefinition FromFont(Font f) => new FontDefinition { font = f };
    }
    public struct StyleFontDefinition
    {
        public FontDefinition value; public bool set;
        public StyleFontDefinition(FontDefinition d) { value = d; set = true; }
        public StyleFontDefinition(Font f) { value = FontDefinition.FromFont(f); set = true; }
        public static implicit operator StyleFontDefinition(FontDefinition d) => new StyleFontDefinition(d);
    }
    public struct StyleFont { public Font value; public bool set; public static implicit operator StyleFont(Font f) => new StyleFont { value = f, set = true }; }
    public struct StyleBackground { public Texture2D value; public bool set; public static implicit operator StyleBackground(Texture2D t) => new StyleBackground { value = t, set = true }; public static implicit operator StyleBackground(Background b) => new StyleBackground { value = b.texture, set = true }; }
    public struct Background { public Texture2D texture; public static Background FromTexture2D(Texture2D t) => new Background { texture = t }; }

    public enum FlexDirection { Column, ColumnReverse, Row, RowReverse }
    public enum Wrap { NoWrap, Wrap, WrapReverse }
    public enum Align { Auto, FlexStart, Center, FlexEnd, Stretch }
    public enum Justify { FlexStart, Center, FlexEnd, SpaceBetween, SpaceAround, SpaceEvenly }
    public enum Position { Relative, Absolute }
    public enum DisplayStyle { Flex, None }
    public enum Overflow { Visible, Hidden }
    public enum WhiteSpace { Normal, NoWrap }
    public enum TextOverflow { Clip, Ellipsis }
    public enum Visibility { Visible, Hidden }
    public enum PickingMode { Position, Ignore }
    public enum TrickleDown { NoTrickleDown, TrickleDown }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }

    public sealed class IStyle
    {
        public StyleLength width, height, minWidth, minHeight, maxWidth, maxHeight, left, right, top, bottom, flexBasis,
            marginLeft, marginRight, marginTop, marginBottom, paddingLeft, paddingRight, paddingTop, paddingBottom,
            borderTopLeftRadius, borderTopRightRadius, borderBottomLeftRadius, borderBottomRightRadius, fontSize, letterSpacing,
            unityParagraphSpacing;
        public StyleInt unitySliceLeft, unitySliceTop, unitySliceRight, unitySliceBottom;
        public StyleFloat unitySliceScale;
        public StyleFloat flexGrow, flexShrink, borderLeftWidth, borderRightWidth, borderTopWidth, borderBottomWidth, opacity, unityTextOutlineWidth;
        public StyleColor color, backgroundColor, borderLeftColor, borderRightColor, borderTopColor, borderBottomColor, unityBackgroundImageTintColor, unityTextOutlineColor;
        public StyleEnum<FlexDirection> flexDirection;
        public StyleEnum<Wrap> flexWrap;
        public StyleEnum<Align> alignItems, alignSelf, alignContent;
        public StyleEnum<Justify> justifyContent;
        public StyleEnum<Position> position;
        public StyleEnum<DisplayStyle> display;
        public StyleEnum<Overflow> overflow;
        public StyleEnum<WhiteSpace> whiteSpace;
        public StyleEnum<TextOverflow> textOverflow;
        public StyleEnum<Visibility> visibility;
        public StyleEnum<TextAnchor> unityTextAlign;
        public StyleEnum<FontStyle> unityFontStyleAndWeight;
        public StyleScale scale;
        public StyleTransformOrigin transformOrigin;
        public StyleFontDefinition unityFontDefinition;
        public StyleFont unityFont;
        public StyleBackground backgroundImage;
    }

    public class EventBase
    {
        public bool propagationStopped;
        public void StopPropagation() => propagationStopped = true;
        public void StopImmediatePropagation() => propagationStopped = true;
        public void PreventDefault() { }
        public VisualElement target;
    }
    public class KeyboardEventBase : EventBase { public KeyCode keyCode; public char character; public bool shiftKey, ctrlKey, altKey; }
    public sealed class KeyDownEvent : KeyboardEventBase { }
    public sealed class KeyUpEvent : KeyboardEventBase { }
    public class PointerEventBase : EventBase { public Vector3 position, localPosition, deltaPosition; public int button, pointerId, pressedButtons; public bool shiftKey; }
    public sealed class PointerDownEvent : PointerEventBase { }
    public sealed class PointerUpEvent : PointerEventBase { }
    public sealed class PointerMoveEvent : PointerEventBase { }
    public sealed class PointerEnterEvent : PointerEventBase { }
    public sealed class PointerLeaveEvent : PointerEventBase { }
    public sealed class WheelEvent : EventBase { public Vector3 delta; public Vector2 mousePosition; }
    public sealed class NavigationMoveEvent : EventBase { }
    public sealed class NavigationSubmitEvent : EventBase { }
    public sealed class NavigationCancelEvent : EventBase { }
    public sealed class AttachToPanelEvent : EventBase { }
    public sealed class DetachFromPanelEvent : EventBase { }
    public sealed class GeometryChangedEvent : EventBase { }
    public delegate void EventCallback<in T>(T evt);

    public interface IManipulator { }
    public sealed class Clickable : IManipulator
    {
        public readonly Action Action;
        public Clickable(Action a) { Action = a; }
    }

    public struct Vertex
    {
        public const float nearZ = -1;
        public Vector3 position; public Color32 tint; public Vector2 uv;
    }

    public sealed class MeshWriteData
    {
        public readonly List<Vertex> V = new List<Vertex>();
        public readonly List<ushort> I = new List<ushort>();
        public Texture Tex;
        public Rect uvRegion => new Rect(0, 0, 1, 1);
        public void SetNextVertex(Vertex v) => V.Add(v);
        public void SetNextIndex(ushort i) => I.Add(i);
        public void SetAllVertices(Vertex[] v) => V.AddRange(v);
        public void SetAllIndices(ushort[] i) => I.AddRange(i);
    }

    public sealed class MeshGenerationContext
    {
        public readonly List<MeshWriteData> Meshes = new List<MeshWriteData>();
        public VisualElement visualElement;
        public MeshWriteData Allocate(int v, int i, Texture tex = null)
        {
            var m = new MeshWriteData { Tex = tex };
            Meshes.Add(m);
            return m;
        }
    }

    public interface IPanel { }
    public sealed class ShimPanel : IPanel { }
    public sealed class FocusController { public VisualElement focusedElement; }

    public class VisualElement
    {
        public string name;
        public readonly IStyle style = new IStyle();
        public PickingMode pickingMode;
        public bool focusable;
        public object userData;
        public string tooltip;
        public VisualElement parent { get; private set; }
        readonly List<VisualElement> kids = new List<VisualElement>();
        public IEnumerable<VisualElement> Children() => kids;
        public int childCount => kids.Count;
        public VisualElement this[int i] => kids[i];
        public Action<MeshGenerationContext> generateVisualContent;
        public readonly List<IManipulator> Manipulators = new List<IManipulator>();
        public readonly List<string> Classes = new List<string>();

        public void Add(VisualElement e) { e.parent?.kids.Remove(e); e.parent = this; kids.Add(e); }
        public void Insert(int i, VisualElement e) { e.parent?.kids.Remove(e); e.parent = this; kids.Insert(i, e); }
        public void Remove(VisualElement e) { if (kids.Remove(e)) e.parent = null; }
        public void RemoveFromHierarchy() => parent?.Remove(this);
        public void Clear() { foreach (var k in kids) k.parent = null; kids.Clear(); }
        public bool Contains(VisualElement e) { for (var p = e; p != null; p = p.parent) if (p == this) return true; return false; }
        public IPanel panel => Root().isPanelRoot ? new ShimPanel() : null;
        public bool isPanelRoot;
        VisualElement Root() { var r = this; while (r.parent != null) r = r.parent; return r; }
        public FocusController focusController => null;
        public void Focus() { }
        public void Blur() { }
        public void MarkDirtyRepaint() { }
        public void AddToClassList(string c) => Classes.Add(c);
        public void RemoveFromClassList(string c) => Classes.Remove(c);
        public void EnableInClassList(string c, bool on) { Classes.Remove(c); if (on) Classes.Add(c); }
        public void AddManipulator(IManipulator m) => Manipulators.Add(m);
        public void RegisterCallback<T>(EventCallback<T> cb, TrickleDown t = TrickleDown.NoTrickleDown) where T : EventBase { }
        public void UnregisterCallback<T>(EventCallback<T> cb, TrickleDown t = TrickleDown.NoTrickleDown) where T : EventBase { }
        public void SetEnabled(bool on) { }
        public void CapturePointer(int id) { }
        public void ReleasePointer(int id) { }
        public bool HasPointerCapture(int id) => false;
        public bool visible { get; set; } = true;

        // layout is done by the browser after the fact; the code that reads it before then sees NaN, as UI Toolkit does
        // before the first layout pass
        public Rect layout => new Rect(0, 0, float.NaN, float.NaN);
        public Rect contentRect => new Rect(0, 0, 1, 1);   // UiShots maps 0..1 meshes onto the element's box
        public Rect worldBound => new Rect(0, 0, float.NaN, float.NaN);
        public Vector2 WorldToLocal(Vector2 p) => p;
        public Vector2 LocalToWorld(Vector2 p) => p;
    }

    public class TextElement : VisualElement
    {
        public string text;
        public bool enableRichText = true;
        public Vector2 MeasureTextSize(string s, float w, int wm, float h, int hm) => Vector2.zero;
    }

    public class Label : TextElement
    {
        public Label() { }
        public Label(string t) { text = t; }
    }

    public class Image : VisualElement
    {
        public Texture image;
        public ScaleMode scaleMode;
        public Color tintColor = Color.white;
    }

    public sealed class PanelSettings : Object { }
    public sealed class ThemeStyleSheet : Object { }
    public sealed class UIDocument { }
}
