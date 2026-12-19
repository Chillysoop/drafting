# Unity screens on UI Toolkit (board Q174)

Every Unity screen now renders through UI Toolkit. Nothing in `game/` uses `OnGUI` any more. The look is unchanged: it is
still the browser slice's look (fonts, colours, dash modules, cards) from `Skin`. What changed is what draws it and how
input reaches it.

## Two kinds of screen

**Menus (`Career/MenuView.cs`)** are real UI Toolkit elements. Each `CareerMenu` page (title, garage, deck builder, rewards,
Crew HQ, driver sheet, events, season end, weekend...) becomes a tree of `VisualElement`s and `Label`s. Flex layout places
it: header, sections in one or two columns, chips that wrap, the action bar. It is laid out at 1080 lines and the frame is
scaled to the screen height (0.6x to 2x, as before), so text wraps where the engine puts it and stays sharp. The tree is
rebuilt only when the page's content changes (a signature of every field); hover, the controller focus ring and the scroll
position are changed in place. Clicks use `Clickable`, keys come from the panel's `KeyDownEvent` (arrows, Enter, Esc,
Backspace), and the controller still goes through `CareerFlow.OnPad` and `MenuFocus`.

**Layout-driven screens** (race HUD `RaceHud`, hand and beats HUD `HandHud`, tips and tutorial `CoachHud`, the qualifying run
`QualiHud`) paint on a `PaintSurface` (`Ui/PaintSurface.cs`). Where everything sits comes from the engine-free, tested
`HudLayout` / `QualiPanel` and must keep matching the harness and the hit tests, so these screens keep saying "fill this
box, write this text here" through `Skin`. Skin now builds:

- shapes (rounded boxes, gradients, outlines, the odds gauge arc, rings, the 8x8 pixel icons, textures such as the CRT
  scanlines and rain) as meshes with `generateVisualContent` / `MeshGenerationContext.Allocate`, one mesh element per layer;
- text as pooled `Label`s at absolute positions (TextCore). Skin measures and wraps text itself from the font's advances,
  so `Width`/`Height` and the drawn lines agree;
- a new layer only when a shape would cover text already drawn, so draw order is kept with few elements.

`PaintSurface` also queues the panel's pointer, wheel and key events as `UiEvent`s (same fields the old handlers read) and
hands them over once a frame in `Dispatch(first, rest)`: tip box and race keys first, then Skin's buttons (a press on a
button belongs to it, as `GUI.Button`'s did), then the hand.

## Panel

One `PanelSettings` for the whole game (`UiRoot.Panel`): one panel unit per screen pixel. The editor bootstrap (Green Flag >
Set Up Project) writes `Resources/GreenFlag/UI/Panel.asset` with a theme that imports Unity's default runtime theme;
without it `UiRoot` makes a theme-less one at run time (every element is styled from code, so it still works). Documents:
`Menus` (order 0, `CareerFlow`), `Race HUD` (order 10, `RaceView`), `Boot info`.

Order of a race frame (`RaceView.LateUpdate`): dispatch events, then paint RaceHud, HandHud, CoachHud. Career frame
(`CareerFlow.LateUpdate`): the menu view updates, or the qualifying surface dispatches and paints.

## Checks

- `sim/GreenFlag.Presentation.Check` compiles the presentation code plus the sim and view packages against the UnityEngine
  2021.3 module reference assemblies (NuGet `UnityEngine.Modules`). Every UI Toolkit call used exists there and in Unity 6.
  CI runs it (`sim.yml`). It cannot run anything.
- Not run in the Unity editor yet. First things to check there:
  1. keys reach the race and the menus (the panel root takes focus; if not, click once in the window);
  2. HUD text sits where the old text did (Skin's line height is the font's `lineHeight / fontSize`, about 1.3);
  3. shape winding: every triangle is wound clockwise on screen; if anything is missing, look at `Batch.Tri`;
  4. the menu scroll and the controller focus ring on a long garage page;
  5. frame time with a full hand (one mesh per layer is rebuilt every frame).
