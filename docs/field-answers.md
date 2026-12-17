# The field keeps answering a winner, and the top of the shop costs more (boards Q164, Q176)

Board Q164 (yes, Dec 16 2026): let the stock field keep growing past +4, so a maxed car in season 5 wins about 1 race in 3 instead of 2 in 3.
Board Q176 (assumed yes): fold the Unity career's money flood into this step.

The Dec 12 launch review found Normal snowballs late. Q160's field growth follows your car, but a car can only reach 10, so the growth stops at +4 once your car is maxed (round(0.75 × 5)). From there a careful player wins more every season: 60-65% in season 5 and 62-75% in season 6. With nothing left to buy, the bank then piles up: $100k-185k after 54-60 races in the browser, and $80k-155k in Unity.

This change is built on PR #38 (Hold the Line rationing), because that PR moved stock win rates, and the numbers below are measured on top of it.

## What changed (browser slice and C#, same numbers)

| Rule | Dial (slice / C#) |
|---|---|
| A stock season with **3 or more wins** earns the field one **answer point** at the season end. A season with fewer wins earns nothing, and like the rest of the growth it never shrinks. | `GROW.ansWins` / `SeasonRules.AnsWins` = 3 |
| Up to 5 answer points, on top of the car-based +4 (so +9 in all) | `GROW.ansCap` / `SeasonRules.AnsCap` = 5 |
| Each answer point makes every other stock car 0.3% faster (about one Power point), past the stat cap of 10 the top teams are already at | `GROW.ansPace` / `SimBalance.AnsPace` = 0.003 |
| Each answer point reads 4 more on your cards, on top of the usual 6 per growth point. It shows inside the same "Field +N on your pace" tag. | `GROW.ansRead` / `SimBalance.AnsRead` = 4 |
| Shop: each level past 7 adds 1× to the price. Buying a 9 costs 2×, buying a 10 costs 3×, for car parts, driver coaching and crew training (and the crew hire fee, which is based on training). Levels up to 8 are unchanged. | `TOP` + `topCost` / `CareerRules.TopFrom`, `TopPer`, `CareerRules.Top` |

Why answers follow wins: Conner's note on Q160 was "don't make it feel like you can never catch up." The answer only comes after a season you clearly won, so if you start losing, the field stops growing. A player who wins about 1 in 3 earns about one answer a season, which pushes them back toward 1 in 3. Your upgrades still always gain on the field.

The season-end screen says it: in the browser the season notice adds "You won N races, and the field went to work on it over the winter". In Unity, the season page has a new **The field answers · now +N on your pace** section, with the extra card read.

Save format 11 (C#): `fieldAns` per series on the career, and `fieldAns` on the season review. Format 10 saves load with no answer points. The browser keeps `G.fieldAns`.

## Results

Browser `csim.js` (launch-review career sim), human:mix careful bot, Normal, 60-race careers, 4 careers per seed. Stock win share by career season:

| | Season 3 | Season 4 | Season 5 | Season 6 | Season 7 | Bank at the end |
|---|---|---|---|---|---|---|
| Before, seed 61 | 25% | 50% | 60% | 75% | | $104k-139k (54 races) |
| Before, seed 62 | 10% | 30% | 65% | 62% | | $22k-158k (54 races) |
| After, seed 61 | 25% | 28% | 42% | 35% | 42% | $38k-101k |
| After, seed 62 | 10% | 35% | 45% | 25% | 25% | $14k-94k |
| After, seed 63 | 20% | 20% | 30% | 25% | 33% | $25k-73k |

Season 5 goes from about 2 in 3 to about 1 in 3 (30-45%), and seasons 6 and 7 hold at 25-42% instead of climbing. The same careful bot still wins 2 to 5 races in most of those seasons, and top-5 finishes stay at 58-75%. Seasons 3 and 4 are about the same, apart from seed 61's season 4 (a 3-win season 3 earns the first answer early).

Unity (C# `career` harness, mouse bot through the menus, Normal, 60-62 race careers): seasons 5 and 6 won 1 to 6 of 10 (S5 25%, S6 32% over 4 careers), against 5 to 8 of 10 before (S5 57%, S6 63% over 3 careers). The bank ends at $12k-44k, against $80k-155k before. The Unity menu bot reaches a top team later than the browser bot, so its seasons are noisier.

The money is better, not gone. Maxing everything now takes until about season 6-7 in the browser instead of season 5. After that the bank still grows by about $13k a race, because there is nothing left to buy. A real money sink (something to spend on once the car, driver and crew are all 10) is a separate question for the board.

Tried on the way (browser, S5 / S6 stock wins, seeds 61 and 62):

- Answers that only read on your cards (8 a point): 48% / 68% and 42% / 52%. A maxed car on pole wins on pace, not on cards, so the read alone didn't bite.
- 3 wins, cap 3, with pace: 30% / 60% and 42% / 38%. The careers that hit the cap climbed back to 70-80%.
- 4 wins, cap 5: 62% / 40% and 50% / 40%. Answers came too late for season 5.
- Shop top 1.5× and 2×: still maxed everything in season 5-6 and banked $112k-185k by race 60.

## Checks

- C#: 705 tests pass (3 new in `FieldGrowthTests`: answer points, cap, pace, card read, save; shop prices). Format 11 sample saves added. The brawler rivals-inbox fixture now takes the first seed from 25 up that is in late models with an unanswered message, because the new prices move that career.
- `check 5`, parity and the CI harness list: see the PR.
- Browser: the 12 smokes have 0 page errors.
