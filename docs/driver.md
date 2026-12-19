# Driver sheet and off-track events (roadmap step 38)

Between races your driver talks to the press, sponsors, owners, officials and fans. Each answer is a d20 check, and every number in the check is shown before you commit: each bonus with its source, the DC and what raised it, advantage or disadvantage and why, the roll you need, and the exact odds of each result. The rules are ported from the browser slice (v47: `driver-sheet`), plus 9 new events.

## The sim: `game/Packages/com.greenflag.sim/Runtime/Career/`

- `Driver.cs`: the sheet (six attributes, two proficient skills, level, XP, points to spend, Hype, Fans, Respect, the image map and a log of the last 8 checks) and `DriverRules`:
  - **Backgrounds**: Short-Track Hero, Rich Kid, Dirt Grinder, Former Crew Member and Sim Racer. Each has starting attributes, two proficiencies, one trait and one flaw. You pick one on the title screen, and the default comes from your race persona.
  - **Checks**: d20 + attribute mod (floor((score−10)/2)) + proficiency (+2) + image (+1 on your image's two favored skills) + lean (+1 more on a signature answer when you lean all the way in) + trait and flaw lines. You roll against DC = base + context lines (for example a bad finish or a promotion talk). A natural 20 is a critical and a natural 1 is a fumble. Total ≥ DC is a success, missing by 1 to 4 is mixed, and anything lower is a failure. Advantage and disadvantage cancel. The odds are exact, not simulated.
  - **Results** (`OffTrack.TierFx`): a critical doubles the success and adds 1 Hype. Mixed gives the success with the event's cost. A fumble is a failure plus the event's fumble.
  - **Image**: each answer's tone moves you on a ±10 map (Humble ↔ Cocky, Professional ↔ Showman). An image needs at least 2 on both axes, and 5 is a full lean. The images are Cocky Rookie, Humble Champion, Fan Favorite and Cold Assassin.
  - **XP and levels**: 25 XP per race, 30 for a check you make and 20 for one you miss. Level n needs 100×n XP. Each level gives a point that raises an attribute (Grit and Wits feed the race persona's stats).
  - **Hype**: up to 3. You earn it from a ×4 combo or a big finish, and you spend it to reroll a check (keeping the better die).
  - **Momentum**: some answers promise up to 3 Momentum for the next race. It goes into `PlayerLoadout.DriverMom`, and the race starts with that much more.
- `OffTrack.cs`: the first 12 events. Press scrum, Sponsor dinner and Contract talk come from the slice. Crew meeting, Officials' hearing, Fan day, Podcast interview, Rival in the garage, Data night, Charity gala, Commercial shoot and Social media storm came with step 38. Each event has 1 to 3 rounds of 2 to 4 answers, a walk-away option with a known cost, a mixed cost and a fumble. Your image adds its own signature answer. Board Q170 added 23 more (35 in all, see below).
- `Career.Driver.cs`:
  - The career side: rolling the event after each race, choosing, rerolling, walking away, applying effects with clamps, contract clauses, and the season-end **negotiation**.
  - Negotiation is a Negotiate check against DC 10 + team rating/2 (+1 for a promotion). It scales the offer's salary by 1.3 / 1.15 / 1 / 0.9 / 0.8 by result.
  - Money from events scales with the series' pay. A $1,500 stock-car fine is smaller in karts. Amounts are rounded to $50.
  - Rolls are seeded from the race seed, the event, the round and the attempt. Quitting and reloading can't reroll, and every answer to the same question sees the same dice.
- Saves: format 3 (`Career.DriverSave.cs`) adds the driver, the pending event and contract clauses. Only the dice are saved, and the math is rebuilt on load. Format 2 saves migrate: they get the background of their persona, their grit and wits, and no pending event.

## More events, stories and a random schedule (board Q170)

Ported to the browser on Dec 19 (board Q201): see [browser-port.md](browser-port.md).

- **35 events** (`OffTrack.cs`, `OffTrackMore.cs`, `OffTrackStories.cs`). The 11 new one-night events: Paddock parents (karts only), Post-race tech (late models and stock), Midweek show (late models only), Teammate tension (only with a teammate), Contest winner, Morning radio, The engineer's wild idea, Breakfast with a legend, Sim racing stream, Merch design meeting and Rain delay. `EventDef.Only` limits an event to some series. Each series can draw from at least 28.
- **Stories** (`Stories.cs`, `OffTrackStories.cs`): four three-part stories, 12 events.
  - *The factory call* (late models and stock): a car maker's scout, a day at their tech center, their offer (factory parts as a +1 car clause, or a bonus).
  - *The documentary*: the pitch, a bad day on camera, premiere night.
  - *Save the home track*: Dutch Creek Speedway is closing; the fundraiser, the council vote, the big night.
  - *Bad blood*: the rival from the race that opened it; the parking lot, the drivers' meeting, settling it at the banquet.
  - The opener is drawn like any event, only while no other story is running, and each story comes once a career. Later parts are never drawn: each comes 2 or 3 races after the last (`StoryDef.GapLo/GapHi`), at the next open off-track night, into next season if it must, and before a drawn event.
  - Each part scores its checks (critical +2, success +1, mixed 0, failure −1, fumble −2). Later parts add a labeled line to every check: +1 when the story so far is above 0, −1 when below (`StoryRules.SoFar`), and their question changes with how it's gone. Walking away from a part ends the story.
  - `Career.Stories` keeps every story you've started (running and finished). The event page names the story and part; the driver sheet lists each story and where it stands.
- **Random schedule** (`OffTrack.Plan`): each season draws how many events it gets (karts 4 to 6, late models 5 to 7, stock cars 5 to 7; one more in karts and late models since board Q209 made their seasons longer) and after which races (any of race 1 to the second-to-last). The contract talk takes the slot nearest mid-season and the dinner a random earlier one (no sponsor: that slot is drawn instead). The press is no longer fixed after race 1; it is drawn like the rest and can still repeat. The plan comes from the career's seed and the season, so it is never saved and a reload can't change it.
- The draw favors events you haven't had: an event you've had n times in your career weighs 1/(n + 1) (`Career.EventsSeen`).
- Harness `events [n] [races] [seed]` (in CI): bot careers through the menus; prints nights per season, different events per career, stories and the gaps between their parts, and fails on a missed target.
- Saves: format 12 adds `stories` and `eventsSeen` (`MigrateV11`: no stories, this season's events count as seen). A season under way follows the new schedule from its next race.

## Screens: `CareerMenu.Driver.cs` (engine-free)

- **Garage**: a panel for the waiting event (you can't start the next race until it's done or walked away from), plus a Driver sheet button.
- **Event page**: the question, then one card per answer listing the full math and what Success, Mixed and Failure change, then "Say it". After the roll it shows both dice, each line again, the result and what changed, plus a hint saying how close it was.
- **Driver sheet**: attributes with their mods, the skills with their totals, the background's trait and flaw, the image map, level and XP, and the check log. Points are spent here.
- **Reward page**: race XP, Hype earned and the Momentum promised. **Season end**: a Negotiate button on each offer with its odds.
- The Unity IMGUI `MenuHud` draws these pages like the others. They have **not been run in a Unity editor yet**.

## Tests

`DriverTests.cs` and `StoryTests.cs`. `EveryEventShowsItsMathInFull` walks all 35 events (story parts with the story ahead, behind and even) in 3 contexts with 5 images. For every answer it checks:
- that each line, the DC, advantage or disadvantage, the roll needed and the odds are shown on the page;
- that every result row matches the effects;
- that a forced roll's shown math adds up and its effects are applied.

Other tests cover:
- the odds against brute force, mods, tiers, traits, the image map, levels, and race XP, Hype and Momentum;
- determinism and reload, Hype rerolls, walking away, and contract talks and clauses;
- money scaling, clamps, help text, season slots, negotiation, and the v2 migration.

`MenuBot` plays events and negotiations, so the career and save harness runs cover them too.
