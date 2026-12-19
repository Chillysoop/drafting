# The bigger card pool (board Q169)

Board Q169 asked to grow the pool to about 70 stock and 25 kart cards, with 10 or more build-defining rares. This adds 47 stock car and late model cards and 13 kart cards to the Unity/C# game:

| | Before | After | Rares |
|---|---|---|---|
| Stock car and late model cards | 25 (22 you can own, 3 dealt by the race) | 72 (69 you can own) | 2 → 11 |
| Kart cards | 13 | 26 | 0 → 3 |

The browser slice kept its 38 cards until Dec 19, when board Q197 ported the pool ([browser-port.md](browser-port.md)). Nothing about a persona's starting deck changed, so the parity check against the slice is untouched; the new cards come to you from reward picks like any other card (`Career.RewardOffer` draws from every card in `CardBook`).

## Files

| File | What it holds |
|---|---|
| `Cards/PoolCards.cs` | The 47 new stock car cards, the seven stock stances, and the `Signature` builder |
| `Cards/KartPoolCards.cs` | The 13 new kart cards and the two kart stances |
| `Cards/CardDef.cs` | `StanceDef`, and two new card fields: `Kin` and `Stance` |
| `Cards/CardBook.cs` | Registers both pools; `KartToStock` maps every new kart card to a stock card for the move to late models |
| `Race/Race.Cards.cs` | `Stance`, `StanceLevel`, `StanceCard`, `SetStance`, and the stance hooks in the odds, tire cost and Momentum |

## Signature cards and stances

Nine of the new rares are signature cards. When one lands it sets your stance for the rest of the race. You can play one signature card a race, so the one you bring is the build:

| Card | Stance for the rest of the race |
|---|---|
| Freight Train (drafting) | Drafting cards +8, each landed Drafting card +1 Momentum |
| Chrome Horn (passing) | Passing cards +6, Heat costs half as much, each landed Passing card +1 Momentum |
| Iron Wall (defending) | Defending cards +10, each landed Defending card +1 Momentum |
| Long Run Setup (car) | Tire wear -20%, a missed card costs half the tires, Car cards +6 |
| Cool Head (crew) | Heat costs 60% less, Crew cards +8, each landed Crew card +1 Momentum; clears 2 Heat when it lands |
| Restart Ace (restart) | Restart and Caution cards +12, each landed Restart card +1 Momentum |
| All In (high risk) | High risk cards +12, each landed one +1 Momentum, every other card -3 |
| Train Boss (kart drafting) | Drafting cards +8, each landed Drafting card an extra Tow pip |
| Smooth Operator (kart car) | Tire wear -20%, a missed card costs half the tires, Car cards +8, each landed Car card +1 Momentum |

A signature card never fails: a success sets the stance at full strength (+1 Momentum, +2 on a critical), a neutral sets it at half strength (half the bonus, no Momentum or Tow from it). Its read starts high (78 to 84) so it gets played early. The HUD shows the stance under the Heat meter, and the race says so with a toast (`RaceEventKind.Stance`).

The other rares are big one-shots: Three Wide (pass 2, or 3), Qualifying Trim (+5% speed for 15 s and a card; in a sprint race it also takes a car less than 1 s ahead), Second Wind (full Focus, 2 cards, Momentum), Last Lap Lunge (the last 2 laps: pass 2, or 3) and the kart Last Corner Lunge (the last lap: pass 1, or 2).

## Kin: new cards and the track rules

The track rules, conditions and shapes (steps 42 and Q168) and the deck builder's track fit name older cards by id (Save the Tires reads -8 at night, Block +8 on a short track...). A new card that plays like an older one says so with `Kin`, and the rules read `CardDef.RuleId` (Kin, or the card's own id). So Feather the Throttle and Fire Off the Outside get the same track rules as Save the Tires and Jump the Restart, without a new rule per card. Cards with no Kin only get the family rules.

## Narrow cards

Seven new cards only matter in a narrow window: the restart and caution cards (Fire Off the Outside, Push on the Restart, Warm the Tires, Two Tires, Crew Huddle, Restart Ace) and the last-lap lunges. `CardDef.Narrow` marks them. The deck builder's score rates them one point lower (about the gap between a common and a rare), and the career menu bot no longer takes them first just because they are rare. Without that, auto-built late model decks filled up with cards they could rarely play and the late model season harness slipped (careful finish P8.5 to P9.0). The slice's own restart and caution cards are not marked, so their deck scores are unchanged.

## Sprint races

Pedal Down, Clean Lap, Run Him Down, Qualifying Trim and Banzai Lap read better in a sprint race (30 laps or fewer: the Millbrook night sprint). They cost no tires when they land, which is what a no-stop race wants.

## Checking it

```
dotnet test sim/GreenFlag.Sim.sln                                                       # every new card has an outcome test
dotnet run --project sim/GreenFlag.Harness -c Release -- pool 4 61                      # Hold the Line share, sprint, persona + pool decks
CAREER_DIFF=hard dotnet run --project sim/GreenFlag.Harness -c Release -- career 44 drafter 1   # now ends with card plays by series
```

`CardTests` has an outcome test for every new card, a test that a stance lands with its bonus and Momentum, and a test that you get one signature card a race. Results are in the PR.
