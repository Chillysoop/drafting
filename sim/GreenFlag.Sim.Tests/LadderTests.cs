using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Board Q172: karts and late models take two seasons each before the step-up offers open.</summary>
    public class LadderTests
    {
        [Fact]
        public void StepUpOffersOpenAfterTheSecondSeasonOfARung()
        {
            Assert.Equal(2, SeasonRules.MinSeasons(Series.Kart));
            Assert.Equal(3, SeasonRules.MinSeasons(Series.Late));   // board Q209: a third late model season
            Assert.Equal(0, SeasonRules.MinSeasons(Series.Stock));
            foreach (var s in new[] { Series.Kart, Series.Late })
            {
                Assert.DoesNotContain(SeasonRules.Offers(s, Teams.PlayerTeam, 1, 1), o => o.Kind == OfferKind.Promote);
                Assert.Contains(SeasonRules.Offers(s, Teams.PlayerTeam, 1, 1), o => o.Kind == OfferKind.Move);   // a better team still calls
                int min = SeasonRules.MinSeasons(s);
                Assert.DoesNotContain(SeasonRules.Offers(s, Teams.PlayerTeam, 1, min - 1), o => o.Kind == OfferKind.Promote);
                Assert.Contains(SeasonRules.Offers(s, Teams.PlayerTeam, 1, min), o => o.Kind == OfferKind.Promote);
                Assert.Contains(SeasonRules.Offers(s, Teams.PlayerTeam, 14, min + 1), o => o.Kind == OfferKind.Promote);
            }
            // the kart ride offer (board Q166) still comes from the second kart season
            Assert.Contains(SeasonRules.Offers(Series.Kart, Teams.PlayerTeam, 19, 2), o => o.Ride);
        }

        [Fact]
        public void AKartChampionRacesASecondKartSeason()
        {
            var c = Career.New("brawler", seed: 5);
            int me = c.MeEntrant.Id;
            c.Pts.Clear();
            foreach (var e in c.Field) c.Pts[e.Id] = e.Id == me ? 400 : 100;
            c.WrapSeason();
            Assert.DoesNotContain(c.Offers, o => o.Kind == OfferKind.Promote);
            Assert.Contains(c.Offers, o => o.Kind == OfferKind.Move);
            var m = new CareerMenu(c);
            var off = m.Page().Sections.First(x => x.Title == "Contract offers for next season");
            Assert.Contains("Step-up offers open after your second kart season", off.Note);
            Assert.True(c.SignContract(c.Offers.FindIndex(o => o.Kind == OfferKind.Move)));
            Assert.Equal(Series.Kart, c.Series);
            Assert.Equal(2, c.SeriesSeason);
            Assert.Equal(CareerRules.KartCalendars[1], c.Calendar);
            c.Pts.Clear();
            foreach (var e in c.Field) c.Pts[e.Id] = e.Id == me ? 400 : 100;
            c.WrapSeason();
            Assert.Contains(c.Offers, o => o.Kind == OfferKind.Promote && o.Series == Series.Late);
        }

        [Fact]
        public void TheFieldGetsQuickerOnceBeforeASecondSeason()
        {
            var c = Career.New("packrat", seed: 9);
            int me = c.MeEntrant.Id;
            var other = c.Field.First(e => !e.IsMe);
            int p0 = other.Stats.Power;
            c.Pts.Clear(); foreach (var e in c.Field) c.Pts[e.Id] = e.Id == me ? 200 : 100;
            var rv = c.WrapSeason();
            Assert.Equal(SeasonRules.StayUp, rv.FieldUp);
            Assert.Equal(2, c.FieldUp[Series.Kart]);
            Assert.Equal(System.Math.Min(10, p0 + 2 * SeasonRules.StayCar), other.Stats.Power);
            var m = new CareerMenu(c);
            Assert.Contains(m.Page().Sections, x => x.Title == "The field got quicker · now +2 on your pace");
            Assert.True(c.SignContract(c.Offers.FindIndex(o => o.Kind == OfferKind.Stay)));
            // cards read it in kart races
            c.EnterGarage();
            Assert.Equal(2, c.NextRace().FieldUp);
            // only once: a third kart season brings no more
            c.Pts.Clear(); foreach (var e in c.Field) c.Pts[e.Id] = e.Id == me ? 50 : 100;
            rv = c.WrapSeason();
            Assert.Equal(0, rv.FieldUp);
            Assert.Equal(2, c.FieldUp[Series.Kart]);
            Assert.Equal(2, SeasonRules.StayCap(Series.Kart));
            Assert.Equal(0, SeasonRules.StayCap(Series.Stock));
        }

        [Fact]
        public void EvenSeasonsRunTheSameVenuesInANewOrder()
        {
            foreach (var s in new[] { Series.Kart, Series.Late })
            {
                var one = CareerRules.Calendar(s, 1); var two = CareerRules.Calendar(s, 2);
                Assert.NotEqual(one, two);
                Assert.Equal(one.OrderBy(x => x), two.OrderBy(x => x));
                Assert.NotEqual(one.Last(), two.Last());   // a new finale
                int n = s == Series.Kart ? CareerRules.KartCalendars.Length : CareerRules.LateCalendars.Length;
                Assert.Equal(one, CareerRules.Calendar(s, n + 1));
                Assert.Equal(one, CareerRules.Calendar(s));
            }
            Assert.Equal("cross", CareerRules.Calendar(Series.Late, 2).Last());
            // board Q209: a third late model calendar for the third season, its finale at the Ridgeback road course
            var three = CareerRules.Calendar(Series.Late, 3);
            Assert.Equal(CareerRules.Calendar(Series.Late, 1).OrderBy(x => x), three.OrderBy(x => x));
            Assert.Equal("ridgel", three.Last());
        }
    }
}
