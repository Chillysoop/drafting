using System;
using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;

namespace GreenFlag.Harness
{
    /// <summary>
    /// Board Q171: stock car careers through the menus (MenuBot in the garage, a race bot in the races), each season ending in the
    /// playoff. Counts how often you make the Chase, the Championship 4 and the title, and how often the champion is not the
    /// points leader (the playoff deciding something), against the plain points title the same seasons would have had.
    /// Prints a PASS/FAIL line per target and exits 1 when one misses.
    /// </summary>
    public static class PlayoffCmd
    {
        static Func<RaceSetup, Race> Player(string style) => rs =>
        {
            rs.PitPolicy = PitPolicy.Bot;
            var race = new Race(rs);
            Bots.Drive(race, style);
            return race;
        };

        sealed class Tally
        {
            public int Seasons, Chase, Final, Titles, PtsTitles, Upsets, LeaderOut, ChampOk;
            public readonly List<int> ChampSeed = new List<int>();
        }

        public static int Run(int n, int seasons, uint seed0, string diffs, string style)
        {
            var personas = new[] { "drafter", "bully", "whisperer", "restart", "gambler" };
            bool ok = true;
            Console.WriteLine($"Playoffs: {n} careers per persona x {personas.Length} personas, {seasons} stock seasons each, {style} bot (seeds {seed0}+)");
            var all = new Tally();
            foreach (var dn in diffs.Split(','))
            {
                var diff = (DifficultyLevel)Enum.Parse(typeof(DifficultyLevel), dn, true);
                var t = new Tally();
                foreach (var p in personas)
                    for (int i = 0; i < n; i++)
                    {
                        var m = new CareerMenu { PickPersona = p, PickDiff = diff, NewSeed = seed0 + (uint)i };
                        var bot = new MenuBot();
                        var play = Player(style);
                        int done = 0, lastSeen = 0;
                        int ptsLeader = -1, ptsRank = 0;
                        for (int k = 0; k < 2000000 && done < seasons; k++)
                        {
                            if (m.RaceWanted != null) { m.RaceFinished(play(m.TakeRace())); continue; }
                            var c = m.Career;
                            // the last race's reward screen: the season is decided, not wrapped yet
                            if (c != null && c.Reward != null && c.Series == Series.Stock && c.Reward.Res.RaceNo == c.SeasonLength && c.PlayoffNow?.Champ >= 0 && ptsLeader < 0)
                            {
                                var byPts = c.Field.OrderByDescending(e => c.Pts.TryGetValue(e.Id, out var v) ? v : 0).ThenByDescending(e => e.SeasonWins).ToList();
                                ptsLeader = byPts[0].Id;
                                ptsRank = byPts.FindIndex(e => e.IsMe) + 1;
                                var po = c.PlayoffNow;
                                t.Seasons++;
                                int me = c.MeEntrant.Id;
                                if (po.Chase.Contains(me)) t.Chase++;
                                if (po.Final.Contains(me)) t.Final++;
                                if (po.Champ == me) t.Titles++;
                                if (ptsRank == 1) t.PtsTitles++;
                                if (po.Champ != ptsLeader) t.Upsets++;
                                if (!po.Final.Contains(ptsLeader)) t.LeaderOut++;
                                if (po.Final.Contains(po.Champ) && c.Standings()[0].Id == po.Champ) t.ChampOk++;
                                t.ChampSeed.Add(po.Seed(po.Champ));
                            }
                            if (c != null && c.Review != null && c.Review.Season > lastSeen && c.Offers != null)
                            {
                                lastSeen = c.Review.Season;
                                if (c.Review.Series == Series.Stock) { done++; ptsLeader = -1; }
                            }
                            if (!bot.Step(m)) break;
                        }
                    }
                double pct(int a) => t.Seasons == 0 ? 0 : 100.0 * a / t.Seasons;
                Console.WriteLine($"  {diff,-6} {t.Seasons} seasons: made the Chase {pct(t.Chase):F0}%, Championship 4 {pct(t.Final):F0}%, titles {pct(t.Titles):F0}% (a points title would have been {pct(t.PtsTitles):F0}%)");
                Console.WriteLine($"         champion not the points leader {pct(t.Upsets):F0}% · points leader missed the Championship 4 {pct(t.LeaderOut):F0}% · champion by seed: {string.Join(" ", Enumerable.Range(1, 8).Select(s => $"{s}:{t.ChampSeed.Count(x => x == s)}"))}");
                ok &= Target($"{diff}: every season crowns a champion from the Championship 4, top of the final table", t.Seasons > 0 && t.ChampOk == t.Seasons);
                ok &= Target($"{diff}: the playoff decides something (champion is not the points leader in 15-75% of seasons)", pct(t.Upsets) >= 15 && pct(t.Upsets) <= 75);
                ok &= Target($"{diff}: top seeds still win most titles (seeds 1-4 take at least half)", t.ChampSeed.Count(s => s <= 4) * 2 >= t.ChampSeed.Count);
                all.Seasons += t.Seasons;
            }
            Console.WriteLine(ok ? "All playoff targets pass." : "Some playoff targets FAIL.");
            return ok ? 0 : 1;
        }

        static bool Target(string what, bool pass) { Console.WriteLine($"  {(pass ? "PASS" : "FAIL")} {what}"); return pass; }
    }
}
