# Natural passing and gear that matters (board Q143-Q152)

AI cars used to try a pass on a 15 to 20 s timer: a faster car sat glued to the bumper ahead, then got +13% speed and drove by, anywhere on the lap. With `BAL.natural` (slice, on in the engine preset) and `SimBalance.Natural` (C#, on by default) passing works like this instead. Code: the `NAT` block in `prototype/green-flag-deck.html`, `Race.Natural.cs` in the sim package. Every dial is in `NAT` / `SimBalance.Nat*`.

| Board | What it does |
|---|---|
| Q143 Pressure | A car within 0.7 s of a slower car builds Pressure (base 3.2 a second, more with a pace edge, Power on a straight, Handling in a turn, against you when you're idle, and ×1.5 against a car that just passed it). At 100 it attacks. |
| Q144 Pass zones | A move starts only on a straight or a corner entry; never mid-corner, in esses or in a sweeper. For 8 s after a green flag, anywhere. |
| Q145 Three steps | **Look** (0.7 s, the car pulls out; the old roll under 30 means the defender covers and it tucks back in). **Alongside** (1.3 to 2.6 s, ×1.25 up top; both cars run at 97% pace, so the pack closes up). **Clear** (an overtake) or **Fall back** (it lifts and keeps 35 Pressure). Contact wrecks happen while alongside. |
| Q146 Hold the Line | When a car is alongside you, a special card (Defend family, base read 68; rationed since board Q163, see [hold-the-line.md](hold-the-line.md)). Its tier moves the battle: crit success −60, success −35, fail +12, crit fail +25 and maybe contact. Ignored, the car stats decide. |
| Q147 Dirty air | Within 0.4 s in a turn, the follower loses up to 1.2% pace (less with Handling). The no-pass clamp is still there as the "you can't drive through him" rule. |
| Q148 Oval lines | On ovals a move goes inside or up top (up top when the defender covers, or 30% of the time). Up top needs a pusher: +6 and Aero against no push −8. Cars in a line in the draft push the whole line (+0.4% per car, up to 3, scaled by the track's draft). |
| Q149 AI covers AI | A car pressed from behind by an AI car with 50+ Pressure may cover (+15 against that move for 5 s; Walls and Veterans more often). |
| Q150 Tires and memory | Below the cliff (32% tires, 3 later per Tire Mgmt point over 5) grip falls away up to 4% more. A passed car comes straight back for 25 s (+6 read, ×1.5 Pressure). |
| Q151 Stat jobs | A side by side adds Power difference ×3 on a straight or Handling ×3 in a turn, fresher tires ×0.15 a point, and the lane, capped at ±15. Your pass, draft and defend cards get a line "Power 7 vs 5" (or Handling in a turn) against the car you're racing, 1.5 a point, capped at ±6. |
| Q152 Showing it | Call-outs name the stat that won ("clears you on Power, 7 vs 5", HELD / PASSED pops). The results screen has an **Upgrade report**: your car against the car you started your career with (`G.baseStats`, C# `Career.StartCar`, save format 9): pace from stats, average card odds gained on the cards your upgrades touched, battles you were in, and passes held off (or made) that the first car would have lost. |

## Balance

Harness v11 (`prototype/harness/sim-harness-v11.js`) adds AI passes, cautions and the natural counts per race. 120 races per style (drafter and bully, five tracks, seed 61):

| | Timed moves | Natural |
|---|---|---|
| Hands-off vs expected | −0.70 | −0.91 |
| Human bot vs expected | +6.86 | +6.29 |
| AI passes a race | ~43 | ~49 |
| Cautions a race | 1.4 to 1.7 | 1.2 to 1.4 |

The human bot loses about half a place because the matchup line lowers odds against better cars early in a career; that is the point of Q151 and it comes back as you upgrade. On Hard the greedy career bot won 23% of races with an upgraded stock car, so Hard is now cards −13 and Brutal −17 (about 10% wins).

### Normal career check (career-sim, human:mix, 4 seeds × 3 careers)

| Normal card read | Karts wins | Late models wins | Stock wins |
|---|---|---|---|
| −4 before natural passing | 25% | 31% | 45% |
| −4 (kept) | 18% | 42% | 76% |
| −6 | 15% | 30% | 63% |
| −9 | 3% | 14% | 56% |

The jump is late in the career: in season 4 the bot's car is at 9 or 10 and wins 89 to 100% of stock races at −4, against about 60% in season 3 with a car near 6. A lower card read hurts karts long before it fixes that, so Normal stays at −4. Board Q160 (yes) fixes it with a growing stock field instead, below.

### The stock field grows with your car (board Q160)

Conner: "Yes, but don't make it feel like you can never catch up to the increasingly hard AI."

- The growth is round(0.75 × (your car's Power/Handling/Aero average − 5)), capped at +4 (`GROW`, C# `SeasonRules.GrowK/GrowFrom/GrowCap`). It's checked before every race and at each season end, and it never shrinks.
- Each point of growth adds +1 Power, Handling and Aero to every other car (capped at 10). Because the top teams are already near 10, it also reads 6 lower on your cards, shown as "Field +N on your pace" (`SimBalance.GrowRead`).
- A rookie's first upgrades are free. Every point past 5 still nets you a quarter point on the field, so upgrades always pull you ahead.
- Board Q164 adds answer points on top of the +4 after winning seasons, and Q176 makes the top of the shop pricier: see [field-answers.md](field-answers.md).
- Only stock grows. Karts sit at 18% wins and late models at 42%, and growing late models dropped them to 11-18%.
- A first version counted from the car you joined with. It ate a rookie's first upgrades in the C# premier season harness (average P13), so it now counts from a fixed 5.
- Save format 10 stores `fieldUp`.

| Stock (career-sim, Normal, 4 seeds × 3 careers) | Stock wins | Season 3 (car ~6) | Season 4 (car 9-10) |
|---|---|---|---|
| No growth | 76% | 59% | 89-100% |
| From entry car, 0.75, read 6, cap 4 | 49% | 45% | 56-70% |
| From 5, 0.75, read 6, cap 4 (shipped) | 44% | 34% | 52-70% |

Hot rivals hunt you (`NAT.hunt` / `SimBalance.NatHunt` = 3). A rival at Grudge 6 or more builds pressure on you three times as fast until they've paid you back. Without this, natural passing left card spammers with no paybacks in the rival arc harness.

Harness targets retuned for the harder Normal (Q153 cards −4 plus natural passing; late and premier checks in CI):

| Target | Before | Now |
|---|---|---|
| Late model careful play | +8 to +14 | +6 to +14 |
| Late model card spam DNF | 30% to 65% | 30% to 75% |
| Crew chief's calls vs always four tires | +2 or more | +1.5 or more |
| Late model season wins | 15% to 55% | 10% to 55% |
| Stock careful play | +6 to +14 | +3 to +14 |
| Stock careful play per track | +2 to +16 | 0 to +16 |

The C# sim now has the per-difficulty card read and the 85% kart odds cap from board Q153 (`Difficulty.Cards`, `SimBalance.KartOddsCap`); without them C# card players finished about a place better than the browser.

## Known issues found on the way

- The C# view test for the caution line-up passes on its old seed, but about two in three Millbrook races with a caution have a frame where a car jumps more than 0.05 units, with natural passing on or off.
- The pad bot's focus sticks on a family filter once on Lakeshore (seed 61) with two cards in hand.
- Fixed: a kart shoved back behind a pass re-fired a draw beat (slice and C#).
