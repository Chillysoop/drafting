using UnityEngine;
using UnityEngine.UIElements;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// Where every Green Flag Deck screen lives since board Q174: UI Toolkit instead of OnGUI. All screens share one panel
    /// (one panel unit per screen pixel), so keyboard focus never has to move between panels: the race HUD, qualifying and the
    /// tips paint in pixels with layout code that already scales itself from the screen height, and the menus lay out at
    /// 1080 lines with UI Toolkit's own flex layout and are scaled up or down to the screen (MenuView). The panel settings
    /// come from Resources/GreenFlag/UI/Panel when the editor bootstrap has made it (it carries Unity's default runtime
    /// theme), else are made at run time without a theme: every element here is styled from code, so nothing needs one.
    /// </summary>
    public static class UiRoot
    {
        public const string PanelPath = "GreenFlag/UI/Panel";
        static PanelSettings panel;

        public static PanelSettings Panel
        {
            get
            {
                if (panel != null) return panel;
                var asset = Resources.Load<PanelSettings>(PanelPath);
                if (asset != null) panel = Object.Instantiate(asset);   // never change the asset itself at run time
                else
                {
                    panel = ScriptableObject.CreateInstance<PanelSettings>();
                    panel.name = "Panel (runtime)";
                }
                panel.hideFlags = HideFlags.DontSave;
                panel.scaleMode = PanelScaleMode.ConstantPixelSize;
                panel.scale = 1;
                panel.clearColor = false;
                return panel;
            }
        }

        /// <summary>
        /// A UIDocument on its own object under 'parent' (it goes when the parent goes), drawn over documents with a lower
        /// order. Returns its root element, stretched over the whole screen and not catching the pointer itself.
        /// </summary>
        public static VisualElement Document(Transform parent, string name, float order)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            if (parent != null) go.transform.SetParent(parent, false);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = Panel;
            doc.sortingOrder = order;
            go.SetActive(true);
            var root = doc.rootVisualElement;
            Fill(root);
            root.pickingMode = PickingMode.Ignore;
            return root;
        }

        /// <summary>Stretches an element over its parent (absolute, all four edges at 0).</summary>
        public static void Fill(VisualElement e)
        {
            e.style.position = Position.Absolute;
            e.style.left = 0; e.style.top = 0; e.style.right = 0; e.style.bottom = 0;
        }

        /// <summary>A font for UI Toolkit text, from the slice's font files (Skin.FontOf), falling back to Unity's built-in one.</summary>
        public static StyleFontDefinition FontDef(Skin.F f) => new StyleFontDefinition(FontDefinition.FromFont(Skin.FontOf(f) ?? Fallback));

        static Font fallback;
        static bool fallbackTried;

        /// <summary>Unity's built-in font (only if the slice's fonts are missing from Resources).</summary>
        public static Font Fallback
        {
            get
            {
                if (!fallbackTried)
                {
                    fallbackTried = true;
                    try { fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { fallback = null; }
                }
                return fallback;
            }
        }
    }
}
