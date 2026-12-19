using System;
using System.Collections.Generic;
using System.Linq;

namespace GreenFlag.Sim
{
    // The season's part of the save file (format version 2, roadmap step 37).
    public sealed partial class Career
    {
        static JsonValue Ints(IEnumerable<int> v) { var a = JsonValue.Arr(); foreach (var x in v) a.Add(JsonValue.Of((long)x)); return a; }
        static List<int> IntsFrom(JsonValue j) => j.Items.Select(x => x.Int()).ToList();
        static JsonValue DealJson(SponsorDeal d) => d == null ? JsonValue.Null : JsonValue.Obj().Set("id", d.Id).Set("per", d.Per).Set("bonus", d.Bonus).Set("renew", d.Renew).Set("since", d.Since).Set("trust", d.Trust);
        static SponsorDeal DealFrom(JsonValue j) => j.IsNull ? null : new SponsorDeal { Id = j["id"].Str(), Per = j["per"].Int(), Bonus = j["bonus"].Int(), Renew = j["renew"].Bool(), Since = j["since"].Int(1), Trust = (int)SimMath.Clamp(j["trust"].Int(), -2, 2) };

        static JsonValue StatsJson(CarStats c) => JsonValue.Arr().Add(JsonValue.Of((long)c.Power)).Add(JsonValue.Of((long)c.Handling)).Add(JsonValue.Of((long)c.Aero)).Add(JsonValue.Of((long)c.Durability))
            .Add(JsonValue.Of((long)c.Racecraft)).Add(JsonValue.Of((long)c.Defense)).Add(JsonValue.Of((long)c.Consistency)).Add(JsonValue.Of((long)c.TireMgmt));
        static CarStats StatsFrom(JsonValue j) => new CarStats { Power = j[0].Int(), Handling = j[1].Int(), Aero = j[2].Int(), Durability = j[3].Int(), Racecraft = j[4].Int(), Defense = j[5].Int(), Consistency = j[6].Int(), TireMgmt = j[7].Int() };

        /// <summary>The field as save JSON: your own car's stats are left out (they are the career's car).</summary>
        public static JsonValue FieldJson(IEnumerable<Entrant> field)
        {
            var a = JsonValue.Arr();
            foreach (var e in field)
                a.Add(JsonValue.Obj().Set("id", e.Id).Set("team", e.Team).Set("rating", e.TeamRating).Set("num", e.Number).Set("me", e.IsMe)
                    .Set("name", e.IsMe ? null : e.Name).Set("trait", e.Trait.ToString()).Set("stats", e.IsMe ? JsonValue.Null : StatsJson(e.Stats))
                    .Set("rec", Ints(new[] { e.Starts, e.Wins, e.SeasonWins, e.Top5, e.Best })).Set("rv", e.Rival));
            return a;
        }

        static JsonValue RowJson(StandRow r) => JsonValue.Obj().Set("pos", r.Pos).Set("id", r.Id).Set("name", r.Name).Set("team", r.Team).Set("pts", r.Pts).Set("wins", r.Wins).Set("best", r.Best).Set("me", r.IsMe)
            .Set("po", r.Po.ToString()).Set("ppts", r.PPts);
        static StandRow RowFrom(JsonValue j) => new StandRow { Pos = j["pos"].Int(), Id = j["id"].Int(), Name = j["name"].Str(""), Team = j["team"].Str(""), Pts = j["pts"].Int(), Wins = j["wins"].Int(), Best = j["best"].Int(99), IsMe = j["me"].Bool(),
            Po = j["po"].Enum(PlayoffStanding.None), PPts = j["ppts"].Int() };

        static JsonValue PlayoffJson(Playoff p)
        {
            if (p == null) return JsonValue.Null;
            var pp = JsonValue.Obj();
            foreach (var kv in p.PPts.OrderBy(kv => kv.Key)) pp.Set(kv.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), kv.Value);
            return JsonValue.Obj().Set("season", p.Season).Set("chase", Ints(p.Chase)).Set("ppts", pp).Set("locked", Ints(p.Locked))
                .Set("final", p.Final == null ? JsonValue.Null : Ints(p.Final)).Set("champ", p.Champ);
        }

