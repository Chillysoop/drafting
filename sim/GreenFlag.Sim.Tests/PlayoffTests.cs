using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Board Q171: the stock car playoff. The cut after race 7 (top 8, winners first), the round of 8 (a win locks you in),
    /// the Championship 4 finale (best of the four is champion), the standings, the title purse, saves and the race HUD's title box.</summary>
    public class PlayoffTests
    {
        static Race Quick(RaceSetup s)
        {
            s.PitPolicy = PitPolicy.Bot;
            var r = new Race(s);
            double next = 4;
            for (int i = 0; i < 200000 && !r.Done; i++)
            {
                r.Tick();
                if (r.T >= next && r.Attempt == null && r.Hand.Count > 0)
                {
                    next = r.T + 4;
                    foreach (var h in r.Hand.ToList()) if (r.PlayCard(h.Uid) == null) break;
                }
            }
            Assert.True(r.Done);
            return r;
        }

        static Career Ready(string persona = "drafter", uint seed = 3, Series start = Series.Stock)
        {
            var c = Career.New(persona, seed: seed, start: start);
            c.EnterGarage();
            Assert.True(c.SignSponsor(c.SponsorOffers[0].Id));
            return c;
        }

        /// <summary>Races until n races of the season are done, stopping on the reward screen of the last one (before Continue).</summary>
        static (Career c, Race last) RaceTo(Career c, int n)
        {
            Race last = null;
            while (c.SeasonResults.Count < n)
            {
                if (c.Reward != null) { c.SkipCard(); c.Continue(); }
                last = Quick(c.NextRace());
                c.FinishRace(last);
            }
            return (c, last);
        }

        static StandRow Row(int id, int pts, int wins) => new StandRow { Id = id, Pts = pts, Wins = wins };

        [Fact]
        public void Only_stock_car_seasons_have_a_playoff()
        {
            Assert.True(Ready().HasPlayoff);
            Assert.Equal(7, PlayoffRules.CutAfter(10));
            Assert.False(Ready("brawler", 3, Series.Kart).HasPlayoff);
            Assert.False(Ready("drafter", 3, Series.Late).HasPlayoff);
            var (k, _) = RaceTo(Ready("brawler", 4, Series.Kart), 6);
            Assert.Null(k.Playoff);
            Assert.All(k.Standings(), r => Assert.Equal(PlayoffStanding.None, r.Po));
        }

        [Fact]
        public void Race_winners_make_the_chase_before_points()
        {
            // ten cars by points; car 9 and car 10 won a race, the top 8 did not all win
            var st = new List<StandRow>();
            for (int i = 1; i <= 10; i++) st.Add(Row(i, 300 - i * 10, i >= 9 ? 1 : i == 1 ? 2 : 0));
            var chase = PlayoffRules.PickChase(st);
            Assert.Equal(8, chase.Count);
            Assert.Contains(9, chase); Assert.Contains(10, chase);
            Assert.DoesNotContain(7, chase); Assert.DoesNotContain(8, chase);
            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 9, 10 }, chase);   // seeded by the points table
            // nine winners: the eight best placed winners get in
            var all = Enumerable.Range(1, 10).Select(i => Row(i, 300 - i, i <= 9 ? 1 : 0)).ToList();
            Assert.Equal(Enumerable.Range(1, 8), PlayoffRules.PickChase(all));
            Assert.Equal(114, PlayoffRules.SeedPoints(1, 0));
            Assert.Equal(100 + 5 * 2, PlayoffRules.SeedPoints(8, 2));
        }

        [Fact]
        public void A_season_runs_the_cut_the_round_of_8_and_the_finale()
        {
            var (c, _) = RaceTo(Ready("drafter", 5), 6);
            Assert.Null(c.PlayoffNow);
            Assert.Contains("to the cut", c.PlayoffLine() ?? "");
            (c, _) = RaceTo(c, 7);
            var p = c.PlayoffNow;
            Assert.NotNull(p);
            Assert.Equal(PlayoffStage.Round, p.Stage);
            Assert.Equal(8, p.Chase.Count);
            Assert.NotNull(c.SeasonResults.Last().Po);
            // the Chase heads the table, on playoff points
            var st = c.Standings();
            Assert.All(st.Take(8), r => Assert.Equal(PlayoffStanding.Chase, r.Po));
            Assert.All(st.Skip(8), r => Assert.Equal(PlayoffStanding.Out, r.Po));
            for (int i = 0; i < 8; i++) Assert.Equal(p.PPts[p.Chase[i]], PlayoffRules.SeedPoints(i + 1, c.Field.First(e => e.Id == p.Chase[i]).SeasonWins));

            (c, _) = RaceTo(c, 9);
            p = c.PlayoffNow;
            Assert.Equal(PlayoffStage.Final, p.Stage);
            Assert.Equal(4, p.Final.Count);
            Assert.All(p.Locked, id => Assert.Contains(id, p.Final));   // a round of 8 win locks you in
            Assert.All(p.Final, id => Assert.Contains(id, p.Chase));
            c.SkipCard(); c.Continue();
            Assert.Contains("Championship 4", c.PlayoffLine());
            var setup = c.NextRace();
            Assert.Equal(p.Final, setup.TitleIds);
            var last = Quick(setup);
            c.FinishRace(last);
            p = c.PlayoffNow;
            Assert.Equal(PlayoffStage.Done, p.Stage);
            // the champion is the best placed of the four in the finale, not the points leader
            var fin = last.FinalOrder.Select(x => x.Id).ToList();
            int best = p.Final.OrderBy(fin.IndexOf).First();
            Assert.Equal(best, p.Champ);
            Assert.Equal(best, c.Standings()[0].Id);
            Assert.Equal(PlayoffStanding.Champion, c.Standings()[0].Po);
            Assert.Equal(p.Final, c.Standings().Take(4).Select(r => r.Id));

            int bank = c.Money, me = c.MeEntrant.Id;
            var po = p.Of(me);
            c.SkipCard();
            bank += CareerRules.SkipCash;
            c.Continue();
            var rv = c.Review;
            Assert.Equal(po, rv.Po);
            Assert.Equal(PlayoffRules.Purse(po, CareerRules.Econ(Series.Stock)), rv.Purse);
            Assert.True(c.Money >= bank + rv.Purse - 1);
            Assert.Equal(best, rv.Champion.Id);
            Assert.Equal(rv.Rank == 1, po == PlayoffStanding.Champion);
            Assert.Null(c.Playoff);
            Assert.Equal(2, c.Season);
        }

        [Fact]
        public void The_playoff_saves_and_loads_mid_round()
        {
            var (c, _) = RaceTo(Ready("bully", 6), 8);
            var j = c.ToJson();
            var back = Career.FromJson(JsonValue.Parse(j.Write()));
            Assert.Equal(c.Playoff.Chase, back.Playoff.Chase);
            Assert.Equal(c.Playoff.PPts, back.Playoff.PPts);
            Assert.Equal(c.Playoff.Locked, back.Playoff.Locked);
            Assert.Equal(c.Standings().Select(r => r.Id), back.Standings().Select(r => r.Id));
            Assert.Equal(j.Write(), back.ToJson().Write());
            // the retry snapshot keeps its own playoff
            var cl = c.Clone();
            cl.Playoff.PPts[cl.Playoff.Chase[0]] += 50;
            Assert.NotEqual(cl.Playoff.PPts[cl.Playoff.Chase[0]], c.Playoff.PPts[c.Playoff.Chase[0]]);
        }

        [Fact]
        public void Turning_the_playoff_off_gives_a_points_title()
        {
            PlayoffRules.On = false;
            try
            {
                var (c, _) = RaceTo(Ready("drafter", 8), 8);
                Assert.Null(c.Playoff);
                Assert.Null(c.PlayoffLine());
            }
            finally { PlayoffRules.On = true; }
        }

        [Fact]
        public void The_title_box_lists_the_four_in_running_order()
        {
            var s = RaceSetup.Quick(Tracks.ById("carver"), 61);
            var race = new Race(s);
            var rows = new List<TitleRow>();
            TitleBox.Rows(race, rows);
            Assert.Empty(rows);
            var ids = race.Cars.Take(4).Select(x => x.Id).ToList();
            race.TitleIds = ids;
            for (int i = 0; i < 20 * 90; i++) race.Tick();
            TitleBox.Rows(race, rows);
            Assert.Equal(4, rows.Count);
            Assert.True(rows[0].Leads);
            Assert.Single(rows, r => r.Leads);
            Assert.Equal(rows.Select(r => r.Pos).OrderBy(x => x), rows.Select(r => r.Pos));
            Assert.Equal(rows[0].CarId, TitleBox.Holder(race));
            Assert.Equal(race.Order.First(x => ids.Contains(x.Id)).Id, rows[0].CarId);
        }

        [Fact]
        public void The_garage_and_reward_screens_show_the_playoff()
        {
            var m = MenuBot.Run(new CareerMenu { PickPersona = "drafter", NewSeed = 46 }, 8, Quick);
            Assert.NotNull(m.Career.PlayoffNow);
            var g = m.Page();
            var text = string.Join("\n", g.Sections.SelectMany(x => x.Items).Select(i => i.Label + " " + i.Value + " " + i.Note));
            Assert.Equal(CareerScreen.Garage, g.Screen);
            Assert.True(text.Contains("Round of 8") || text.Contains("Out of the Chase"), text);   // the next race section carries the playoff line
            Assert.Contains("playoff pts", text);
            Assert.NotNull(m.Career.Results.First(r => r.Season == 1 && r.RaceNo == 7).Po);   // the reward screen's cut line
        }
    }
}
