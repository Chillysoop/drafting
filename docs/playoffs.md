# Stock car playoff (board Q171)

The launch review (Dec 12) found that after promotion every premier season was the same 10 races with no climax. Board Q171 (answered yes) asked for playoffs or a title-decider finale. This is both: a short Chase that ends in a winner-take-all finale. Stock cars only; karts and late models keep their points title. Ported to the browser on Dec 19 (board Q205): see [browser-port.md](browser-port.md).

## Format (10-race season)

| Races | Stage | What happens |
|---|---|---|
| 1-7 | Regular season | Points as before (40 a win, 35 for 2nd, one less per place). |
| after 7 | The cut | The top 8 in points make the **Chase**, race winners first: a winner outside the top 8 takes the place of the lowest winless car. Seeds follow the points table. Each Chase car restarts on playoff points: 100 + 2 per seed below 8th (1st seed 114) + 5 per regular season win. |
| 8-9 | Round of 8 | Chase cars add race points to their playoff points. A win locks you into the finale. After race 9 the top 4 (winners first) are the **Championship 4**. |
| 10 | Finale | The best finisher of the Championship 4 is the champion. Points don't count. |

Everyone else keeps racing: the standings show the Championship 4 first, then the rest of the Chase on playoff points, then the field on season points. So the final standings run champion, the other three, 5th to 8th from the Chase, then 9th on down. Every rule that reads your points position (sponsor goals like "top 5 in points", sponsor offers, better-team offers, the class of rivals' titles) uses this order.

The cut is `SeasonLength - 3`, so a longer calendar keeps a 3-race playoff. `PlayoffRules.On = false` turns it off (tuning).

## Title purse

Paid at the season end, at stock car pay (x0.4): champion $16,000, the other Championship 4 drivers $4,800, the rest of the Chase $2,000. Shown on the season-end screen.

## Where it shows

- **Garage**, next race section: where you stand against the cut ("P9 in points, 6 below the cut, 2 races to the cut"), in the round of 8 ("3rd on playoff points, 12 above the cut, 1 race to go"), or before the finale ("beat Kane, Ortiz and Webb to the line and the title is yours").
- **Standings**: Chase cars show playoff points; the Championship 4 and the champion are gold.
- **Reward screen**: one line after the cut, each round of 8 race and the finale (made the Chase as the 3rd seed, locked in, eliminated, champion).
- **Season-end screen**: "Champion!" only if you won the finale; the sub-line names where the title was decided.
- **Race HUD (finale only)**: a CHAMPIONSHIP 4 box under the pylon with the four cars in running order; the gold row holds the title as they run. A banner ("TITLE: YOU HOLD IT" / "TITLE: KANE HOLDS IT") and a booth line when the title changes hands on track, at most once every 6 s. View model: `GreenFlag.View.TitleBox`, `RaceDriver.TitleHolder`; drawn by `RaceHud.TitleBoxDraw`. Not yet run in the Unity editor.

## Code

- `Career/Playoffs.cs`: `PlayoffRules`, the `Playoff` state, `Career.ScorePlayoff` (called from `ScoreSeason` after each race's points), the standings order, the garage line and `TitleWatch`.
- `RaceSetup.TitleIds` / `Race.TitleIds`: the four the HUD watches. The sim never reads them, so parity and race results are unchanged.
- Save format 13 (`Career.MigrateV12`): `playoff` in the career, `po` on race reports, playoff fields on standings rows and the season review. A format 12 save in a stock season already past the cut finishes that season as a points title; the next season has the playoff. Samples: `v13-drafter-playoff-round-of-8`, `v13-bully-playoff-finale-next`.

## Checks

- `PlayoffTests` (7 tests): chase picking with winners, a whole season through the cut, round and finale, purse, standings, save round trip, the off switch, the title box.
- Harness `playoffs [n] [seasons] [seed] [normal,hard] [style]` (in CI as `playoffs 3 3 61`): stock careers through the menus. Targets: every season crowns a Championship 4 driver who tops the final table; the champion is not the points leader in 15-75% of seasons; seeds 1-4 win at least half the titles.

Results, `playoffs 6 4 61 normal,hard smart` (careful bot, 120 seasons each):

| | Made the Chase | Championship 4 | Titles | Points title would have been | Champion not the points leader |
|---|---|---|---|---|---|
| Normal | 73% | 51% | 20% | 16% | 52% |
| Hard | 52% | 35% | 12% | 8% | 45% |

Titles by seed (Normal): 1st 46, 2nd 29, 3rd 18, 4th 13, 5th-8th 14. The points leader made the Championship 4 every time (the seed bonus plus a round of 8 is hard to fall out of from the top).
