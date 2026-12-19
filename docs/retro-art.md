# Retro art, batch 1: the race (roadmap step 45, board Q167)

Board Q167 (Dec 16) unbenched the art. The look itself was settled by the step 11 answers: Q37 was **no** to 16-bit pixel, with
the note "how feasible is it to do a toggle between clean and 90s broadcast aesthetic permanently?", and Q38 was **yes** to the
TV broadcast layer over the chosen look. So the game keeps the **Clean** art, and the **90s TV broadcast** is a lasting
on/off layer over it, on by default. Board Q187 asks Conner to confirm that reading.

This batch is the race itself: the cars, the tracks and the broadcast layer. Menus, card faces and the HUD's own art come with
the UI Toolkit move (board Q174); the HUD only takes the broadcast colours here.

## What is drawn

All of it is generated in code from the sim's data, in the engine-free view package (`game/Packages/com.greenflag.view/Runtime/Art`),
so every track and car (and any added later) gets the art with no hand-made files, and CI can render it.

| File | What it makes |
|---|---|
| `ArtTex.cs` | Small RGBA images painted in code (rectangles, polygons, grain, a 5x7 pixel font for numbers and boards). Row 0 is the bottom row, as in the engine's textures. |
| `ArtMesh.cs` | Meshes in metres with normals, texture coordinates and vertex colours; ribbons along the track, walls, fans, boxes. |
| `CarArt.cs` | Low-poly bodies lofted from cross-sections for the **stock car** (spoiler, splitter), **late model** (boxier, tall spoiler), **kart** (tray, nose cone, side pods, driver) and **pace car**; ten-spoke drum wheels. Ten team designs (swoosh, two-tone, hood block, twin stripes, door slash, front fade, checkers, pinstripes, big hood, chevrons) over the slice's team colours, each with a made-up sponsor; numbers on both doors, the roof (readable from the chase camera), nose and tail; contingency decals, painted lights and grille. One 1024 x 512 sheet per car. |
| `TrackArt.cs` | Mown grass, grained asphalt with a rubbered groove, a white line by the wall and a double yellow line inside, the apron, pit road with stall boxes, the pit wall and a crew cart per team, the SAFER barrier with sponsor boards, a cut-out catch fence, grandstands full of fans with a canopy, the flag stand over the start/finish line, light towers, red and white kerbs through road course and kart corners, pines round the outside, and the track's name in the oval infields. |
| `Broadcast.cs` | The TV layer: scanlines (a dark line every third pixel row), the corner vignette, the red LIVE bug and the glossy blue panel and red plate colours from the slice's `look-tv`. `PrefKey` and `DefaultOn` (true, board Q38). |

`Look.cs` now has two looks, `Clean` and `Tv` (`Broadcast = true`, the slice's TV palette). `Looks.Default` follows the saved setting
in the engine (`RaceView.BroadcastSetting`, PlayerPrefs `gf.broadcast`).

## In Unity

- `Resources/GreenFlag/Art.shader`: texture x vertex colour x tint, lit by one sun and a flat ambient that `RaceView` sets as shader
  globals (`Kit.SetArtLight`). Double-sided, alpha-tested where an image has holes (the fence). It is the same sum the preview
  renderer uses, so the approval shots match the game closely. No shadows on the art in this batch.
- `Kit.ToMesh`, `Kit.Tex`, `Kit.ArtMat`, `Kit.Part` turn the art into meshes, textures and materials (cached, cleared on a rebuild).
- `TrackBuilder` builds the track from `TrackArt`. `CarRig` builds each car from `CarArt` for the race's car kind (wheels on the
  ground, the body on the step 30 sprung pivot); a wrecked car is tinted grey; brake lights glow only while braking (the tail lights
  are painted on). Damage, glow and streaks are as before.
- `RaceHud` draws the broadcast layer: scanlines and vignette over the 3D view and under the HUD, the LIVE bug at the top centre, and
  `Skin.Glossy` turns the dash modules glossy blue with red plates while the layer is on. The top bar shows **TV look: On/Off** (L).
- The title's **More options** has a **Race look** chip for the same switch (`CareerMenu.BroadcastOn`, saved through `CareerFlow`).

Not run in a Unity editor yet: the presentation code compiles against the UnityEngine 2021.3.33 module stubs, and the shader has not
been compiled by Unity. First thing to check in the editor: the art shader compiles under URP, and colours in linear space.

## Looking at it without Unity

`dotnet run --project sim/GreenFlag.Harness -c Release -- art out 1280 720` renders, with a small software renderer
(`sim/GreenFlag.Harness/Raster.cs`): a livery line-up of all ten teams in all three car kinds, a close-up, the stock livery sheet,
and race shots from the follow and wide cameras on Carver, Millbrook, Ridgeback, Hollow Creek, Cedar Bowl and Crossroads with the
broadcast layer (Carver and Ridgeback also in Clean). The HUD is not in these shots. CI uploads them with the race view frames.
Tests: `sim/GreenFlag.Sim.Tests/ArtTests.cs`.
