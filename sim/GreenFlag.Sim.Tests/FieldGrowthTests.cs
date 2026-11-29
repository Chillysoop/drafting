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
        public void CapsAtFour()
        {
            var c = Career.New("bully");
            c.Base.Car.Power = 10; c.Base.Car.Handling = 10; c.Base.Car.Aero = 10;
            Assert.True(c.NextRace().FieldUp <= SeasonRules.GrowCap);
        }
    }
}
