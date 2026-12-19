using System;
using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;

namespace GreenFlag.Harness
{
    /// <summary>
    /// Board Q173: the fast race weekend and the skip to the next battle. "weekend N seed races":
    ///   1. Skip: N races on every stock car and late model track for the smart and human bots, once playing every second and
    ///      once pressing skip whenever the race is quiet (Bots.Skip). Prints the race time skipped, the real minutes it saves
    ///      at 1x (a skip runs at SkipRules.Speed), the draw-beat pauses it skips, and what it costs in finishing places.
    ///   2. Fast weekends: N careers of `races` races per persona through the menus (MenuBot), with fast weekends off and on.
    ///      Prints menu presses per race and the average finish.
    /// Targets: skips save time on every series; every fast career runs all its races
    /// with fewer presses a race than the garage path.
    /// </summary>
    public static class WeekendCmd
    {
        public static int Run(int n, uint seed0, int races)
        {
            bool ok = true;
            Console.WriteLine($"Skip to the next battle (battle gap {SkipRules.BattleGap:0.0} s, max {SkipRules.MaxSec:0} s a green skip, {SkipRules.Speed:0}x, none on the last {SkipRules.FinalLaps} lap(s); under caution it skips to the restart)");
            Console.WriteLine("series style   races  avg fin (play)  avg fin (skip)  delta  plays  plays(skip)  skips/race  skipped s/race  % of race  real min saved  beat pauses skipped");
            foreach (var series in new[] { Series.Stock, Series.Late })
                foreach (var style in new[] { "smart", "human" })
                {
                    var tracks = Tracks.All.Where(t => t.Series == series).ToList();
                    double f0 = 0, f1 = 0, p0 = 0, p1 = 0, sk = 0, sks = 0, dur = 0, b0 = 0, b1 = 0; int k = 0;
                    foreach (var t in tracks)
                        for (int i = 0; i < n; i++)
                        {
                            uint seed = seed0 + (uint)i;
                            Bots.Skip = false;
                            var (_, a) = Bots.Run(t, seed, style, "drafter");
                            Bots.Skip = true;
                            var (_, b) = Bots.Run(t, seed, style, "drafter");
                            Bots.Skip = false;
                            k++; f0 += a.f; f1 += b.f; p0 += a.pl; p1 += b.pl; sk += b.skipped; sks += b.skips; dur += b.dur; b0 += a.beats; b1 += b.beats;
                        }
                    double secs = sk / k, saved = secs * (1 - 1 / SkipRules.Speed) / 60;
                    Console.WriteLine($"{SeasonRules.SeriesOne(series),-6} {style,-6} {k,6}  {f0 / k,14:F2}  {f1 / k,14:F2}  {(f1 - f0) / k,5:+0.00;-0.00}  {p0 / k,5:F1}  {p1 / k,11:F1}  {sks / k,10:F1}  {secs,14:F0}  {100 * sk / Math.Max(1, dur),8:F0}%  {saved,14:F1}  {(style == "human" ? ((b0 - b1) / k).ToString("F1") : "-"),19}");
                    if (sk <= 0) { Console.WriteLine($"FAIL  {series} {style}: nothing was ever quiet enough to skip"); ok = false; }
                }

            Console.WriteLine();
            Console.WriteLine($"Fast race weekends: {n} careers of {races} races per persona through the menus (smart bot races, MenuBot menus)");
            Console.WriteLine("persona      mode     careers  races  presses/race  avg fin  wins  money at end");
            foreach (var persona in new[] { "drafter", "brawler" })
            {
                double garagePresses = 0;
                foreach (var mode in new[] { "garage", "fast", "fast+q" })
                {
                    bool fast = mode != "garage";
                    int careers = 0, done = 0, wins = 0, presses = 0; double fin = 0, money = 0;
                    for (int i = 0; i < n; i++)
                    {
                        careers++;
                        var m = new CareerMenu { PickPersona = persona, NewSeed = seed0 + (uint)i, PickFast = fast };
                        var bot = new MenuBot { QualiSkill = mode == "fast" ? null : "avg", FastQuali = mode == "fast+q" };
                        m = MenuBot.Run(m, races, rs => { rs.PitPolicy = PitPolicy.Bot; var race = new Race(rs); Bots.Drive(race, "smart"); return race; }, bot);
                        var c = m.Career;
                        if (c.Fast != fast) { Console.WriteLine($"FAIL  {persona} seed {seed0 + i}: fast weekends {(fast ? "off" : "on")} after the run"); ok = false; }
                        done += c.Results.Count; presses += bot.Presses;
                        fin += c.Results.Sum(r => r.Finish); wins += c.Results.Count(r => !r.Dnf && r.Finish == 1); money += c.Money;
                        if (c.Results.Count < races) { Console.WriteLine($"FAIL  {persona} {mode} seed {seed0 + i}: {c.Results.Count} of {races} races"); ok = false; }
                    }
                    double ppr = (double)presses / Math.Max(1, done);
                    Console.WriteLine($"{persona,-12} {mode,-7}  {careers,7}  {done,5}  {ppr,12:F1}  {fin / Math.Max(1, done),7:F2}  {wins,4}  {money / careers,12:N0}");
                    if (!fast) garagePresses = ppr;
                    else if (mode == "fast" && ppr >= garagePresses) { Console.WriteLine($"FAIL  {persona}: fast weekends take {ppr:F1} presses a race, the garage {garagePresses:F1}"); ok = false; }
                }
            }
            Console.WriteLine(ok ? "PASS  skip and fast weekends" : "FAIL  skip and fast weekends");
            return ok ? 0 : 1;
        }
    }
}