        Playoff PlayoffFrom(JsonValue j)
        {
            if (j.IsNull) return null;
            var p = new Playoff { Season = j["season"].Int(), Chase = IntsFrom(j["chase"]), Locked = IntsFrom(j["locked"]), Final = j["final"].IsNull ? null : IntsFrom(j["final"]), Champ = j["champ"].Int(-1) };
            foreach (var kv in j["ppts"].Fields) p.PPts[int.Parse(kv.Key, System.Globalization.CultureInfo.InvariantCulture)] = kv.Value.Int();
            var ids = p.Chase.Concat(p.Locked).Concat(p.Final ?? new List<int>()).Concat(p.PPts.Keys).Concat(p.Champ >= 0 ? new[] { p.Champ } : new int[0]);
            foreach (var id in ids) if (!Field.Any(e => e.Id == id)) throw new FormatException($"Save file: the playoff names car {id}, which isn't in the field");
            if (p.Chase.Count > PlayoffRules.ChaseSize || p.Chase.Distinct().Count() != p.Chase.Count) throw new FormatException("Save file: the Chase needs up to 8 different cars");
            if (p.Locked.Concat(p.Final ?? new List<int>()).Any(id => !p.Chase.Contains(id))) throw new FormatException("Save file: a car in the Championship 4 isn't in the Chase");
            return p;
        }

