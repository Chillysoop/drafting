# Test days (board Q181)

A maxed career banked about $13k a race with nothing left to buy, even after upgrades to 9 and 10 cost 2x and 3x (PR #39).
Conner answered yes to "Add something to spend money on once your car, driver and crew are all at 10".

## The rule

- **Opens when everything is at 10**: every shop upgrade (car and driver coaching) and every crew seat (`Career.AllMaxed`).
  Before that the garage shows the row locked, with "Opens when your car, driver coaching and crew are all at 10", so a
  player can see it coming.
- **A private test day at the next track** (`test.day`, `Career.BookTestDay`): every card reads **+4** in that race (the
  "Test day" line in the card math, `PlayerLoadout.TestRead`).
- **Price: 25 x the series' base pay** (`Career.TestDayCost`): stock cars $10,000, late models $6,250, karts $3,750. A
  maxed stock career earns about $13k a race, so booking one every race keeps about $3k of it.
- One a race. A retried race keeps it (the retry snapshot is taken before the race); the next race needs a new one.
- Booked from the garage's shop section or the race weekend screen (fast weekends).
- Save: `"testDay": true` only while one is booked, so saves without one stay byte-identical. No format bump.
- The menu bot books one before every race once everything is at 10 and it keeps its $3,000 reserve (`MenuBot.TestDays`).

Why a read bonus and not a cosmetic: a sink a player never buys doesn't fix the flood. +4 is about two-thirds of one
"field answer" point (6), and the field keeps answering a winner (Q164), so a maxed career that books every race still
meets a growing field.

Checks: C# `TestDayTests` (2).
