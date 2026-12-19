# Kart ride offer (board Q166)

Launch review (Dec 12): spam and hands-off careers were still in karts after 7 to 8 seasons, because only the top 14 in
kart points get a late model offer and those players finish P15 to P20 every season.

## The rule

- From the **second kart season** on (`RideAfter = 2`, the slice's `RIDE.after`), a kart career whose season-end offers
  hold no step-up offer gets one anyway: a **ride offer** from the smallest late model team (rated closest to 3,
  Backstretch Garage).
- Same salary as that team's usual step-up offer, **no signing bonus**. It can be negotiated like any offer.
- It comes back every season end until you take it. A career that earns a regular late model offer gets no extra ride.
- Late models have no fallback to stock cars (see board question in the PR).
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