        void SeasonToJson(JsonValue j)
        {
            var pts = JsonValue.Obj();
            foreach (var kv in Pts.OrderBy(kv => kv.Key)) pts.Set(kv.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), kv.Value);
            j.Set("field", FieldJson(Field)).Set("pts", pts)
                .Set("contract", JsonValue.Obj().Set("per", Contract.Per).Set("team", Contract.Team).Set("series", Contract.Series.ToString()).Set("since", Contract.Since).Set("clauses", JsonValue.Of(Contract.Clauses)))
                .Set("sponsor", DealJson(Sponsor));
            if (SponsorOffers == null) j.Set("sponsorOffers", JsonValue.Null);
            else { var a = JsonValue.Arr(); foreach (var d in SponsorOffers) a.Add(DealJson(d)); j.Set("sponsorOffers", a); }
            if (Objectives == null) j.Set("objectives", JsonValue.Null);
            else { var a = JsonValue.Arr(); foreach (var o in Objectives) a.Add(JsonValue.Obj().Set("id", o.Id).Set("ask", o.Ask)); j.Set("objectives", a); }
            j.Set("rival", RivalId);
            var past = JsonValue.Arr();
            foreach (var p in Past) past.Add(JsonValue.Obj().Set("season", p.Season).Set("series", p.Series.ToString()).Set("rank", p.Rank).Set("pts", p.Pts).Set("sponsor", p.Sponsor).Set("met", p.Met));
            j.Set("past", past);
            if (Review == null) j.Set("review", JsonValue.Null);
            else
            {
                var r = Review;
                var t = JsonValue.Arr();
                foreach (var row in r.Table) t.Add(RowJson(row));
                j.Set("review", JsonValue.Obj().Set("season", r.Season).Set("series", r.Series.ToString()).Set("rank", r.Rank).Set("pts", r.Pts).Set("fieldUp", r.FieldUp).Set("fieldAns", r.FieldAns).Set("table", t)
                    .Set("sponsor", r.Sponsor).Set("goal", r.Goal).Set("prog", r.Prog).Set("met", r.Met).Set("bonus", r.Bonus).Set("renewPer", r.RenewPer).Set("renewBonus", r.RenewBonus)
                    .Set("po", r.Po.ToString()).Set("purse", r.Purse).Set("titleAt", r.TitleAt));
            }
            if (Offers == null) j.Set("offers", JsonValue.Null);
            else
            {
                var a = JsonValue.Arr();
                foreach (var o in Offers)
                {
                    var oj = JsonValue.Obj().Set("kind", o.Kind.ToString()).Set("series", o.Series.ToString()).Set("team", o.Team).Set("name", o.Name).Set("rating", o.Rating).Set("per", o.Per).Set("sign", o.Sign).Set("neg", NegJson(o.Neg));
                    // board Q166: written only on a ride offer, so format 11 saves stay byte-identical (an old save reads as no ride)
                    if (o.Ride) oj.Set("ride", true);
                    a.Add(oj);
                }
                j.Set("offers", a);
            }
            j.Set("ladder", JsonValue.Of(Ladder.Select(x => x.ToString())));
            j.Set("calendar", JsonValue.Of(Calendar));
            if (Qual == null) j.Set("qual", JsonValue.Null);
            else
            {
                var q = Qual;
                var times = JsonValue.Arr();
                foreach (var x in q.Times) times.Add(JsonValue.Of(x));
                j.Set("qual", JsonValue.Obj().Set("season", q.Season).Set("race", q.RaceIdx).Set("track", q.TrackId).Set("grid", Ints(q.Grid)).Set("times", times)
                    .Set("pos", q.Pos).Set("time", q.Time).Set("skip", q.Skip).Set("card", q.Card).Set("avg", q.Avg).Set("best", q.Best).Set("counts", Ints(q.Counts)));
            }
            j.Set("qualRunning", QualRunning);
            j.Set("playoff", PlayoffJson(Playoff));
        }

        void SeasonFromJson(JsonValue j)
        {
            Field = new List<Entrant>();
            foreach (var e in j["field"].Items)
            {
                var rec = IntsFrom(e["rec"]);
                if (rec.Count != 5) throw new FormatException("Save file: a car's record needs 5 numbers");
                bool me = e["me"].Bool();
                Field.Add(new Entrant
                {
                    Id = e["id"].Int(), Team = e["team"].Int(), TeamRating = e["rating"].Int(), Number = e["num"].Int(), IsMe = me,
                    Name = me ? Name : e["name"].Str(""), Trait = e["trait"].Enum(Trait.None), Stats = me ? Base.Car : StatsFrom(e["stats"]),
                    Starts = rec[0], Wins = rec[1], SeasonWins = rec[2], Top5 = rec[3], Best = rec[4], Rival = e["rv"].Str(),
                });
                if (Field[Field.Count - 1].Rival != null) RivalBook.Get(Field[Field.Count - 1].Rival);
            }
            Pts = new Dictionary<int, int>();
            foreach (var kv in j["pts"].Fields) Pts[int.Parse(kv.Key, System.Globalization.CultureInfo.InvariantCulture)] = kv.Value.Int();
            var k = j["contract"];
            Contract = new Contract { Per = k["per"].Int(), Team = k["team"].Int(Teams.PlayerTeam), Series = k["series"].Enum(Series), Since = k["since"].Int(1), Clauses = k["clauses"].Strings() };
            Sponsor = DealFrom(j["sponsor"]);
            SponsorOffers = j["sponsorOffers"].IsNull ? null : j["sponsorOffers"].Items.Select(DealFrom).ToList();
            Objectives = j["objectives"].IsNull ? null : j["objectives"].Items.Select(o => new RaceObjective { Id = o["id"].Str(), Ask = o["ask"].Bool() }).ToList();
            RivalId = j["rival"].Int(-1);
            Past = j["past"].Items.Select(p => new PastSeason { Season = p["season"].Int(), Series = p["series"].Enum(Series.Stock), Rank = p["rank"].Int(), Pts = p["pts"].Int(), Sponsor = p["sponsor"].Str(), Met = p["met"].Bool() }).ToList();
            var r = j["review"];
            Review = r.IsNull ? null : new SeasonReview
            {
                Season = r["season"].Int(), Series = r["series"].Enum(Series.Stock), Rank = r["rank"].Int(), Pts = r["pts"].Int(), FieldUp = r["fieldUp"].Int(), FieldAns = r["fieldAns"].IsNull ? 0 : r["fieldAns"].Int(), Table = r["table"].Items.Select(RowFrom).ToList(),
                Sponsor = r["sponsor"].Str(), Goal = r["goal"].Str(), Prog = r["prog"].Str(), Met = r["met"].Bool(), Bonus = r["bonus"].Int(), RenewPer = r["renewPer"].Int(), RenewBonus = r["renewBonus"].Int(),
                Po = r["po"].Enum(PlayoffStanding.None), Purse = r["purse"].Int(), TitleAt = r["titleAt"].Str(),
            };
            Offers = j["offers"].IsNull ? null : j["offers"].Items.Select(o => new ContractOffer
            {
                Kind = o["kind"].Enum(OfferKind.Stay), Series = o["series"].Enum(Series.Stock), Team = o["team"].Int(), Name = o["name"].Str(""), Rating = o["rating"].Int(), Per = o["per"].Int(), Sign = o["sign"].Int(), Neg = NegFrom(o["neg"]), Ride = o["ride"].Bool(),
            }).ToList();
            Ladder = j["ladder"].Strings().Select(x => JsonValue.Of(x).Enum(Series.Stock)).ToList();
            Cal = j["calendar"].Strings();
            foreach (var id in Cal) Tracks.ById(id);
            var q = j["qual"];
            Qual = q.IsNull ? null : new QualiResult
            {
                Season = q["season"].Int(), RaceIdx = q["race"].Int(), TrackId = q["track"].Str(), Grid = IntsFrom(q["grid"]), Times = q["times"].Items.Select(x => x.Double()).ToList(),
                Pos = q["pos"].Int(), Time = q["time"].Double(), Skip = q["skip"].Bool(), Card = q["card"].Str(), Avg = q["avg"].Double(), Best = q["best"].Int(), Counts = IntsFrom(q["counts"]).ToArray(),
            };
            if (Qual != null && (Qual.Counts.Length != 5 || Qual.Grid.Count != Field.Count || Qual.Grid.Any(id => !Field.Any(e => e.Id == id))))
                throw new FormatException("Save file: the qualifying grid doesn't match the field");
            QualRunning = j["qualRunning"].Bool();
            Playoff = PlayoffFrom(j["playoff"]);
        }

        /// <summary>The stock car calendar before step 42: Millbrook, Pinewood, Carver, Ridgeback and Talon Ridge.</summary>
        public static readonly IReadOnlyList<string> StockCalendarV6 = new[] { "mill", "pine", "carver", "ridge", "talon", "mill", "pine", "carver", "ridge", "mill" };

        /// <summary>
        /// Save format 6 to 7 (step 42): the premier stock calendar (every kind of stock car track, Pinewood off it, board Q90).
        /// A stock car season that already ran a race keeps the calendar it saved; one that hasn't started gets the new one. The
        /// track rules need nothing saved.
        /// </summary>
        public static JsonValue MigrateV6(JsonValue c)
        {
            var series = c["series"].Enum(Series.Stock);
            int season = c["season"].Int(1);
            bool started = c["raceIdx"].Int() > 0 || c["results"].Items.Any(r => r["season"].Int() == season);
            if (series == Series.Stock && !started) c.Set("calendar", JsonValue.Of(CareerRules.Calendar(series)));
            return c;
        }

        /// <summary>The late model calendar before step 41: Cedar Bowl, Millbrook and the figure-8.</summary>
        public static readonly IReadOnlyList<string> LateCalendarV5 = new[] { "cedar", "milll", "cross", "cedar", "milll", "cross", "cedar", "milll" };

        /// <summary>
        /// Save format 5 to 6 (step 41): the late model calendar gains Granite Falls and the Ridgeback road course. A late model
        /// season that already ran a race keeps the calendar it saved; one that hasn't started gets the new one. Nothing else in
        /// the file changes (the late model field's tire strategies come from the traits it already has).
        /// </summary>
        public static JsonValue MigrateV5(JsonValue c)
        {
            var series = c["series"].Enum(Series.Stock);
            int season = c["season"].Int(1);
            bool started = c["raceIdx"].Int() > 0 || c["results"].Items.Any(r => r["season"].Int() == season);
            if (series == Series.Late && !started) c.Set("calendar", JsonValue.Of(CareerRules.Calendar(series)));
            return c;
        }

        /// <summary>
        /// Save format 1 to 2 (step 37): a version 1 career had no season around it. It gets a field for its series (built
        /// from its seed with its own generator, so the career's rolls don't move), no points yet this season, the smallest
        /// team's contract with no salary, and no sponsor: the garage offers sponsors, and you sign one before the next race.
        /// </summary>
        /// <summary>The kart calendar before step 40: Pinewood and Hollow Creek, three times each.</summary>
        public static readonly IReadOnlyList<string> KartCalendarV4 = new[] { "pinek", "hollow", "pinek", "hollow", "pinek", "hollow" };

        /// <summary>
        /// Save format 4 to 5 (step 40): the season's calendar goes in the save. A kart season that already ran a race keeps the
        /// old two-track calendar until it ends; one that hasn't started gets the new four-circuit one. A kart field's
        /// Restarters (karts have no restarts) become Rookies, as step 40's field builder rolls them.
        /// </summary>
        public static JsonValue MigrateV4(JsonValue c)
        {
            var series = c["series"].Enum(Series.Stock);
            int season = c["season"].Int(1);
            bool started = c["raceIdx"].Int() > 0 || c["results"].Items.Any(r => r["season"].Int() == season);
            c.Set("calendar", JsonValue.Of(series == Series.Kart && started ? KartCalendarV4 : series == Series.Late ? LateCalendarV5 : series == Series.Stock ? StockCalendarV6 : CareerRules.Calendar(series)));
            if (series == Series.Kart)
                foreach (var e in c["field"].Items)
                    if (e["trait"].Str() == nameof(Trait.Restarter)) e.Set("trait", nameof(Trait.Rookie));
            return c;
        }

        public static JsonValue MigrateV1(JsonValue c)
        {
            var series = c["series"].Enum(Series.Stock);
            var field = FieldBuilder.Build(new SimRng(c["seed"].UInt() ^ 0xF1E1D5u), series, CarStats.Rookie(), c["name"].Str("Rookie"));
            return c.Set("field", FieldJson(field)).Set("pts", JsonValue.Obj())
                .Set("contract", JsonValue.Obj().Set("per", 0).Set("team", Teams.PlayerTeam).Set("series", series.ToString()).Set("since", 1))
                .Set("sponsor", JsonValue.Null).Set("sponsorOffers", JsonValue.Null).Set("objectives", JsonValue.Null).Set("rival", -1)
                .Set("past", JsonValue.Arr()).Set("review", JsonValue.Null).Set("offers", JsonValue.Null)
                .Set("ladder", JsonValue.Arr().Add(JsonValue.Of(series.ToString()))).Set("qual", JsonValue.Null).Set("qualRunning", false);
        }
    }
}
