// Stand-ins for the game's MonoBehaviours and engine helpers that the screens read (RaceView, CareerFlow, Kit, UiRoot):
// the same members, filled by UiShots from a race or career run headless.
using GreenFlag.Sim;
using GreenFlag.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace GreenFlag.Presentation
{
    public sealed class RaceView
    {
        public PlayDesk Desk;
        public HudReadouts Readouts { get; } = new HudReadouts();
        public HudLayout Layout { get; } = new HudLayout();
        public HudInput HudInput;
        public PadInput Pad;
        public bool Autoplay;
        public System.Func<Race> RaceSource;
        public bool InCareer => RaceSource != null;
        public Coach Coach;
        public bool Tutorial => Coach is KartTutorial;
        public RaceDriver Driver;
        public CameraRig Rig { get; } = new CameraRig();
        public LookDef Look = Looks.Tv;
        public Camera Cam;
        public RenderTexture LowRes;
        public void NextLook() { }
        public void NextTrack(int dir) { }
        public void FinishOrRestart() { }
        public void Restart(bool newSeed) { }
    }

    public sealed class CareerFlow
    {
        public CareerMenu Menu;
        public MenuFocus Focus { get; } = new MenuFocus();
        public bool PadActive;
        public PadStyle PadStyle = PadStyle.Xbox;
        public void OnPad(PadStyle style, PadButton b, bool down) { }
        public void Click(string id) => Menu.Press(id);
    }

    public static class Kit
    {
        public const float S = ArtMesh.S;
        public static Vector3 V(Vec2 p, double y = 0) => new Vector3((float)(p.X * S), (float)(y * S), (float)(p.Z * S));
        public static Vector3 V(Vec3 p) => new Vector3((float)(p.X * S), (float)(p.Y * S), (float)(p.Z * S));
        public static Color C(Rgb c) => new Color(c.R, c.G, c.B, c.A);

        static readonly System.Collections.Generic.Dictionary<ArtTex, Texture2D> texs = new System.Collections.Generic.Dictionary<ArtTex, Texture2D>();

        public static Texture2D Tex(ArtTex t)
        {
            if (texs.TryGetValue(t, out var tx)) return tx;
            tx = new Texture2D(t.W, t.H);
            tx.LoadRawTextureData(t.Px);
            tx.filterMode = t.Smooth ? FilterMode.Bilinear : FilterMode.Point;
            tx.name = t.Name;
            return texs[t] = tx;
        }
    }

    public static class UiRoot
    {
        public static VisualElement Document(Transform parent, string name, float order)
        {
            var root = new VisualElement { name = name, isPanelRoot = true };
            Fill(root);
            root.pickingMode = PickingMode.Ignore;
            return root;
        }

        public static void Fill(VisualElement e)
        {
            e.style.position = Position.Absolute;
            e.style.left = 0; e.style.top = 0; e.style.right = 0; e.style.bottom = 0;
        }

        public static StyleFontDefinition FontDef(Skin.F f) => new StyleFontDefinition(FontDefinition.FromFont(Skin.FontOf(f) ?? Fallback));
        public static Font Fallback => null;
    }
}
