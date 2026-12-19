# Track variants: 13 premier venues (board Q168)

Board Q168 (Dec 16, yes): add track variants (night, rain, reversed, short/long) so the stock car seasons reach about 12 venues
instead of lapping the same 7. This adds six variants of the premier tracks, so the series now has **13 venues**, and the premier
season rotates through three calendars so back-to-back seasons are different.

## The six variants: `Data/TrackDef.cs`

A variant is its base track (`TrackDef.Of`) with different conditions (`Cond`: Day, Night, Rain), direction (`Reverse`) or
length. It keeps its base track's kind and rules (step 42), shows a short tag on the calendar (`Tag`) and a line in the garage on
what changes (`VariantText`). Variants go on the end of `Tracks.All`, so the browser harness's track indexes still match.

| Venue | Base | Tag | What changes | Deck minimum |
|---|---|---|---|---|
| **Talon Ridge Twilight 400** (`talonn`) | Talon Ridge | Night | Cool track: tire wear 0.6 → 0.45, draft pull 0.030 → 0.033. | 3 Drafting |
| **Carver Under the Lights** (`carvern`) | Carver | Night | Tire wear 1.0 → 0.8, so a long run is less of an edge than in the day. | 2 Passing |
| **Millbrook Saturday Night** (`milln`) | Millbrook | Sprint | Night, 18 laps (24) on one tank, no pit stop, contact 1.45, draw beats on both straights. | 2 Defending |
| **Harbor Point 400** (`harborl`) | Harbor Point | Long | 20 laps (16) with an 8-lap fuel window: two stops and a tire race. | 3 Car |
| **Ridgeback in the Wet** (`ridgew`) | Ridgeback | Wet | Rain: laps 48 s (42), 9 laps, rain tires (wear 0.5), handling counts double (`HandlingW` 2.0), no tow in the spray, more AI spins (`AiWreckK` 1.3). | 2 Defending |
| **Copper Canyon Reverse** (`copperr`) | Copper Canyon | Reverse | The layout run backwards (`TrackDef.Reversed`): the long straight now ends in the chicane, and the hairpin comes off a short straight. Beats at turns 3, 7 and 9. | 2 Passing |

Rain is road courses only (ovals don't race in the rain), and the conditions are fixed for the race (no weather changes mid-race).

## Condition rules: `Race/Race.Rules.cs` (`CondOdds`)

On top of the kind's rules, tagged `rules` on the card like the rest:

| Conditions | Reads |
|---|---|
| Night | Passing +4 ("Cool track grips"); Push to the Limit and Hot Laps +6; Save the Tires −8 ("Tires last at night anyway"). |
| Rain | Drafting −10 ("Spray: no tow"); Risk cards, Dive Bomb, Push to the Limit and Hot Laps −10 ("Standing water"); Save the Tires −8; Block +6; Evade +8. |

The garage's next-race panel and the deck builder show the conditions after the kind's rules (`TrackRules.Text(TrackDef)`), and the
deck builder's fit sort and Auto-build weigh them (`TrackRules.CardFit(TrackDef, card)`; a loose setup costs more in the rain,
`SetupFit`). `DeckRules.ShortName` adds the tag ("Carver Night", "Copper Reverse"), so the last-deck button and the deck rules
tell the variant from its base track.

## The calendars: `CareerRules.StockCalendars`

Three ten-race calendars, used in turn by your stock season (`Career.SeriesSeason`: 1, 2, 3, then 1 again). Each keeps step 42's
mix (two superspeedway races, three intermediates, three short tracks, two road courses, board Q35) with no venue twice, and all 13
venues have come up by the end of your second stock season.

| Season | Calendar |
|---|---|
| 1, 4, ... | Talon Ridge, Carver, Millbrook, Ridgeback, Harbor Point, Ironside, Talon Twilight (night), Copper Canyon, Millbrook Saturday Night, Carver Under the Lights (finale) |
| 2, 5, ... | Talon Twilight, Harbor Point, Ironside, Ridgeback Wet, Carver Under the Lights, Millbrook Saturday Night, Talon Ridge, Copper Reverse, Millbrook, Harbor Point 400 (finale) |
| 3, 6, ... | Talon Ridge, Carver Under the Lights, Millbrook Saturday Night, Copper Canyon, Harbor Point 400, Millbrook, Talon Twilight, Ridgeback Wet, Ironside, Carver (finale) |

`CareerRules.Venues(Series.Stock)` lists all 13. A season under way keeps the calendar it started with (the save already stores it),
so the save format doesn't change. The garage has a new **Season calendar** panel (right column) that lists the races with their
tags, which is next, and your finishes so far.

## Art: `com.greenflag.view/Runtime/Art/TrackSky.cs`

The variants use the step 45 art of their base track. `TrackSky.For(track, look)` gives the light for the race, read by both
`RaceView` (sun rotation, colour and intensity, the ambient, the sky) and the preview renderer:

- **Night**: a near-black sky, a low blue ambient and white floodlight from high overhead. The lamp faces on the light towers are
  unlit, so they glow, and the grass and trees beyond the track fall into the dark (`TrackArt.NightTextures`).
- **Rain**: a grey overcast sky and a soft sun. The asphalt and apron are darker with shiny streaks and small puddles, the grass is
  soaked (`TrackArt.WetTextures`), and rain streaks fall over the view (`RainLayer.Streaks`, drawn by `RaceHud` under the broadcast
  layer and the HUD).
- **Reverse**: `TrackLayout` sets off the other way round, so the reversed layout lands on the same ground as the forward one and the
  venue looks the same, with the field driving the other way. The wide camera now backs off in 5% steps if any wall or pit road
  point would be out of frame (tracks that already fit don't move).

`Kit.SetArtLight` now passes the light's colour, not only its intensity. Preview shots: harness `art` renders follow and wide
shots of all six variants; they are in project files `design/track-variants/` (contact-sheet.png has all twelve).

## Checks

- 776 tests (`TrackVariantTests`: 13 venues, variant data, calendars and rotation, the reversed layout closes and moves the
  long straight to the chicane, night and rain reads, garage text, every variant races to the flag; `StockSeriesTests` checks all
  three calendars).
- `stockseason 10 3 61` now runs on all 13 venues: **all 29 targets pass** (about 18 minutes on this container). Careful play vs
  expected on the variants: Talon Twilight +7.1, Carver night +3.3, Millbrook sprint +1.4 (after giving it draws on both straights; +1.6 before), Harbor 400 +4.2, Ridgeback Wet +3.0,
  Copper Reverse +7.4. Each kind still has its own best deck (draft by 7.8, long run by 1.4, bumper by 3.4, braking zones by 1.6),
  and the right deck matters more on some variants: the bumper deck is +6.1 at the sprint (Millbrook +4.7), the braking zones deck
  +5.4 in the wet with every other deck under +3.1. Season 1 through the menus: average finish P10.5, 6.7% wins, 60% of careers in
  the top 10.
- Presentation code compiles against the UnityEngine 2021.3.33 module stubs.

## Not verified / watch

- Not run in a Unity editor: the night light and rain layer are only seen in the software preview.
- At the Millbrook sprint the persona decks don't beat hands-off (+1.4 vs +1.7, seeds 61); only the short track deck
  does well there. It is on the Decision Board.
- The reversed layout puts the grandstand and pit road on the other side of the front straight (the art follows the driving line).
- The browser slice still has its 4 stock tracks; the variants are in the Unity build only. It is on the Decision Board.
