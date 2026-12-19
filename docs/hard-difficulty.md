# Hard, made winnable (board Q165)

Board Q165 (yes, Dec 16 2026): ease Hard so a sharp player wins about 1 race in 8. The Dec 12 launch review's careful bot won 0 of 24 kart races, 0 of 32 late model races and 8-15% of stock races on Hard. After Hold the Line was rationed (Q163) and the stock field started answering winners (Q164), the same bot won 0-3% of karts, 0% of late models and 2-4% of stock races.

## What was holding it down

- **AI speed.** Hard made every other car 0.4% faster on every lap (`ai 1.004`). Cards can't beat a flat speed gap, so a good player ran P8-P10 all day. This was the biggest lever: with only this cut to 1.001, stock wins went 4% to 7-11%.
- **Cards under the bar in karts and late models.** Hard's card shift (-13, karts 60% = -8) pushed most kart and late model cards under the 65% a careful player waits for, so plays per race fell by about a third in karts (60 to 40) and by half in late models (33 to 14). Pace alone did not fix those two series.

The pushier parts of Hard (AI defends and blocks more, harder wrecks, more tire wear, smaller purses) are unchanged.

## What changed (browser slice `DIFF.hard` and C# `Difficulty.For(Hard)`, same numbers)

| Dial | Before | Now |
|---|---|---|
| AI speed (`ai` / `Ai`) | 1.004 | 1.001 |
| Card shift in stock cars (`cards` / `Cards`) | -13 | -12 |
| Card shift in late models | -13 (100%) | -6 (`ser.late` / `LateCards` 0.5) |
| Card shift in karts | -8 (60%) | -4 (`ser.kart` / `KartCards` 0.3) |

The per-series share is new: `DIFF[...].ser = {kart, late}` in the slice and `Difficulty.KartCards` / `LateCards` in C#. Defaults are the old rule (karts 60%, late models 100%), so Easy, Normal and Brutal play exactly as before (a seeded Normal browser career gives the same results as before). Hard's title-screen text now says "Pushier AI ... tougher card odds, most of all in stock cars".

## Results

Browser career-sim (launch review `csim.js`, human:mix careful bot, 4 careers x 44 races per seed):

| | Karts | Late models | Stock cars | All races |
|---|---|---|---|---|
| Hard before (seeds 61, 62) | 1/54 (2%) | 0/64 (0%) | 7/234 (3%) | 2% |
| Hard after (seeds 61, 62, 63) | 2/72 (3%) | 10/96 (10%) | 52/360 (14%) | 12% (1 in 8) |
| Normal (seed 61, unchanged) | 2/24 (8%) | 11/32 (34%) | 38/120 (32%) | 29% |

Average stock finish on Hard went from P9.7 to P7.9; late models P11 to P7.6. Seeds swing a lot (stock 11%, 11%, 22%; late 0%, 3%, 28%), so read the pooled numbers.

Unity/C# career harness (`CAREER_DIFF=hard dotnet ... career 44 <persona> <seed>`, 4 kart personas x seeds 1-2): the MenuBot is a weaker player than the browser bot (it wins 5% of late model races on Normal), so compare to its own Normal:

| | Karts | Late models | Stock cars |
|---|---|---|---|
| Normal | 6/48 (12%) | 3/64 (5%) | 63/240 (26%) |
| Hard before | 2/84 (2%), avg P12.6 | 3/88 (3%), avg P11.7 | 36/180 (20%), avg P6.8 |
| Hard after | 1/54 (2%), avg P10.5 | 2/96 (2%), avg P9.8 | 17/202 (8%), avg P7.4 |

In C# the after careers climb faster (54 kart races instead of 84: fewer repeated kart seasons) and reach stock earlier with a weaker car, so stock wins fall; before, a few careers stuck in karts for 3 seasons and then snowballed in stock season 6.

## Still open

- **Kart wins stay rare** (2-3% on Hard; 8-12% on Normal). Kart races are short and the bot finishes top 5 about a third of the time on Hard, but winning a kart race is hard on every difficulty. Not a Hard problem; left to the kart fallback ride (Q166) and the kart content items.
- **Hold the Line is still about a third of Hard stock plays** (32-43%), Normal 22-26%. Easing Hard moved stock cards by only one point, so the bot still finds few other stock cards at 65%. The fix is more good stock cards (card pool, Q169), not a smaller Hard shift.

## Tried on the way (browser, Hard stock / late / kart wins)

- cards -8 only: 9% / 2% / 0%. Card odds alone don't move it.
- AI 1.001 only: 7-11% / 0-9% / 0-10%.
- AI 1.000: 11% / 6% / 0%.
- AI 1.001 + cards -11, late 60%, karts 60%: 15-22% / 6-16% / 0-3% (stock too easy).
- Karts at 40% / 30% (kart-only runs, 96 races): 6% / 6%; Normal-level pushiness in karts 4-8%.

## Harness

`career` now reads `CAREER_DIFF` (easy/normal/hard/brutal) to play the whole career on that difficulty.
