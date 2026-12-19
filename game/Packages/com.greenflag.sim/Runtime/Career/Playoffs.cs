using System;
using System.Collections.Generic;
using System.Linq;

namespace GreenFlag.Sim
{
    public enum PlayoffStage { None, Round, Final, Done }

    /// <summary>
    /// Board Q171: the stock car season ends in a playoff, so the top rung has a climax. The first races are the regular season.
    /// After the cut (three races from the end) the top eight in points, race winners first, make the Chase and start again on
    /// playoff points: a base, a bonus for their seed and for each win. The next two races are the round of 8: playoff points as
    /// usual, a win locks you in. After it the top four (winners first) are the Championship 4, and the best of them in the last
    /// race is the champion, whatever the points said. Everyone else keeps racing for their spot behind the Chase.
    /// </summary>
    public static class PlayoffRules
    {
        /// <summary>Turns the playoff off (tuning and old tests): the season is a plain points title again.</summary>
        public static bool On = true;
        public const int ChaseSize = 8, FinalSize = 4;
        /// <summary>Races after the cut: the round of 8 is all of them but the last, the last is the finale.</summary>
        public const int PlayoffRaces = 3;
        /// <summary>Playoff points everyone in the Chase starts from, plus SeedBonus per seed below 8th (1st seed +14) and WinBonus per
        /// regular season win.</summary>
        public const int Base = 100, SeedBonus = 2, WinBonus = 5;
        /// <summary>The title purse at stock car pay (x Econ): the champion, the other three in the finale, the other four in the Chase.</summary>
        public const int PurseChamp = 40000, PurseFinal = 12000, PurseChase = 5000;

        public static bool For(Series s, int seasonLength) => On && s == Series.Stock && seasonLength > PlayoffRaces + 2;
        /// <summary>Races in the regular season (the cut comes after this many).</summary>
        public static int CutAfter(int seasonLength) => seasonLength - PlayoffRaces;
        /// <summary>The Chase from the points table (best first): race winners first, then the table, to ChaseSize. Seeds follow
        /// the points table, not the order they got in.</summary>
        public static List<int> PickChase(IReadOnlyList<StandRow> st)
        {
            var chase = st.Where(r => r.Wins > 0).Take(ChaseSize).Select(r => r.Id).ToList();
            foreach (var r in st) { if (chase.Count >= ChaseSize) break; if (!chase.Contains(r.Id)) chase.Add(r.Id); }
            return st.Select(r => r.Id).Where(chase.Contains).ToList();
        }

        public static int SeedPoints(int seed, int wins) => Base + SeedBonus * (ChaseSize - seed) + WinBonus * wins;

        public static int Purse(PlayoffStanding st, double econ) => SeasonRules.R100((st == PlayoffStanding.Champion ? PurseChamp : st == PlayoffStanding.Final ? PurseFinal : st == PlayoffStanding.Chase ? PurseChase : 0) * econ);

        public static string Name(PlayoffStanding st) => st == PlayoffStanding.Champion ? "Champion" : st == PlayoffStanding.Final ? "Championship 4" : st == PlayoffStanding.Chase ? "Chase" : st == PlayoffStanding.Out ? "Out" : "";
    }

    /// <summary>Where a car stands in the playoff: not in it (Out), in the Chase, in the Championship 4, or the champion.</summary>
    public enum PlayoffStanding { None, Out, Chase, Final, Champion }

    /// <summary>This season's playoff, from the cut on (null before it, and outside stock cars).</summary>
    public sealed class Playoff
    {
        public int Season;
        /// <summary>The Chase, in seed order (best seed first).</summary>
        public List<int> Chase = new List<int>();
        /// <summary>Playoff points for every car in the Chase.</summary>
        public Dictionary<int, int> PPts = new Dictionary<int, int>();
        /// <summary>Chase cars that won a round of 8 race (locked into the finale).</summary>
        public List<int> Locked = new List<int>();
        /// <summary>The Championship 4, set after the round of 8 (null before); after the finale, in finishing order.</summary>
        public List<int> Final;
        /// <summary>The champion's car id, or -1 before the finale.</summary>
        public int Champ = -1;

        public PlayoffStage Stage => Champ >= 0 ? PlayoffStage.Done : Final != null ? PlayoffStage.Final : PlayoffStage.Round;

        public PlayoffStanding Of(int id) => Champ == id ? PlayoffStanding.Champion : Final != null && Final.Contains(id) ? PlayoffStanding.Final : Chase.Contains(id) ? PlayoffStanding.Chase : PlayoffStanding.Out;
        public int Points(int id) => PPts.TryGetValue(id, out var p) ? p : 0;
        public int Seed(int id) => Chase.IndexOf(id) + 1;

