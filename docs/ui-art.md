# UI art batch 2: menus, card faces and HUD (board Q189 / Q218)

Batch 2 of the art pass, built on the UI Toolkit screens from PR #49 ([ui-toolkit.md](ui-toolkit.md)).
Batch 1 (cars, tracks, the TV look) is in [retro-art.md](retro-art.md).

## Look

Two themes that follow the saved race look switch (board Q187, `Skin.Glossy`, PlayerPrefs `gf.broadcast`, on by default):

- **Broadcast**: 90s TV graphics. Glossy blue panels with cut corners, red slanted name plates with a glint, an amber LCD,
  a studio backdrop with a checkered flag behind the menus.
- **Clean**: the same shapes in dark slate with yellow plates.

The menus switch with the race look too (CareerMenu.BroadcastOn).

## Code

- `com.greenflag.view/Runtime/Art/UiArt.cs` (engine-free, tested in `UiArtTests`). It paints every piece in code: a float canvas,
  4x4 supersampling and inside-test shapes. Pieces are cached by key. Each one returns a `Slice9`: an `ArtTex` plus 9-slice
  borders at `UiArt.D` = 2 texels per screen pixel.
  - `Panel` (with `tall` for big boxes, so the gloss stays in the top slice), `Plate`, `Button` (one per `UiButton`, in `Skin.B` order), `Lcd`
  - `CardFace(family colour, CardRim)`: rims are Common, Uncommon (silver), Rare (gold + star), Signature (holo + star) and Special
  - textures that aren't sliced: `Backdrop`, `Checker`, `FlagMark`, `Dial`, `GaugeFace`, `CarTop` (white, tinted with the car colour), `Bar`
- HUD (`Skin.cs`): `Skin.Slice` draws a Slice9 as nine textured quads through PaintSurface. `Skin.Art` draws a plain texture.
  Module, PlateTab, LcdBox, ButtonFace and PanelBox all use the art now. `Skin.TextFit` shrinks text, then cuts it with an ellipsis.
- Cards (`HandHud.Card`): painted face, family tile, odds number with a drop shadow. The rules text fits above the footer; the tooltip still shows all of it.
- Race HUD (`RaceHud`): keys, flag banners, booth, pylon (gold P1 tile), car tags (only the nearest 6, plus YOU).
- Menus (`MenuView`): the art is the element's `backgroundImage` with `unitySlice*` (and `unitySliceScale` on Unity 6).
  Section titles sit on plates, and the bank is on an LCD.

## Preview without the editor: `sim/GreenFlag.UiShots`

This tool compiles the real Presentation files (Skin, PaintSurface, HandHud, RaceHud, CoachHud, QualiHud, MenuView)
against a small shim of UnityEngine and UI Toolkit. It writes each screen as an HTML page: elements as flex divs, meshes as PNGs,
labels in the game's fonts, all over a software render of the race.

```
dotnet build sim/GreenFlag.UiShots -c Release
dotnet run --project sim/GreenFlag.UiShots -c Release --no-build -- hud carver 61 out tv     # or: clean
dotnet run --project sim/GreenFlag.UiShots -c Release --no-build -- menus drafter 3 out
node sim/GreenFlag.UiShots/shoot.js out                                                     # PNGs (Playwright)
```

CI builds the pages in every sim run, in the `race-view-frames` artifact, folder `ui`.
The shim is an approximation: the editor's text placement, flex details and filtering will differ a little.

## Not checked yet

None of this has run in the Unity editor. Check these first:
- whether 9-slice backgrounds and `unitySliceScale` look right
- texture filtering on the painted art
- text vertical placement on the plates
- frame time with the card faces, which are 272x392 textures, one per family and rim, cached
