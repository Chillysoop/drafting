using UnityEngine;

namespace GreenFlag.Presentation
{
    public enum UiEventType { None, MouseDown, MouseUp, MouseDrag, MouseMove, ScrollWheel, KeyDown, KeyUp }

    /// <summary>
    /// One pointer, wheel or key event from a UI Toolkit panel, queued by PaintSurface and handed to the screens once a frame,
    /// in the order it happened. It keeps the few fields the old OnGUI handlers read (type, button, position in screen pixels
    /// from the top left, key, shift, wheel delta), so the race HUD's input code moved over unchanged. Use() marks it handled:
    /// later screens skip it and a handled press never counts as a button click.
    /// </summary>
    public sealed class UiEvent
    {
        public UiEventType type;
        public int button;
        public Vector2 mousePosition;
        public KeyCode keyCode;
        public bool shift;
        public Vector2 delta;
        public bool used;

        public void Use() => used = true;
    }
}
