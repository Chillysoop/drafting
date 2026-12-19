using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Board Q181: a private test day, the money sink once the car, driver coaching and crew are all at 10.</summary>
    public class TestDayTests
    {
        static Race Quick(RaceSetup s)
        {
            s.PitPolicy = PitPolicy.Bot;
            var r = new Race(s);
            for (int i = 0; i < 200000 && !r.Done; i++) r.Tick();
            Assert.True(r.Done);
            return r;
        }

        static Career Maxed(int money = 50000)
        {
            var c = Career.New("drafter", seed: 4);
            c.EnterGarage();
            Assert.True(c.SignSponsor(c.SponsorOffers[0].Id));
            foreach (var st in CareerRules.Shop) c.Base.AddStat(st.Id, CareerRules.StatMax - c.StatLevel(st.Id));
            foreach (var m in c.Staff.Values) m.Lvl = CrewRules.Max;
            c.Money = money;
            return c;
        }

        [Fact]
        public void A_test_day_opens_only_when_everything_is_at_ten()
        {
            var c = Career.New("drafter", seed: 4);
            c.EnterGarage();
            c.Money = 100000;
            Assert.False(c.AllMaxed);
            Assert.StartsWith("Opens when", c.CantTestDay);
            Assert.False(c.BookTestDay());
            var page = new CareerMenu(c).Page();
            var row = page.Sections.SelectMany(s => s.Items).First(i => i.Id == "test.day");
            Assert.False(row.Enabled);

            var m = Maxed();
            Assert.True(m.AllMaxed);
            Assert.Null(m.CantTestDay);
            Assert.Equal(10000, Career.TestDayCost(Series.Stock));
            Assert.Equal(m.Series == Series.Stock ? 10000 : Career.TestDayCost(m.Series), m.TestDayPrice);
            m.Money = m.TestDayPrice - 1;
            Assert.Equal("Not enough money", m.CantTestDay);
        }

        [Fact]
        public void A_test_day_reads_plus_four_for_one_race_and_survives_a_reload()
        {
            var c = Maxed();
            int bank = c.Money;
            var menu = new CareerMenu(c);
            Assert.True(menu.Press("test.day"));
            Assert.Equal(bank - c.TestDayPrice, c.Money);
            Assert.True(c.TestDay);
            Assert.False(c.BookTestDay());   // one a race
            Assert.StartsWith("Booked", c.CantTestDay);
            Assert.Equal(Career.TestRead, c.Loadout().TestRead);

            // the save keeps it; a career with none writes no key
            var text = c.ToJson().Write();
            Assert.Contains("\"testDay\"", text);
            Assert.True(Career.FromJson(JsonValue.Parse(text)).TestDay);
            Assert.DoesNotContain("\"testDay\"", Maxed().ToJson().Write());

            // every card in the race reads the test day
            var setup = c.NextRace();
            var race = new Race(setup);
            for (int i = 0; i < 4000 && race.Hand.Count == 0; i++) race.Tick();
            Assert.NotEmpty(race.Hand);
            Assert.Contains(race.OddsOf(race.Hand[0]).Tags, t => t.Label == "Test day" && t.Value == Career.TestRead);

            // used up by the race
            var done = Quick(c.NextRace());
            c.FinishRace(done);
            Assert.False(c.TestDay);
            Assert.Equal(0, c.Loadout().TestRead);
        }
    }
}
