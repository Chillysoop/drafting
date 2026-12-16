# Playtest fixes in Unity (board Q162)

The Nov 28 playtest fixes (board Q153 to Q159) and the natural passing UI (Q146, Q152) were built in the browser slice first.
Q162 ports the parts the Unity build was still missing. The rules live in the engine-free packages, so CI tests them; the
Unity scripts only draw them.

| What | Slice | Unity / C# |
| --- | --- | --- |
| Upgrade report on the results screen (Q152) | `gearReport`, `gearPanel` | `Race.GearReport()` builds an `UpgradeReport` at the flag; `Career.FinishRace` keeps it on `RaceReport.Gear`; `CareerMenu.UpgradeSection` shows it under the payout. It rides in the reward screen's full report in the save (`gear`, optional, no format bump). |
| Hold the Line UI (Q146, Q152) | `natOfferHold` flag, `natCall` pops and booth lines | `RaceDriver`: the purple ALONGSIDE: HOLD THE LINE banner on `HoldOffered`, HELD / PASSED banners with the stat that decided it on `SideHeld` / `SideCleared` when you are the car being passed, and the booth lines ("You hold off Ruiz on Power, 7 vs 5!"). |
| Short title (Q159) | `titleTidy` | `CareerMenu.TitlePage`: Continue, Start career and First-lap tutorial in the action bar, saved careers and the personas on the page, and background, AI skill, stakes, start rung and save slot under **More options** (`title.more`, a one-line summary when closed). |
| First-lap kart tutorial (Q154, Q155) | `kartTutSteps`, `startKartTutorial` | `KartTutorial` (Coach.cs): 15 steps on a Pinewood kart practice race with the Pack Rat deck and no Hold the Line card. Button steps hold the race; action steps (pick a card, hold Space, play it) wait for you, and holding Space really runs the race in slow-mo. `CareerFlow.StartTutorial` runs it from the title; it never makes a career or touches a save. Leave tutorial (or Enter at the flag) goes back to the title. |
| First-time tips (Q155) | `TIP_DEFS`, localStorage `gfd-tips-seen` | `FirstTips` (Coach.cs): the same seven tips (hand, pit window, caution, pit stall, Setups, restart, crew call), each once, only in career races. A tip holds the race until Got it (Enter, A); Turn off tips stops them. `PrefsTipStore` keeps them in PlayerPrefs under the same key; a screenshot tour uses its own store with tips off. |

The coach box is drawn by `CoachHud` (Presentation/Race): an amber ring around the module it is about and a panel above it.
It takes its clicks before the rest of the HUD and paints after it. `PlayDesk.Held` freezes the race while a button box is up.

Tests: `sim/GreenFlag.Sim.Tests/PlaytestPortTests.cs` plays the whole tutorial through the desk the way a player would,
checks each tip fires once and holds the race, and checks the report, its save and the banners.

Not ported here: the garage tabs (Q159), the compact HUD breakpoint (the Unity HUD already scales) and keyword tooltips.
