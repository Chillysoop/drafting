using System;
using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;

namespace GreenFlag.Harness
{
    /// <summary>
    /// Board Q169, the bigger card pool. Three checks, all seeded:
    ///   Hold the Line: the share of your stock car plays that are Hold the Line on Hard (board Q184 hoped a bigger pool brings it
    ///     under about a third), with each persona's starting deck and with that deck plus four pool cards that fit it.
    ///   Sprint: at the Millbrook night sprint (18 laps, no stop) the persona decks did no better than hands-off (board Q168 note).
    ///     Compares hands-off, the persona decks, and the persona decks plus the sprint cards.
    ///   Packs: each persona deck with and without its four pool cards on every premier venue, Normal, so the new cards help
    ///     without running away with it.
    /// pool [n] [seed] [parts: htl,sprint,packs]
    /// </summary>
    public static class Pool
    {
        /// <summary>Four pool cards that suit each persona (what a careful player would pick up first).</summary>
        public static readonly Dictionary<string, string[]> Adds = new Dictionary<string, string[]>
        {
            ["drafter"] = new[] { "freight_train", "ride_bumper", "pull_alongside", "cover_bottom" },
            ["bully"] = new[] { "chrome_horn", "rub_racing", "slide_job", "kill_run" },
            ["whisperer"] = new[] { "long_run_setup", "feather", "go_around", "own_race" },
            ["restart"] = new[] { "restart_ace", "outside_restart", "warm_tires", "hold_lane" },
            ["gambler"] = new[] { "all_in", "wild_line", "banzai", "manage_gap" },
        };

        public static readonly string[] SprintCards = { "pedal_down", "clean_lap", "quali_trim", "run_down" };

        sealed class Cell
        {
            public int N, Dnf, Plays, Holds;
            public double VsExp;
            public readonly Dictionary<string, int> ByCard = new Dictionary<string, int>();
            public void Add(Race r)
            {
                var res = r.Result();
                N++; VsExp += res.MyExpected - res.MyFinish; if (res.MyDnf) Dnf++;
                Plays += r.CardStats.Plays;
                foreach (var kv in r.CardStats.ByCard)
                {
                    ByCard.TryGetValue(kv.Key, out int v); ByCard[kv.Key] = v + kv.Value[5];
                    if (kv.Key == "hold_line") Holds += kv.Value[5];
                }
            }
            public string Line => $"{VsExp / Math.Max(1, N),6:+0.0;-0.0} {100.0 * Dnf / Math.Max(1, N),4:F0}% {(double)Plays / Math.Max(1, N),5:F1} {100.0 * Holds / Math.Max(1, Plays),5:F0}%";
        }

        static Race Make(TrackDef t, uint seed, PlayerLoadout lo, DifficultyLevel d, string style)
        {
            var rs = RaceSetup.Quick(t, seed, lo);
            rs.Difficulty = Difficulty.For(d);
            rs.PitPolicy = style == "none" ? PitPolicy.Chief : PitPolicy.Bot;
            var r = new Race(rs);
            r.Bal.StockRules = true;
            return r;
        }

        static PlayerLoadout Deck(string persona, IEnumerable<string> add, IEnumerable<string> drop = null)
        {
            var lo = PlayerLoadout.ForPersona(persona);
            if (drop != null) foreach (var id in drop) { int i = lo.Deck.LastIndexOf(id); if (i >= 0) lo.Deck.RemoveAt(i); }
            if (add != null) lo.Deck.AddRange(add);
            return lo;
        }

        public static int Run(int n, uint seed0, string parts)
        {
            bool Part(string p) => parts == "all" || parts.Split(',').Contains(p);
            var venues = CareerRules.Venues(Series.Stock).Select(Tracks.ById).ToList();
            var personas = LateSeason.Personas;
            const string style = "human";

            if (Part("htl"))
            {
                Console.WriteLine($"Hold the Line share of stock plays, human-timed bot, {n} seeds x {personas.Length} personas x {venues.Count} venues");
                Console.WriteLine("diff    deck        vs exp  DNF plays  HTL   top cards");
                foreach (var d in new[] { DifficultyLevel.Normal, DifficultyLevel.Hard })
                    foreach (var kind in new[] { "persona", "+pool" })
                    {
                        var c = new Cell();
                        foreach (var p in personas)
                            foreach (var t in venues)
                                for (int i = 0; i < n; i++)
                                {
                                    var r = Make(t, seed0 + (uint)i, Deck(p, kind == "+pool" ? Adds[p] : null), d, style);
                                    Bots.Drive(r, style); c.Add(r);
                                }
                        Console.WriteLine($"{d,-7} {kind,-10} {c.Line}   " + string.Join(", ", c.ByCard.OrderByDescending(kv => kv.Value).Take(6).Select(kv => $"{kv.Key} {100.0 * kv.Value / c.Plays:F0}%")));
                    }
                Console.WriteLine();
            }

            if (Part("sprint"))
            {
                Console.WriteLine($"Sprint: Millbrook night sprint vs Millbrook, Normal, {n * 4} seeds x {personas.Length} personas");
                Console.WriteLine("track  deck                 vs exp  DNF plays  HTL");
                foreach (var t in new[] { Tracks.ById("milln"), Tracks.ById("mill") })
                {
                    var rows = new List<(string name, Func<string, PlayerLoadout> lo, string st)>
                    {
                        ("hands-off", p => Deck(p, null), "none"),
                        ("persona", p => Deck(p, null), style),
                        ("persona +pool", p => Deck(p, Adds[p]), style),
                        ("persona +sprint", p => Deck(p, SprintCards), style),
                    };
                    foreach (var (name, lo, st) in rows)
                    {
                        var c = new Cell();
                        foreach (var p in personas)
                            for (int i = 0; i < n * 4; i++) { var r = Make(t, seed0 + (uint)i, lo(p), DifficultyLevel.Normal, st); Bots.Drive(r, st); c.Add(r); }
                        Console.WriteLine($"{t.Id,-6} {name,-18} {c.Line}");
                        if (Environment.GetEnvironmentVariable("POOL_V") == "1") Console.WriteLine("         " + string.Join(", ", c.ByCard.OrderByDescending(kv => kv.Value).Take(12).Select(kv => $"{kv.Key} {(double)kv.Value / c.N:F1}")));
                    }
                }
                Console.WriteLine();
            }

            if (Part("packs"))
            {
                Console.WriteLine($"Persona deck vs persona + its four pool cards, Normal, {n} seeds per venue");
                Console.WriteLine("persona    " + string.Join(" ", venues.Select(t => $"{t.Id,7}")) + "    all");
                foreach (var p in personas)
                {
                    var a = new double[venues.Count]; double sum = 0;
                    for (int v = 0; v < venues.Count; v++)
                    {
                        Cell Of(bool add) { var c = new Cell(); for (int i = 0; i < n; i++) { var r = Make(venues[v], seed0 + (uint)i, Deck(p, add ? Adds[p] : null), DifficultyLevel.Normal, style); Bots.Drive(r, style); c.Add(r); } return c; }
                        var o = Of(false); var w = Of(true);
                        a[v] = (w.VsExp - o.VsExp) / n; sum += a[v];
                    }
                    Console.WriteLine($"{p,-10} " + string.Join(" ", a.Select(x => $"{x,7:+0.0;-0.0}")) + $" {sum / venues.Count,6:+0.00;-0.00}");
                }
            }
            return 0;
        }
    }
}
