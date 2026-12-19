using System.Linq;
using GreenFlag.Sim;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Board Q160: past an average of 5 the stock field grows with your car at three quarters of the rate, so upgrades always pull you ahead.</summary>
    public class FieldGrowthTests
    {
        [Fact]
        public void StockFieldGrowsBehindYourCar()
        {
            var c = Career.New("bully");
            Assert.Equal(Series.Stock, c.Series);
            Assert.True(SeasonRules.CarAvg(c.Car) <= SeasonRules.GrowFrom);   // a rookie's car is under the line
            var before = c.Field.Where(e => !e.IsMe).Select(e => e.Stats.Power).ToList();

            // no upgrades: no growth
            var s0 = c.NextRace();
            Assert.Equal(0, s0.FieldUp);

            // a car averaging 9 is 4 past the line: the field gets round(4 x 0.75) = 3
            c.Base.Car.Power = 9; c.Base.Car.Handling = 9; c.Base.Car.Aero = 9;
            var s = c.NextRace();
            Assert.Equal(3, s.FieldUp);
            Assert.Equal(3, c.FieldUp[Series.Stock]);
            var after = c.Field.Where(e => !e.IsMe).Select(e => e.Stats.Power).ToList();
            for (int i = 0; i < before.Count; i++) Assert.Equal(System.Math.Min(10, before[i] + 3), after[i]);
            // your gain past the line (4) is always more than theirs (3)
            Assert.True(SeasonRules.CarAvg(c.Car) - SeasonRules.GrowFrom > c.FieldUp[Series.Stock]);

            // asking again doesn't grow it twice, and it never shrinks
            Assert.Equal(3, c.NextRace().FieldUp);
            c.Base.Car.Power = 5;
            Assert.Equal(3, c.NextRace().FieldUp);

            // the card read says so
            var r = new Race(s);
            while (r.Phase != RacePhase.Green) r.Tick();
            r.Tick();
            var o = r.ComputeOdds(CardBook.Get("tuck_in"), r.Ctx());
            Assert.Contains(o.Tags, t => t.Label == "Field +3 on your pace" && t.Value == -18);

            // and it survives a save
            var back = Career.FromJson(JsonValue.Parse(c.ToJson().Write()));
            Assert.Equal(3, back.FieldUp[Series.Stock]);
        }

        [Fact]
        public void WinningSeasonsEarnTheFieldAnAnswer()
        {
            var c = Career.New("bully");
            c.Base.Car.Power = 10; c.Base.Car.Handling = 10; c.Base.Car.Aero = 10;
            Assert.Equal(4, c.NextRace().FieldUp);
            // a season with two wins: no answer
            for (int i = 0; i < 2; i++) c.Results.Add(new RaceReport { Season = c.Season, Finish = 1 });
            var rv = c.WrapSeason();
            Assert.Equal(0, rv.FieldAns);
            Assert.Equal(4, c.FieldUp[Series.Stock]);
            // three wins (a DNF doesn't count): the field answers, past the car cap
            for (int i = 0; i < 3; i++) c.Results.Add(new RaceReport { Season = c.Season, Finish = 1 });
            c.Results.Add(new RaceReport { Season = c.Season, Finish = 1, Dnf = true });
            rv = c.WrapSeason();
            Assert.Equal(1, rv.FieldAns);
            Assert.Equal(1, rv.FieldUp);
            Assert.Equal(5, c.FieldUp[Series.Stock]);
            Assert.Equal(1, c.FieldAns[Series.Stock]);
            // it stops at AnsCap
            for (int k = 0; k < SeasonRules.AnsCap + 2; k++)
            {
                for (int i = 0; i < SeasonRules.AnsWins; i++) c.Results.Add(new RaceReport { Season = c.Season, Finish = 1 });
                c.WrapSeason();
            }
            Assert.Equal(SeasonRules.AnsCap, c.FieldAns[Series.Stock]);
            Assert.Equal(SeasonRules.GrowCap + SeasonRules.AnsCap, c.FieldUp[Series.Stock]);

            // the race: other cars run faster past the stat cap, and the card read carries the extra
            var s = c.NextRace();
            Assert.Equal(SeasonRules.AnsCap, s.FieldAns);
            var r = new Race(s);
            while (r.Phase != RacePhase.Green) r.Tick();
            r.Tick();
            var o = r.ComputeOdds(CardBook.Get("tuck_in"), r.Ctx());
            int up = SeasonRules.GrowCap + SeasonRules.AnsCap;
            Assert.Contains(o.Tags, t => t.Label == $"Field +{up} on your pace" && t.Value == -(up * 6 + SeasonRules.AnsCap * 4));
            var ai = r.Cars.First(x => !x.IsMe);
            double fast = r.PaceMult(ai);
            r.FieldAns = 0;
            Assert.Equal(1 + r.Bal.AnsPace * SeasonRules.AnsCap, fast / r.PaceMult(ai), 9);

            // and it survives a save
            var back = Career.FromJson(JsonValue.Parse(c.ToJson().Write()));
            Assert.Equal(SeasonRules.AnsCap, back.FieldAns[Series.Stock]);
        }

        [Fact]
        public void TopOfTheShopCostsMore()
        {
            // board Q176: 8 -> 9 doubles, 9 -> 10 triples; below 8 unchanged
            Assert.Equal(3500 + 1500 * 3, CareerRules.ShopStatOf("power").Cost(6));
            Assert.Equal(3500 + 1500 * 4, CareerRules.ShopStatOf("power").Cost(7));
            Assert.Equal((3500 + 1500 * 5) * 2, CareerRules.ShopStatOf("power").Cost(8));
            Assert.Equal((3500 + 1500 * 6) * 3, CareerRules.ShopStatOf("power").Cost(9));
            Assert.Equal((3000 + 1200 * 5) * 3, CareerRules.ShopStatOf("defense").Cost(9));
            Assert.Equal((3000 + 1200 * 6) * 3, CrewRules.TrainCost(9));
        }

        [Fact]
        public void CapsAtFour()
        {
            // the car part of the growth; answer points (above) come on top
            var c = Career.New("bully");
            c.Base.Car.Power = 10; c.Base.Car.Handling = 10; c.Base.Car.Aero = 10;
            Assert.True(c.NextRace().FieldUp <= SeasonRules.GrowCap);
        }
    }
}
