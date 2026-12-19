# Unity-only features in the browser (board Q193, Q197, Q201, Q205, Q214, Q215)

Conner answered yes on Dec 19 to porting the features that steps Q168 to Q173 built only in Unity/C# back into the
browser prototype (`prototype/green-flag-deck.html`), so the browser build plays the same career. Each port is one
`<script>` block at the end of the file that patches the slice the way earlier steps did, and each follows the C# code
it came from (file names below). Numbers are the C# numbers unless a line says otherwise.

## Tracks, variants and calendars (Q193, `<script id="tracks-js">`)

- Three step-42 stock tracks: Harbor Point (1.5 mi intermediate), Iron Valley (short track), Copper Canyon (road course,
  the C# path). Six variants (`TrackDef.Of/Cond/Reverse/Tag`): Talon Ridge at night, Carver at night, Millbrook night
  sprint (18 laps), Harbor 400 (20 laps), Ridgeback in the wet, Copper Canyon reversed. 13 stock venues in all.
- Track rules (`TrackRules.cs`, `Race.Rules.cs`): the odds by track kind and condition (`RulesOdds`, `CondOdds`), the
  intermediate falloff and road-course aero pace, `CardFit`/`SetupFit` in the deck builder's card score and the tune
  fit, and a rules panel in the garage and deck builder. `BAL.stockRules` (default 1) turns them off.
- The three rotating 10-race stock calendars (`CareerRules.StockCalendars`), one per stock season in turn. An old save
  in the middle of a stock season keeps the old 10-race calendar until the season ends. The calendar shows the tag
  (Night, Wet, Sprint, Long, Reverse).
- Night and rain look: a tint over the track with lamp glow or rain streaks (no new art).
- Not ported: the step 40-41 kart and late model circuits (Bramble Hill, Lakeshore, Granite Falls, Ridgeback late).
  The browser's karts and late models keep their own tracks.

Harness (`sim-harness-v11.js`, 8 races x drafter/bully/gambler per venue, Normal engine preset), average finish:

| Venue | Hands-off | Smart bot | Human bot |
| --- | --- | --- | --- |
| Millbrook | 18.0 | 15.8 | 16.2 |
| Carver | 18.8 | 15.2 | 15.2 |
| Talon Ridge | 17.5 | 10.9 | 12.2 |
| Ridgeback | 18.1 | 13.2 | 13.0 |
| Harbor Point | 19.7 | 14.1 | 14.8 |
| Iron Valley | 19.1 | 16.8 | 16.1 |
| Copper Canyon | 19.0 | 13.1 | 12.3 |
| Talon Ridge night | 18.2 | 9.8 | 10.9 |
| Carver night | 18.3 | 14.6 | 15.2 |
| Millbrook night sprint | 17.6 | 15.4 | 15.0 |
| Harbor 400 | 18.2 | 13.7 | 13.8 |
| Ridgeback wet | 19.8 | 14.6 | 13.7 |
| Copper reversed | 18.4 | 12.6 | 12.8 |

Cards beat hands-off by 2 to 8 places on every venue, with no DNFs. Iron Valley is the tightest (+2.3 to +3.0), as short
tracks were in C#. With the rules off the old four tracks ran smart P13.5/12.7/11.6/12.3 (Millbrook, Carver, Talon,
Ridgeback): the rules cost the smart bot about 1 to 2.5 places on Millbrook and Carver, which is the same direction as C#.

The parity baseline was made with the rules off, so refreshing it now passes `"stockRules":0` ([parity.md](parity.md)).

## Card pool (Q197, `<script id="pool-js">`)

- The 47 new stock cards (`PoolCards.cs`) and 13 new kart cards (`KartPoolCards.cs`), converted from C#, with `kin`
  (the card they count as for track rules) and `narrow` (restart, caution and last-lap cards score −1 in auto decks).
  Thirteen kart-to-stock promotions join the kart card map.
- The 9 signature cards (`StanceDef`): landing one sets a stance for the rest of the race (one signature a race, never
  fails, a neutral result is half), shown under Heat on the HUD. Stances move the odds of other cards, the Heat penalty,
  the tire cost of a miss, tire wear, and Momentum or the tow on a landed card.
- Persona decks are unchanged, so new cards come from reward picks, as in C#.
- `sprint` is true for every stock track (laps ≤ 30), the same as the C# rule.

## Off-track events and stories (Q201, `<script id="events-js">`)

- 3 events → 35: the nine from roadmap step 38 (crew meeting, officials' hearing, fan day, podcast, rival in the garage,
  data night, charity gala, commercial shoot, social media storm), the eleven in `OffTrackMore.cs` (paddock parents in
  karts only, the midweek show in late models only, post-race tech in late models and stock cars) and four three-part
  stories (`OffTrackStories.cs`: the factory call, the documentary, save the home track, bad blood). The C# text was
  converted by script, so every question, answer, DC and effect matches.
