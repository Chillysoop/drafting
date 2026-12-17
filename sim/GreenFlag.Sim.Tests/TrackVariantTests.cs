using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Board Q168: track variants (night races, a wet road course, a reversed road course, a long race and a sprint) bring
    /// the premier series to 13 venues on three rotating calendars.</summary>
    public class TrackVariantTests
    {
        static readonly string[] VariantIds = { "talonn", "carvern", "milln", "harborl", "ridgew", "copperr" };

        [Fact]
        public void TheStockSeriesHasThirteenVenues()
        {
            var v = CareerRules.Venues(Series.Stock);
            Assert.Equal(13, v.Count);
            Assert.Equal(v.Count, v.Distinct().Count());
            Assert.DoesNotContain("pine", v);
            foreach (var id in VariantIds) Assert.Contains(id, v);
            Assert.All(v.Select(Tracks.ById), t => Assert.Equal(Series.Stock, t.Series));
        }

        [Fact]
        public void VariantsKeepTheirVenueAndKindAndSayWhatChanges()
        {
            foreach (var id in VariantIds)
            {
                var t = Tracks.ById(id);
                var b = Tracks.ById(t.Of);
                Assert.True(t.IsVariant);
                Assert.False(b.IsVariant);
                Assert.Equal(b.Id, t.Venue);
                Assert.Equal(b.Kind, t.Kind);
                Assert.NotNull(t.Tag);
                Assert.False(string.IsNullOrEmpty(t.VariantText));
                Assert.NotEqual(b.Name, t.Name);
                Assert.NotEqual(DeckRules.ShortName(b), DeckRules.ShortName(t));
                Assert.NotEmpty(CareerRules.TrackMin(t));
            }
            Assert.Equal(TrackCond.Night, Tracks.TalonNight.Cond);
            Assert.Equal(TrackCond.Night, Tracks.CarverNight.Cond);
            Assert.Equal(TrackCond.Night, Tracks.MillbrookNight.Cond);
            Assert.Equal(TrackCond.Rain, Tracks.RidgebackWet.Cond);
            Assert.True(Tracks.CopperReverse.Reverse);
            Assert.Equal("Carver Night", DeckRules.ShortName(Tracks.CarverNight));
            // the sprint runs on one tank; the long race needs two stops
            Assert.True(Tracks.MillbrookNight.FuelRange >= Tracks.MillbrookNight.Laps);
            Assert.True(Tracks.HarborLong.Laps > 2 * Tracks.HarborLong.FuelRange);
            Assert.True(Tracks.HarborLong.Laps > Tracks.HarborPoint.Laps);
            // night tracks are cooler: tires last longer than in the day
            Assert.True(Tracks.CarverNight.Wear < Tracks.Carver.Wear);
            Assert.True(Tracks.TalonNight.Wear < Tracks.Talon.Wear);
            Assert.True(Tracks.RidgebackWet.LapTime > Tracks.Ridgeback.LapTime);
        }

        [Fact]
        public void EveryCalendarVisitsTenDifferentVenuesAndTwoSeasonsSeeThemAll()
        {
            foreach (var cal in CareerRules.StockCalendars) Assert.Equal(10, cal.Distinct().Count());
            var two = CareerRules.Calendar(Series.Stock, 1).Concat(CareerRules.Calendar(Series.Stock, 2)).Distinct();
            Assert.Equal(13, two.Count());
            Assert.Equal(CareerRules.Calendar(Series.Stock, 1), CareerRules.Calendar(Series.Stock, 4));
            Assert.NotEqual(CareerRules.Calendar(Series.Stock, 1), CareerRules.Calendar(Series.Stock, 2));
        }

        [Fact]
        public void ACareerRotatesThePremierCalendarBySeasonInStock()
        {
            var c = Career.New("bully");
            Assert.Equal(Series.Stock, c.Series);
            Assert.Equal(1, c.SeriesSeason);
            Assert.Equal(CareerRules.StockCalendars[0], c.Calendar);
            // a season in another series does not count
            c.Past.Add(new PastSeason { Season = 1, Series = Series.Late });
            Assert.Equal(CareerRules.StockCalendars[0], c.Calendar);
            c.Past.Add(new PastSeason { Season = 2, Series = Series.Stock });
            Assert.Equal(2, c.SeriesSeason);
            Assert.Equal(CareerRules.StockCalendars[1], c.Calendar);
            // a season under way keeps the calendar it started with
            c.Cal = new List<string>(CareerRules.StockCalendars[0]);
            Assert.Equal(CareerRules.StockCalendars[0], c.Calendar);
        }

        [Fact]
        public void ReversedLayoutIsTheSameLapTheOtherWay()
        {
            var a = TrackShape.Of(Tracks.CopperCanyon); var b = TrackShape.Of(Tracks.CopperReverse);
            Assert.Equal(a.Perimeter, b.Perimeter, 6);
            Assert.Equal(a.Segments.Count, b.Segments.Count);
            Assert.Equal(-a.Segments[1].Dir, b.Segments[b.Segments.Count - 1].Dir);
            // the long straight now leads into the chicane, not the hairpin
            Assert.Equal(TurnKind.Hairpin, a.Segments[8].Kind);
            Assert.True(b.Segments[8].Len > 4);
            Assert.Equal(TurnKind.Esses, b.Segments[9].Kind);
            foreach (int i in Tracks.CopperReverse.BeatAt) Assert.True(b.Segments[i].IsTurn);
            // the layout closes on itself (the art and camera draw it)
            var l = TrackLayout.Of(Tracks.CopperReverse);
            var p0 = l.At(0, 0).P; var p1 = l.At(0.9999, 0).P;
            Assert.True((p1 - p0).Length < 0.05);
        }

        static double Rules(Race r, string card)
        {
            var o = r.ComputeOdds(CardBook.Get(card), r.Ctx());
            return o.Mods.TryGetValue("rules", out var v) ? v : 0;
        }

        [Fact]
        public void NightAndRainMoveTheReads()
        {
            // night at Carver vs the day race: passing and pushing read better, saving tires worse
            var day = Scenario.Green("carver"); var night = Scenario.Green("carvern");
            Assert.Equal(Rules(day, "push_limit") + 6, Rules(night, "push_limit"));
            Assert.Equal(Rules(day, "save_tires") - 8, Rules(night, "save_tires"));
            // rain at Ridgeback: no tow, risky moves punished, Evade and Block better
            var dry = Scenario.Green("ridge"); var wet = Scenario.Green("ridgew");
            Assert.Equal(Rules(dry, "tuck_in") - 10, Rules(wet, "tuck_in"));
            Assert.Equal(Rules(dry, "dive_bomb") - 10, Rules(wet, "dive_bomb"));
            Assert.Equal(Rules(dry, "evade") + 8, Rules(wet, "evade"));
            Assert.Equal(Rules(dry, "block") + 6, Rules(wet, "block"));
            // the reversed course and the long race have no condition rules of their own
            Assert.Equal(Rules(Scenario.Green("copper"), "block"), Rules(Scenario.Green("copperr"), "block"));
        }

        [Fact]
        public void TheGarageExplainsTheConditions()
        {
            Assert.Contains("Night", TrackRules.Text(Tracks.CarverNight));
            Assert.StartsWith("Intermediate rules", TrackRules.Text(Tracks.CarverNight));
            Assert.Contains("Rain", TrackRules.Text(Tracks.RidgebackWet));
            Assert.Equal(TrackRules.Text(TrackKind.RoadCourse), TrackRules.Text(Tracks.CopperReverse));
            Assert.True(TrackRules.CardFit(Tracks.RidgebackWet, CardBook.Get("tuck_in")) < TrackRules.CardFit(Tracks.Ridgeback, CardBook.Get("tuck_in")));
            Assert.True(TrackRules.CardFit(Tracks.CarverNight, CardBook.Get("save_tires")) < TrackRules.CardFit(Tracks.Carver, CardBook.Get("save_tires")));
        }

        [Theory]
        [InlineData("talonn")] [InlineData("carvern")] [InlineData("milln")] [InlineData("harborl")] [InlineData("ridgew")] [InlineData("copperr")]
        public void VariantsRaceToTheFlag(string id)
        {
            var r = new Race(RaceSetup.Quick(Tracks.ById(id), 61));
            int guard = 0;
            while (!r.Done && guard++ < 400000) r.Tick();
            Assert.True(r.Done);
            var res = r.Result();
            Assert.Equal(id, res.TrackId);
            if (id == "harborl") Assert.True(res.Order.Where(o => !o.Dnf).Average(o => o.PitStops) >= 1.5);
        }
    }
}
