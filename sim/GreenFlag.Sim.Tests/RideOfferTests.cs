using System.Linq;
using GreenFlag.Sim;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Board Q166: a kart career outside the top 14 gets a late model ride offer from its second kart season on.</summary>
    public class RideOfferTests
    {
        static void FinishLast(Career c)
        {
            c.Pts.Clear();
            foreach (var e in c.Field) if (!e.IsMe) c.Pts[e.Id] = 100;
        }

        [Fact]
        public void The_ride_offer_comes_after_two_kart_seasons_without_a_step_up()
        {
            // one season in, P17: stay only
            Assert.DoesNotContain(SeasonRules.Offers(Series.Kart, Teams.PlayerTeam, 17, 1), o => o.Kind == OfferKind.Promote);
            // two seasons in: the smallest late model team, usual salary, no signing bonus
            var two = SeasonRules.Offers(Series.Kart, Teams.PlayerTeam, 17, 2);
            var ride = Assert.Single(two, o => o.Kind == OfferKind.Promote);
            Assert.True(ride.Ride);
            Assert.Equal(Series.Late, ride.Series);
            Assert.Equal(SeasonRules.RideTeam, ride.Rating);
            Assert.Equal("Backstretch Garage", ride.Name);
            Assert.Equal(0, ride.Sign);
            Assert.Equal(SeasonRules.Offer(OfferKind.Promote, Series.Late, ride.Team, 17).Per, ride.Per);
            // and every season after that
            Assert.Contains(SeasonRules.Offers(Series.Kart, Teams.PlayerTeam, 20, 7), o => o.Ride);
            // a regular step-up offer means no extra ride offer
            Assert.DoesNotContain(SeasonRules.Offers(Series.Kart, Teams.PlayerTeam, 8, 2), o => o.Ride);
            // board Q186: late models fall back to the smallest stock car team the same way
            Assert.DoesNotContain(SeasonRules.Offers(Series.Late, Teams.PlayerTeam, 18, SeasonRules.MinSeasons(Series.Late) - 1), o => o.Kind == OfferKind.Promote);
            var up = Assert.Single(SeasonRules.Offers(Series.Late, Teams.PlayerTeam, 18, SeasonRules.MinSeasons(Series.Late)), o => o.Kind == OfferKind.Promote);
            Assert.True(up.Ride);
            Assert.Equal(Series.Stock, up.Series);
            Assert.Equal("Dusty Road Racing", up.Name);
            Assert.Equal(0, up.Sign);
            Assert.Equal(SeasonRules.Offer(OfferKind.Promote, Series.Stock, up.Team, 18).Per, up.Per);
            Assert.DoesNotContain(SeasonRules.Offers(Series.Late, Teams.PlayerTeam, 5, SeasonRules.MinSeasons(Series.Late)), o => o.Ride);
            // stock cars are the top: nothing to fall back to
            Assert.DoesNotContain(SeasonRules.Offers(Series.Stock, Teams.PlayerTeam, 20, 6), o => o.Kind == OfferKind.Promote);
        }

        [Fact]
        public void A_struggling_kart_career_gets_the_ride_saves_it_and_signs_it()
        {
            var c = Career.New("packrat", seed: 31);
            Assert.Equal(Series.Kart, c.Series);
            c.EnterGarage();
            FinishLast(c);
            c.WrapSeason();
            Assert.DoesNotContain(c.Offers, o => o.Kind == OfferKind.Promote);
            Assert.True(c.SignContract(0));
            FinishLast(c);
            var rv = c.WrapSeason();
            Assert.True(rv.Rank > 14);
            int ri = c.Offers.FindIndex(o => o.Ride);
            Assert.True(ri >= 0);

            // the save keeps it; a save with no ride offer writes no "ride" key (format 11 saves stay byte-identical)
            var text = c.ToJson().Write();
            Assert.Contains("\"ride\"", text);
            var back = Career.FromJson(JsonValue.Parse(text));
            Assert.True(back.Offers[ri].Ride);
            Assert.False(back.Offers[0].Ride);

            int bank = c.Money;
            Assert.True(c.SignContract(ri));
            Assert.Equal(Series.Late, c.Series);
            Assert.Equal(new[] { Series.Kart, Series.Late }, c.Ladder);
            Assert.Equal(bank, c.Money);
            Assert.DoesNotContain(c.Deck, id => CardBook.Get(id).Kart);
        }

        [Fact]
        public void Offers_without_a_ride_write_no_ride_key()
        {
            var c = Career.New("packrat", seed: 32);
            c.EnterGarage();
            c.Offers = SeasonRules.Offers(Series.Kart, c.Team, 2, 1);
            Assert.DoesNotContain("\"ride\"", c.ToJson().Write());
        }
    }
}