- The random schedule (`OffTrack.Plan`): karts 3 to 5 events a season, late models 4 to 6, stock cars 5 to 7, after any
  race but the last. The contract talk takes the slot nearest mid-season and the dinner a random earlier one. A story part
  that is due takes the next open slot; any other slot draws from the events that fit the last race, at most once a
  season (the press can repeat), and an event you've had k times weighs 1/(1+k)^4 as much. The plan is drawn once a
  season and saved with the career (`G.offPlan`).
- Stories (`Stories.cs`): one at a time, each once a career; part scores are crit +2 to fumble −2; later parts add +1 or
  −1 to every check from the score so far and ask a different question; walking away ends the story; the next part is
  due 2 or 3 races later (into next season if needed). The driver sheet lists your stories.
- Off-track money is written at stock car pay and now scales with the series (`MoneyFx`: karts 0.375x, late models 0.75x,
  rounded to $50), the slice's three events included.
- The rival in the garage is `rgarage` in the browser (`rival` was already the rivals' inbox reply).
- The older checks that expect the press after race 1 set `window.__gfdOffFixed`, which keeps the slice's fixed
  schedule for them.

A 40-race career (human bot, `career-sim.js`) met 14 different events and finished two stories.

## Stock car playoff (Q205, `<script id="playoffs-js">`)

`Playoffs.cs`: in a stock car season of more than 5 races, the top 8 after the cut (three races from the end, race 7 of
10), race winners first, make the Chase on 100 playoff points, +2 per seed below 8th and +5 per regular-season win. Races
8 and 9 are the round of 8 (points as usual, a win locks you in), then the top 4 are the Championship 4 and the best of
them in the finale is the champion. The standings put the playoff on top (so the season rank, sponsor goals and offers
follow it), the garage and reward page show where you stand, the race HUD shows a Championship 4 box in the finale,
and the title purse is paid at season end (40,000 / 12,000 / 5,000 x ECON stock 0.4).

## Fast race weekends and skip (Q214, Q215, `<script id="fast-js">`)

- Fast weekends (off by default; title screen More options, "Race weekends"; the garage's "Fast weekends" button any
  time): one Go racing signs the best sponsor offer (a renewal first, then the most per race), has the crew build the
  deck (or keeps yours and fixes it, "Keep my deck"), sims a tidy qualifying lap (the QualiBot "avg" run) and starts the
  race. Tonight's event still comes first. The browser has no separate weekend screen: the garage is the weekend screen,
  and its Go racing does the prep.
- Skip to the next battle (`Race.Skip.cs`): stock cars and late models, never karts. A key above the pit module or **K**.
  On green it needs nobody within 1.0 s ahead or behind, no risky crew call, no wreck ahead, no card in play, not in the
  pits and not on the white flag lap; it runs at 16x with no slow-mo and no beat pauses, presses PIT on the crew chief's
  plan lap, and stops at a battle, a caution, a risky call, a wreck ahead, the white flag, pit road or after 90 s. Under
  caution it reads "Skip to the restart" and runs with the call on the board. Pressing it again or playing a card takes
  over, and a "Back to racing" toast says why it stopped.
- Q215: "Skip qualifying" in the garage path now sims a tidy average lap (the same driver as fast weekends) instead of
  gridding you by car ratings.

## Rules from PR #52 (Q209, Q186, Q181, `<script id="ladder2-js">`)

The board-answers thread changed these in Unity/C# (PR #52); the browser follows so both builds play the same ladder.

- **Q209:** kart seasons are 8 races and late model seasons 10 (the browser repeats its own two kart and three late
  tracks; C# runs every circuit twice on rotating calendars), and late models take three seasons before the stock car
  offers open (`LADDER.min.late = 3`). Off-track nights: karts 4 to 6, late models 5 to 7 (stock 5 to 7).
- **Q186:** the fallback ride now also goes late models → the smallest stock car team (rating 3), once the step-up offers
  are open and none came. No signing bonus.
- **Q181:** a test day at the next track, in the garage shop, once car, driver coaching and crew are all at 10: 25x the
  series' base pay ($3,750 karts, $6,250 late models, $10,000 stock cars), every card reads +4 in that race ("Test day" in
  the card math), one race only (a retried race keeps it).

## Checks

- `prototype/harness/port-smoke.js` (CI, prototype.yml): the 9 new venues race to the flag, rules text, the calendars
  rotate, the pool registers, event counts per series, the contract and dinner slots, series-only events, money by
  series, a story's part 2 with its carry-over line, the playoff cut, Championship 4, champion and purse, skips in a
  stock race (none in karts), one-press fast weekend through the real screens and the tidy quali skip.
- Every existing prototype check passes. `promo-smoke.js` now expects 8-race kart and 10-race late seasons and a third late season before the stock offers.
  `driver-smoke.js` keeps the fixed schedule (`__gfdOffFixed`), `promo-smoke.js`
  expects the first stock calendar, `season-smoke.js` takes the title purse out of its "sponsor walked" money check.
- `career-sim.js` rows now carry the playoff line and the event before each race, and the last row the cards collected,
  events met and stories.