        /// <summary>The Chase in playoff order: the Championship 4 first (in finishing order once it has run, else seed order), then
        /// the rest, locked-in winners first, by playoff points, ties to the better seed.</summary>
        public List<int> Order()
        {
            var o = new List<int>();
            if (Final != null) o.AddRange(Final);
            var rest = Chase.Where(id => !o.Contains(id)).ToList();
            SimMath.StableSort(rest, (a, b) =>
            {
                bool la = Locked.Contains(a), lb = Locked.Contains(b);
                if (la != lb) return la ? -1 : 1;
                int pa = Points(a), pb = Points(b);
                return pa != pb ? pb.CompareTo(pa) : Seed(a).CompareTo(Seed(b));
            });
            o.AddRange(rest);
            return o;
        }

        public Playoff Clone() => new Playoff { Season = Season, Chase = new List<int>(Chase), PPts = new Dictionary<int, int>(PPts), Locked = new List<int>(Locked), Final = Final?.ToList(), Champ = Champ };
    }

    public sealed partial class Career
    {
        /// <summary>Board Q171: this season's stock car playoff, from the cut on; null before the cut and in karts and late models.</summary>
        public Playoff Playoff;

        public bool HasPlayoff => PlayoffRules.For(Series, SeasonLength);
        /// <summary>The playoff of the season under way (an old one left from last season doesn't count).</summary>
        public Playoff PlayoffNow => Playoff != null && Playoff.Season == Season ? Playoff : null;

        /// <summary>Board Q171, after each race's points: the cut, the round of 8 and the finale. fo is the finishing order.</summary>
        void ScorePlayoff(IReadOnlyList<RaceCar> fo, RaceReport res)
        {
            if (!HasPlayoff) return;
            int done = RaceIdx + 1, len = SeasonLength, cut = PlayoffRules.CutAfter(len);
            int me = MeEntrant.Id;
            if (done == cut)
            {
                // race winners first (by points), then the points table, to eight
                var st = Standings();
                var chase = PlayoffRules.PickChase(st);
                var po = new Playoff { Season = Season, Chase = chase };
                for (int i = 0; i < chase.Count; i++) po.PPts[chase[i]] = PlayoffRules.SeedPoints(i + 1, st.First(r => r.Id == chase[i]).Wins);
                Playoff = po;
                int seed = po.Seed(me);
                res.Po = seed > 0 ? $"In the Chase as the {Ord(seed)} seed with {po.Points(me)} playoff points. Two races to make the Championship 4: a win locks you in."
                    : $"Missed the Chase: P{st.FindIndex(r => r.IsMe) + 1} in points, {st[PlayoffRules.ChaseSize - 1].Pts - MyPoints} short of 8th. You race on for 9th.";
                return;
            }
            var p = PlayoffNow;
            if (p == null || done <= cut) return;
            if (done < len)
            {
                // the round of 8: playoff points as usual, and a win locks you in
                for (int i = 0; i < fo.Count; i++)
                    if (p.Chase.Contains(fo[i].Id)) p.PPts[fo[i].Id] = p.Points(fo[i].Id) + SeasonRules.Points(i);
                if (fo.Count > 0 && p.Chase.Contains(fo[0].Id) && !p.Locked.Contains(fo[0].Id)) p.Locked.Add(fo[0].Id);
                bool inChase = p.Chase.Contains(me);
                if (done == len - 1)
                {
                    p.Final = p.Order().Take(PlayoffRules.FinalSize).ToList();
                    res.Po = !inChase ? "The Championship 4 is set. You race on for 9th." : p.Final.Contains(me)
                        ? $"You're in the Championship 4. Beat {Names(p.Final.Where(id => id != me))} to the line in the last race and the title is yours."
                        : $"Eliminated: {Ord(p.Order().IndexOf(me) + 1)} of 8 on playoff points. You race on for 5th.";
                }
                else if (inChase)
                {
                    var ord = p.Order(); int at = ord.IndexOf(me);
                    int line = p.Points(ord[PlayoffRules.FinalSize - 1]), next = p.Points(ord[PlayoffRules.FinalSize]);
                    res.Po = p.Locked.Contains(me) ? "You won it: locked into the Championship 4."
                        : at < PlayoffRules.FinalSize ? $"{Ord(at + 1)} of 8 on playoff points, {p.Points(me) - next} above the cut with one race to go."
                        : $"{Ord(at + 1)} of 8 on playoff points, {line - p.Points(me)} below the cut with one race to go. A win locks you in.";
                }
                return;
            }
            // the finale: the best of the Championship 4 is the champion
            if (p.Final == null) return;
            var fin = fo.Select(c => c.Id).Where(p.Final.Contains).ToList();
            foreach (var id in p.Final) if (!fin.Contains(id)) fin.Add(id);
            p.Final = fin;
            p.Champ = fin[0];
            res.Po = p.Champ == me ? "Champion! You beat the rest of the Championship 4 to the line."
                : p.Final.Contains(me) ? $"{CarName(p.Champ)} beat you to the title. You finish {Ord(p.Final.IndexOf(me) + 1)} of the Championship 4."
                : $"{CarName(p.Champ)} is the champion.";
        }

