# Kart ride offer (board Q166)

Launch review (Dec 12): spam and hands-off careers were still in karts after 7 to 8 seasons, because only the top 14 in
kart points get a late model offer and those players finish P15 to P20 every season.

## The rule

- From the **second kart season** on (`RideAfter(Kart)` = `MinSeasons(Kart)` = 2, the slice's `RIDE.after`), a kart career whose season-end offers
  hold no step-up offer gets one anyway: a **ride offer** from the smallest late model team (rated closest to 3,
  Backstretch Garage).
- Same salary as that team's usual step-up offer, **no signing bonus**. It can be negotiated like any offer.
- It comes back every season end until you take it. A career that earns a regular late model offer gets no extra ride.
- **Board Q186 (Dec 19): late models have the same fallback.** Once the late model step-up offers are open (three late
  model seasons since Q209) and a season end holds none, the smallest stock car team (rated closest to 3, Dusty Road
  Racing) offers a ride, same rules. `RideTo(s)` is now `Next(s)`, `RideAfter(s)` is `MinSeasons(s)`.
- Signing it is an ordinary promotion: kart cards turn into late model cards, the persona grows up, car and crew are the
  new team's.

Where: slice `<script id="ride-js">` (wraps `rollOffers`, `offerHTML`, `showOffers`); C# `SeasonRules.RideAfter`,
`RideTeam`, `RideTo`, `RideOffer`, `Offers(s, team, rank, seasonsHere)`; `Career.WrapSeason` passes the seasons done in
the series; `CareerMenu` season page labels it "Ride offer".

Save: `ContractOffer.Ride`, written as `"ride": true` only on a ride offer, so format 11 saves stay byte-identical and an
old save reads as no ride. No format bump.

## Numbers

Browser `career-sim.js`, 44 races, 4 careers per run, seed 61, Normal:

| run | before | after |
| --- | --- | --- |
| spam:mix | 3 of 4 careers still in karts after 8 seasons (one reached late in season 6) | all 4 in late models from season 3; 2 reach stock cars in seasons 5-6 |
| none:mix (hands-off) | 4 of 4 still in karts after 8 seasons | all 4 in late models from season 3, then stuck there (P17-P20) |
| human:mix | promoted after season 1 | unchanged (never sees a ride offer) |

Checks: `prototype/harness/ride-smoke.js` (CI "Kart ride offer check"), C# `RideOfferTests` (3 tests).

With Q186, every spam and hands-off bot career reaches stock cars at race 47 (Unity `ladder 4 70 61 spam,none`, 16 each),
where hands-off careers used to stay in late models at P17-P20 every season. They race stock cars at P13-P16 on average.
