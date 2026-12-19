# Two seasons per rung (board Q172)

Launch review (Dec 12): a careful player reached stock cars by race 15, about 3 hours in, against the step 44 goal of 10 to
15 hours to the premier series. Karts and late models played like a tutorial. Conner answered yes to "Make karts and late
models two seasons each, to slow the ladder" on Dec 16.

## The rule

- **Step-up offers open after two seasons in karts and two in late models** (`SeasonRules.MinSeasons`, `LadderSeasons = 2`;
  slice `LADDER.min`). In a rung's first season the season end still offers a better team in the same series after a
  top-10 season, so season 2 is usually a step up in machinery. Stock cars are unchanged.
- The offers screen says so: "Late model teams are watching. Step-up offers open after your second kart season, for the
  top 14 in points." The garage calendar heading says "Karts season 1 of 2".
- The kart ride offer (board Q166) still comes from the second kart season, so it now lands on the same season end as the
  first regular offers. Since board Q186 late models have the same fallback to stock cars (see ride-offer.md).
- **The class of rivals** follows the same rule: a class driver steps up only after two seasons in a series
  (`ClassDriver.SeasonsIn`, counted from their path). Old-save class rebuilds keep the old rule so migrations don't change.

## Second calendars (Unity only)

Even seasons in karts and late models run the same venues in a new order with a new finale (`CareerRules.KartCalendars`,
`LateCalendars`): karts end at Bramble Hill, late models at the Crossroads figure-8. The calendar is stored in the save, so a
season under way keeps its tracks. The browser slice keeps its one calendar per series.

## The field gets quicker over the winter

Two seasons per rung made the second one a walkover: a careful bot on a better team won 83% of its second kart season and
88% of its second late model season (Unity), and arrived in stock cars with more money and coaching. So after a kart or
late model season the drivers who stay find speed over the winter:

- `StayUp = 2` "Field +N on your pace" points for that series (`Career.FieldUp`, already in the save), each reading
  `StayReadKart = 4` (karts) or `StayReadLate = 6` (late models, the same as the stock field's `GrowRead`) lower on your
  cards, and `StayCar = 1` Power/Handling/Aero per point on their cars.
- **Once only** (`StayCap` = one winter's worth): a career stuck in a rung doesn't fall further behind each season.
- The season review shows "The field got quicker · now +2 on your pace". If you step up, the new series starts at 0.

Where: C# `Career.WrapSeason`, `Race.Cards` (the field line now also applies in karts and late models; it used to be stock
only in C#, while the slice already read it in late models); slice `<script id="ladder-js">`.

## Numbers

Unity/C#, `ladder 2 50 61 smart,spam,none` (8 careers each, through the career menus):

| | before | after |
| --- | --- | --- |
| careful: first stock race | race 15 | race 29 |
| careful: race time to stock cars | 1.6 h | 3.3 h |
| careful wins by season | kart 17%, late 33%, stock 24/22/29% | kart 17/31%, late 56/53%, stock 46/28/44% |
| card spam reaching stock in 50 races | 2 of 8 | 0 of 8 |
| hands-off reaching stock in 50 races | 3 of 8 | 4 of 8 |

Browser `career-sim.js`, 44 races, 4 careers, seed 61, Normal:

| | before | after |
| --- | --- | --- |
| careful: first stock race | race 15 | race 29 |
| careful wins by season | kart 8%, late 34%, stock 25/28/42% | kart 8/8%, late 41/38%, stock 28/42% |
| card spam reaching stock | 2 of 4 | 1 of 4 |
| hands-off reaching stock | 0 of 4 | 0 of 4 |

Race time counts the launch review's minutes per race (karts 6, late models 7.7, stock cars 8, beat pauses in) and nothing
between races. The review's "about 3 hours by race 15" included menus, events and garage time, roughly 1.8x race time, so
the climb is now about 6 hours: twice as long, still short of 10 to 15 (see the board question in the PR).

Checks: C# `LadderTests` (4), updated season, rival and kart tests; harness `ladder` (CI "Ladder pace"); slice
`promo-smoke.js` and `ride-smoke.js` cover the first-season offers and the text.

## Slower still (board Q209, Dec 19)

Two seasons per rung got a careful player to stock cars at race 29, about 6 hours with menus, against the 10 to 15 hour goal.
Conner answered yes to "Slow the ladder further". Unity/C# (the browser port follows in its own PR):

- **Kart seasons are 8 races** (were 6): every kart circuit twice (`CareerRules.KartCalendars`). Odd seasons end at
  Lakeshore, even ones at Bramble Hill, as before.
- **Late model seasons are 10 races** (were 8): every late model track twice, the figure-8 and the Ridgeback road course
  included (`LateCalendars`).
- **Three late model seasons** before the step-up offers (`SeasonRules.MinSeasons(Late)` = `LadderSeasons + LateExtra` = 3).
  A third late calendar ends at the Ridgeback road course. Karts stay at two seasons: kart races are the busiest (about 60
  plays a race), so more of them would wear first. The winter step (`StayCap`) now allows two winters in late models (+4).
- The step-up offers screen and the garage calendar heading follow `MinSeasons`, so they read "third late model season".

Numbers (Unity/C#, `ladder 4 70 61 smart,spam,none`, 16 careers each through the menus):

| | Q172 (2 + 2 seasons, 6/8 races) | Q209 (2 + 3 seasons, 8/10 races) |
| --- | --- | --- |
| careful: first stock race | race 29 | race 47 |
| careful: race time to stock cars | 3.3 h | 5.4 h |
| careful: with menus and events (about 1.8x) | about 6 h | about 10 h |
| careful wins by season | kart 17/31%, late 56/53%, stock 46/28/44% | kart 23/48%, late 62/49/47%, stock 61/36/31% |
| card spam reaching stock | 0 of 8 in 50 races | 16 of 16 (ride offers, Q186) |
| hands-off reaching stock | 4 of 8 in 50 races | 16 of 16 (ride offers, Q186) |

A careful player now arrives in stock cars stronger (61% wins in the first stock season, was 46%): three late model seasons
of prize money and driver coaching. The field answers a winner from the second stock season on (Q164), which brings it down
to 31-36%. See the board question in the PR.