        string CarName(int id) { var e = Field.FirstOrDefault(x => x.Id == id); return e == null ? "?" : e.IsMe ? "you" : e.Name; }
        string Names(IEnumerable<int> ids) { var n = ids.Select(CarName).ToList(); return n.Count <= 1 ? string.Join("", n) : string.Join(", ", n.Take(n.Count - 1)) + " and " + n[n.Count - 1]; }
        static string Ord(int n) => n + (n % 100 >= 11 && n % 100 <= 13 ? "th" : n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th");

        /// <summary>The standings with the playoff on top: the Championship 4, then the Chase on playoff points, then everyone
        /// else on season points.</summary>
        void PlayoffOrder(List<StandRow> rows)
        {
            var p = PlayoffNow;
            if (p == null) return;
            var ord = p.Order();
            var top = ord.Select(id => rows.First(r => r.Id == id)).ToList();
            var rest = rows.Where(r => !ord.Contains(r.Id)).ToList();
            rows.Clear(); rows.AddRange(top); rows.AddRange(rest);
            foreach (var r in rows) { r.Po = p.Of(r.Id); r.PPts = p.Points(r.Id); }
        }

        /// <summary>The garage line for the playoff: where you stand against the cut, the round of 8 or the finale. Null outside stock cars.</summary>
        public string PlayoffLine()
        {
            if (!HasPlayoff) return null;
            int len = SeasonLength, cut = PlayoffRules.CutAfter(len), next = RaceIdx + 1, me = MeEntrant.Id;
            var p = PlayoffNow;
            if (p == null)
            {
                int left = cut - RaceIdx;
                if (SeasonResults.Count == 0) return $"Races 1 to {cut} are the regular season. Then the top {PlayoffRules.ChaseSize} in points (race winners first) make the Chase, two races cut it to the Championship 4, and the best of them in race {len} is the champion.";
                var st = Standings();
                int at = st.FindIndex(r => r.IsMe), eighth = st[PlayoffRules.ChaseSize - 1].Pts, ninth = st[PlayoffRules.ChaseSize].Pts;
                bool won = st[at].Wins > 0 && st.Count(r => r.Wins > 0) <= PlayoffRules.ChaseSize;
                string where = won ? "a win has you in" : at < PlayoffRules.ChaseSize ? $"{MyPoints - ninth} above the cut" : $"{eighth - MyPoints} below the cut";
                return $"The Chase: P{at + 1} in points, {where}, {left} race{(left > 1 ? "s" : "")} to the cut (top {PlayoffRules.ChaseSize}, winners first).";
            }
            if (p.Stage == PlayoffStage.Round)
            {
                if (!p.Chase.Contains(me)) return "Out of the Chase: racing for 9th.";
                var ord = p.Order(); int at = ord.IndexOf(me);
                if (p.Locked.Contains(me)) return "Round of 8: locked into the Championship 4 with your win.";
                int line = p.Points(ord[PlayoffRules.FinalSize - 1]), nx = p.Points(ord[PlayoffRules.FinalSize]), left = len - 1 - RaceIdx;
                return $"Round of 8: {Ord(at + 1)} on playoff points, {(at < PlayoffRules.FinalSize ? $"{p.Points(me) - nx} above" : $"{line - p.Points(me)} below")} the cut, {left} race{(left > 1 ? "s" : "")} to go. Top {PlayoffRules.FinalSize} or a win make the Championship 4.";
            }
            if (p.Stage == PlayoffStage.Final)
                return p.Final.Contains(me) ? $"Championship 4 finale: beat {Names(p.Final.Where(id => id != me))} to the line and the title is yours. Points don't count."
                    : $"Championship 4 finale: {string.Join(", ", p.Final.Select(CarName))} race for the title. You race for {(p.Chase.Contains(me) ? "5th" : "9th")}.";
            return null;
        }

        /// <summary>The cars the race HUD's title box watches in the finale (the Championship 4), or null.</summary>
        public List<int> TitleWatch() { var p = PlayoffNow; return p != null && p.Stage == PlayoffStage.Final && RaceIdx == SeasonLength - 1 ? new List<int>(p.Final) : null; }
    }
}
