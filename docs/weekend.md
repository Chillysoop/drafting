# Fast race weekends and the skip (board Q173)

Launch review (Dec 12): before most races a player clicks through 6 to 8 screens (sponsor, off-track event, garage tabs,
deck builder, qualifying, Crew HQ, rivals), and a stock race has long quiet stretches where a careful player plays about 12
cards in 8 minutes. Conner answered yes on Dec 16 to "Add a race weekend fast path (auto deck, auto qualifying, one Go
Racing button) and a skip-to-next-battle button in quiet stock stretches". Ported to the browser on Dec 19 (board Q214, Q215): see [browser-port.md](browser-port.md).

## Fast race weekends

A per-career setting, **off by default** (title screen, More options, "Race weekends"; or the garage's "Fast weekends"
button at any time). It is saved with the career (save format 14, `Career.Fast`, `Career.FastOwnDeck`).

With it on, the menus rest on one **race weekend** screen (`CareerScreen.Weekend`, `CareerMenu.Weekend.cs`) instead of
the garage: the track, laps and variant, expected finish, points and the playoff line, the sponsor and its goal, the track
rules, what Go racing will do, anything that waits for your answer (tonight's event, a rival team's offer for your crew,
rivals' messages), the race objectives and the top 5. One **Go racing** (`fast.go`, `Career.FastPrep`):

1. signs the best sponsor offer if the season has none (a renewal first, then the most per race; the menu bot's pick),
2. has the crew build the race deck for the track (`DeckRules.Auto`), or with "Keep my deck" races yours and only fixes a
   rule it breaks,
3. qualifies with a tidy, average run (the `QualiBot` "avg" driver, seeded from the career), not the garage's "Skip: sim an
   average lap" (grid by car ratings), so fast weekends don't cost places a race. Since board Q215 the garage's
   "Skip" uses the same tidy run (`Career.TidyQuali`); only giving up halfway through a run grids you by car ratings,
4. starts the race. The retry snapshot is taken after the prep, so a retried race keeps its deck and grid.

Off-track events and a rival team's offer for your crew still block Go racing: they are story choices, not prep. The
garage, deck builder, your own qualifying run ("Run qualifying yourself"), driver sheet, Crew HQ and rivals are one press
away, and each goes back to the weekend screen. B / Esc in the garage goes back to the weekend.

## Skip to the next battle

`Race.Skip.cs` (`SkipRules`), `PlayDesk.Skip()`, the HUD key above the pit module, **K** on the keyboard, the **right stick
click** on a pad (RS / R3 / R stick). Stock cars and late models only; karts never skip.

- **On green**, the key shows when nobody is within 1.0 s ahead or behind you (same lap, on track, not in the pits), there
  is no risky crew call, no Evade card, no card in play, you're not on pit road and it isn't the white flag lap. The race
  fast-forwards at 16x (the speed buttons only stack when they're faster) with no slow-mo and no draw-beat pauses. It
  stops at the first battle, a caution, a risky crew call, a wreck ahead, the white flag, or after 90 s of race time, and a
  "Back to racing" toast says why. If the crew chief's pit plan lap comes up, the skip presses PIT for you and stops at
  pit road, so you still play the stop.
- **Under caution** the same key reads "Skip to the restart": it goes with the pit call on the board (the crew chief's
  unless you changed it) and runs to the restart, or stops at pit road if the call is a stop.
- Pressing it again, picking a card, going for a card or pausing takes over.
- The sim runs exactly as it would: you just play no cards while it skips. A hands-off race is the same race, tick for
  tick, with or without skips (tested).

## Numbers (harness `weekend 8 61 8`)

| Series | Bot | Race time skipped | Real time saved a race (1x) | Finish with skips vs without |
| --- | --- | --- | --- | --- |
| Stock cars | smart | 147 s (30%) | 2.3 min | +0.5 places |
| Stock cars | human | 143 s (29%) | 2.2 min, plus 4 beat pauses | +0.1 |
| Late models | smart | 102 s (23%) | 1.6 min | +0.7 |
| Late models | human | 91 s (21%) | 1.4 min, plus 2 beat pauses | +0.1 |

Green-only skips with a 2-lap end rule saved about 1 minute a stock race; caution laps after the pit call are most of the rest.
Skipping costs a little because you play no cards in the quiet (Reel Them In is the main one you miss).

Fast weekends (8 careers of 8 races, MenuBot): presses a race 16.6 to 12.3 (drafter) and 16.8 to 12.7 (brawler). The prep
alone goes from 6 presses (deck, auto-build, done, Go racing, start the run, Go racing) to 1. Average finish is level with
the garage path (drafter P10.7 vs P10.5, brawler P7.3 vs P7.3). With the old skip-lap qualifying it was 1 to 3 places worse.

Both are opt-in and shorten real play time, so they pull against the 10 to 15 hour goal to the premier series (board Q209).
A careful player who uses neither plays the same game as before.

## Checks

- `WeekendTests.cs`: no skips in karts, before the green or on the white flag lap; a skip never starts in a battle; green
  skips end at a battle or within 90 s; caution skips run to the restart or the stop; the plan-lap PIT press; a hands-off
  race is unchanged by skipping; the HUD key, K, the right stick, take over on a card pick, no beat pauses while skipping;
  fast weekends off by default and on the title screen, one Go racing signs, builds, qualifies and starts, keep my deck,
  events still wait, the garage round trip and switching off, your own qualifying run, save and load, v13 saves read as
  off, the menu bot needs fewer presses.
- Harness `weekend N seed races` (CI runs `weekend 2 61 6`): the table above, PASS when skips save time in both series and
  every fast career runs all its races with fewer presses a race.
- Save format 14 (`MigrateV13`), samples `v14-*` including `v14-drafter-fast-weekend`. The fixture generator's late model
  rivals sample now runs 14 races (board Q172 made the kart rung two seasons).

## Not verified

Not run in a Unity editor. The skip key and its drawing (`HandHud.SkipKey`) and the right stick read in `PadReader` are
written against the Unity API but not compiled here; the weekend screen draws through the same `MenuHud` as every page.
