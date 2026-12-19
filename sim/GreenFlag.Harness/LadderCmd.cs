using System;
using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;

namespace GreenFlag.Harness
{
    /// <summary>
    /// Board Q172: how long the climb to stock cars takes. Whole careers from karts through the career menus (MenuBot, signing
    /// the best step-up offer), per kart persona and bot style, up to maxRaces. Prints the career race on which each career
    /// first races late models and stock cars, and the race time it took (the launch review's minutes a race, beat pauses in:
    /// karts 6, late models 7.7, stock cars 8). "ladder N races seed styles seasons": seasons = karts/late model seasons before
    /// the step-up offers open (default the game's SeasonRules.LadderSeasons; 1 = the ladder before Q172).
    /// Targets (only with the game's own ladder): every careful (smart) career races two kart and two late model seasons, and
    /// reaches stock cars within maxRaces.
    /// </summary>
    public static class LadderCmd
    {
        public static double Minutes(Series s) => s == Series.Kart ? 6 : s == Series.Late ? 7.7 : 8;

        public static int Run(int n, int maxRaces, uint seed0, string styles, int seasons, int stayUp = -1)
        {
            int was = SeasonRules.LadderSeasons, stayWas = SeasonRules.StayUp, lateWas = SeasonRules.LateExtra;
            var lx = Environment.GetEnvironmentVariable("GF_LATEX"); if (lx != null) SeasonRules.LateExtra = int.Parse(lx);
            if (stayUp >= 0) SeasonRules.StayUp = stayUp;
            var sr = Environment.GetEnvironmentVariable("GF_STAYREAD"); if (sr != null) { var v = sr.Split(','); SeasonRules.StayReadKart = double.Parse(v[0], System.Globalization.CultureInfo.InvariantCulture); SeasonRules.StayReadLate = double.Parse(v[v.Length - 1], System.Globalization.CultureInfo.InvariantCulture); }
            var sc = Environment.GetEnvironmentVariable("GF_STAYCAR"); if (sc != null) SeasonRules.StayCar = int.Parse(sc);
            if (seasons > 0) { SeasonRules.LadderSeasons = seasons; if (lx == null) SeasonRules.LateExtra = 0; }
            bool own = SeasonRules.LadderSeasons == was && SeasonRules.StayUp == stayWas && SeasonRules.LateExtra == lateWas;
            bool ok = true;
            try
            {
                Console.WriteLine($"Ladder: careers from karts through the menus, {n} per kart persona (seeds {seed0}+), up to {maxRaces} races, {SeasonRules.MinSeasons(Series.Kart)} kart and {SeasonRules.MinSeasons(Series.Late)} late model season(s) before step-up offers, lower-rung field +{SeasonRules.StayUp} a winter");
                Console.WriteLine("style  careers  reach late  race (avg)  reach stock  race (avg, min-max)  hours to stock (avg)  kart seasons  late seasons");
                foreach (var style in styles.Split(','))
                {
                    var lateAt = new List<int>(); var stockAt = new List<int>(); var hrs = new List<double>(); var ks = new List<int>(); var ls = new List<int>();
                    int careers = 0;
                    var bySeason = new Dictionary<(int, Series), (int n, double fin, int w)>();
                    foreach (var p in KartSeason.Personas)
                        for (int i = 0; i < n; i++)
                        {
                            careers++;
                            var m = new CareerMenu { PickPersona = p, NewSeed = seed0 + (uint)i };
                            var bot = new MenuBot();
                            double min = 0; int late = 0, stock = 0;
                            for (int r = 1; r <= maxRaces; r++)
                            {
                                m = MenuBot.Run(m, 1, rs => { rs.PitPolicy = PitPolicy.Bot; var race = new Race(rs); Bots.Drive(race, style); return race; }, bot);
                                var res = m.Career.Results.Last();
                                var s = Tracks.ById(res.TrackId).Series;
                                var ks0 = (res.Season, s); bySeason.TryGetValue(ks0, out var acc);
                                bySeason[ks0] = (acc.n + 1, acc.fin + res.Finish, acc.w + (!res.Dnf && res.Finish == 1 ? 1 : 0));
                                if (s == Series.Late && late == 0) late = r;
                                if (s == Series.Stock && stock == 0) stock = r;
                                if (stock == 0) min += Minutes(s);
                            }
                            var c = m.Career;
                            if (late > 0) lateAt.Add(late);
                            if (stock > 0) { stockAt.Add(stock); hrs.Add(min / 60); }
                            ks.Add(c.Past.Count(x => x.Series == Series.Kart)); ls.Add(c.Past.Count(x => x.Series == Series.Late));
                            Console.WriteLine($"  {style} {p} seed {seed0 + i}: late from race {(late > 0 ? late.ToString() : "-")}, stock from race {(stock > 0 ? stock.ToString() : "-")}" + (stock > 0 ? $" ({min / 60:F1} h of racing)" : "") + $", seasons karts {ks.Last()} late {ls.Last()}");
                        }
                    if (bySeason.Count > 0)
                        Console.WriteLine($"  {style} by season: " + string.Join(" | ", bySeason.OrderBy(k => k.Key.Item1).Select(k => $"S{k.Key.Item1} {SeasonRules.SeriesOne(k.Key.Item2)} avg P{k.Value.fin / k.Value.n:F1} win {100.0 * k.Value.w / k.Value.n:F0}%")));
                    Console.WriteLine($"{style,-6} {careers,7}  {lateAt.Count,10}  {(lateAt.Count > 0 ? lateAt.Average() : 0),10:F1}  {stockAt.Count,11}  {(stockAt.Count > 0 ? $"{stockAt.Average():F1} ({stockAt.Min()}-{stockAt.Max()})" : "-"),19}  {(hrs.Count > 0 ? hrs.Average() : 0),20:F1}  {ks.Average(),12:F1}  {ls.Average(),12:F1}");
                    if (own && style == "smart")
                    {
                        bool two = ks.All(k => k >= SeasonRules.MinSeasons(Series.Kart)) && ls.All(k => k >= SeasonRules.MinSeasons(Series.Late)) && (stockAt.Count == careers);
                        Console.WriteLine($"{(two ? "PASS" : "FAIL")}  smart: every career races {SeasonRules.MinSeasons(Series.Kart)}+ kart and {SeasonRules.MinSeasons(Series.Late)}+ late model seasons and reaches stock cars within {maxRaces} races");
                        ok &= two;
                    }
                }
            }
            finally { SeasonRules.LadderSeasons = was; SeasonRules.StayUp = stayWas; SeasonRules.LateExtra = lateWas; }
            return ok ? 0 : 1;
        }
    }
}
