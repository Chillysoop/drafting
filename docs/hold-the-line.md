# Hold the Line, rationed (board Q163)

Board Q163 (yes, Dec 16 2026): nerf Hold the Line so no single card is more than about a quarter of your plays. The Dec 12 launch review found it was 42% of a careful player's stock plays on Normal and 59% on Hard. It was free, it came every time a car got alongside you, and it read 68%, so there was never a reason not to play it.

## What changed (browser slice and C#, same numbers)

| Rule | Before | Now | Dial (slice `NAT` / C# `SimBalance`) |
|---|---|---|---|
| When it is dealt | every side by side on you | only when the battle is in doubt: roll + car edge between 43 and 95 (where a landed card can flip it). Clear holds and clear passes play out on the car stats with no card | `holdLo` / `holdHi`, `NatHoldLo` / `NatHoldHi` |
| Cooldown | none | none dealt for 20 s after you play one | `holdCd`, `NatHoldCd` |
| Per race | unlimited | 1 + Defense / 3 (Defense 4 = 2, 6 = 3, 9 = 4). Driver Defense now buys more of them | `holdBase` + `holdPer`, `NatHoldBase` + `NatHoldPer` |
| Cost | free | 3% tire (Beats rules: 1.5%, only if it misses) | card `cost.tire` / `TireCost` |

Its odds and its shift on the battle (crit −60, success −35, fail +12, crit fail +25) are unchanged. The card text and the keyword tooltip say the new rules. Side by sides with no card are counted in `natStats.holdSkip` / `Nat.HoldSkip`.

## Results (browser career-sim, human:mix bot, 44-race careers, 4 careers per seed)

| | Stock HTL share | Stock wins | Stock avg finish | Late HTL share | Late avg finish |
|---|---|---|---|---|---|
| Normal before (seeds 61 / 62) | 42% / 44% | 44% / 45% | P4.5 / P4.3 | 19% / 15% | P5.0 / P5.4 |
| Normal after | 22% / 26% | 45% / 36% | P4.9 / P5.0 | 6% / 6% | P4.2 / P4.9 |
| Hard before | 59% / 63% | 8% / 10% | P9.9 / P9.0 | 44% / 49% | P9.9 / P10.3 |
| Hard after | 35% / 33% | 4% / 3% | P9.7 / P9.7 | 16% / 14% | P10.5 / P11.4 |

Normal now meets the quarter target. Hard is still about a third, because on Hard (cards −13) the bot only finds 4 to 5 other cards a race at its 65% bar; at 2 Hold the Line cards a race that is still a third. Easing Hard (board Q165) is the next item and should bring that down. Going lower here would mean taking the card away on Hard.

Tried on the way (Normal / Hard stock share): 20 s cooldown alone 34% / 54%; plus close battles only 28% / 48%; plus 2 + Defense/3 a race 22% / 41% on one seed but 34% on the second, so the base went to 1.

## Harness changes

- Late model season (C# `lateseason`): careful average finish target P3 to P8 is now P3 to P9. Over three seeds the rationing costs a rookie about 0.8 places (seed 61: P7.2 to P8.5; seeds 62, 63: P7.0 to P7.5, P6.9 to P7.3).
- Pad and mouse bot tests: Harbor's floor is 2 plays (was 4). A rookie Drafter at Harbor has almost nothing at the bots' 65% bar; before, it played Hold the Line 16 times there. That is a card-pool finding for board Q169 (bigger card pool), not an input bug.

- Premier stock harness (`stockseason`): its road course "Braking zones" deck swaps Push the Limit for a second Block. With Hold the Line rationed its lead over the Bumper deck fell from 1.8 to 0.1 places (target 0.8); with two Blocks it leads by 1.0 and each kind of track still has its own best deck.

All other checks unchanged and passing: 689 C# tests, determinism (`check 5`), parity with the browser slice, career, kart, late, stock and rival arc harnesses, and the 12 browser smokes.
