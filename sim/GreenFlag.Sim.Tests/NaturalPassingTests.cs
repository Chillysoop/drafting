using System;
using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Natural passing and gear that matters (board Q143-Q152): Pressure, pass zones, Look / Alongside / Clear or Fall back,
    /// Hold the Line, AI covering AI, the tire cliff, stat matchups on cards and the Upgrade report.</summary>
    public class NaturalPassingTests
    {
        static Race Run(string track, uint seed, bool natural = true)
        {
            var s = RaceSetup.Quick(Tracks.ById(track), seed);
            s.Balance.Natural = natural;
            var r = new Race(s) { Log = new List<RaceEvent>() };
            while (!r.Done) r.Tick();
            return r;
        }

        [Fact]
        public void MovesGoLookThenAlongsideThenClearOrHeld()
        {
            foreach (var id in new[] { "carver", "mill", "ridge" })
            {
                var r = Run(id, 7);
                var n = r.Nat;
                Assert.True(n.Looks > 20, $"{id}: {n.Looks} looks");
                Assert.True(n.Sides > 0 && n.Cleared > 0 && n.Held > 0, $"{id}: sides {n.Sides} cleared {n.Cleared} held {n.Held}");
                Assert.True(n.Cleared + n.Held + n.Wrecks <= n.Sides, $"{id}: more endings than side by sides");
                Assert.Equal(n.Held, r.Log.Count(e => e.Kind == RaceEventKind.SideHeld));
                Assert.Equal(n.Cleared, r.Log.Count(e => e.Kind == RaceEventKind.SideCleared));
            }
        }

        [Fact]
        public void TimedMovesWhenNaturalPassingIsOff()
        {
            var r = Run("carver", 7, natural: false);
            Assert.Equal(0, r.Nat.Looks);
            Assert.DoesNotContain(r.Log, e => e.Kind == RaceEventKind.SideCleared || e.Kind == RaceEventKind.SideHeld);
            Assert.True(r.Cars.Sum(c => c.Passes) > 0);
        }

        [Fact]
        public void MovesStartInPassZonesOnly()
        {
            var s = RaceSetup.Quick(Tracks.ById("ridge"), 9);
            var r = new Race(s) { Log = new List<RaceEvent>() };
            int bad = 0, looks = 0;
            var had = new HashSet<RaceCar>();
            while (!r.Done)
            {
                r.Tick();
                foreach (var c in r.Order)
                {
                    if (c.Bat != null && !had.Contains(c))
                    {
                        looks++;
                        var sp = r.SpotOf(c);
                        bool restart = r.T - r.LastGreenAt < r.Bal.NatRestartSec + 0.1;
                        if (!restart && (sp.Kind == TurnKind.Esses || sp.Kind == TurnKind.Sweeper || (sp.Turn && r.T - c.Bat.T0 < 0.06))) bad++;
                    }
                }
                had.Clear(); foreach (var c in r.Order) if (c.Bat != null) had.Add(c);
            }
            Assert.True(looks > 10);
            Assert.True(bad <= looks / 20, $"{bad} of {looks} moves started outside a pass zone");
        }

        [Fact]
        public void PressureBuildsFasterForTheFasterCar()
        {
            var r = Scenario.Green("carver");
            Scenario.CarBehind(r);
            var b = r.BehindOf(r.Me);
            b.Dist = r.Me.Dist - r.MinGap * 1.2;
            b.Press = 0;
            r.Tick();
            double slow = b.Press;
            b.Press = 0; b.PermPace = 1.02;
            r.Tick();
            Assert.True(b.Press > slow * 1.5, $"{b.Press} vs {slow}");
        }

        [Fact]
        public void HoldTheLineIsDealtWhenACarIsAlongsideYouAndALandedOneHoldsHimOff()
        {
            var r = Scenario.Green("carver");
            Scenario.CarBehind(r);
            var b = r.BehindOf(r.Me);
            b.Dist = r.Me.Dist - r.MinGap * 1.2;
            b.Bat = new Battle { Target = r.Me, T0 = r.T, Until = r.T, Raw = 80, Roll = 80 };
            r.Me.BatBy = b;
            r.Tick();
            Assert.True(b.Bat != null && b.Bat.Side);
            var h = r.Hand.Find(x => x.Id == "hold_line");
            Assert.NotNull(h);
            Assert.Same(b, r.SideBy);
            r.ForceNextTier = Tier.CritSuccess;
            Assert.Null(r.PlayCard(h.Uid));
            int g = 0;
            while ((r.Attempt != null || b.Bat != null) && g++ < 400) r.Tick();
            Assert.Null(b.Bat);
            Assert.Contains(r.Log, e => e.Kind == RaceEventKind.SideHeld && e.Car == b.Id);
            Assert.DoesNotContain(r.Hand, x => x.Id == "hold_line");
        }

        [Fact]
        public void UnplayedHoldTheLineLeavesWithTheBattle()
        {
            var r = Scenario.Green("carver");
            Scenario.CarBehind(r);
            var b = r.BehindOf(r.Me);
            b.Dist = r.Me.Dist - r.MinGap * 1.2;
            b.Bat = new Battle { Target = r.Me, T0 = r.T, Until = r.T, Raw = 80, Roll = 80 };
            r.Me.BatBy = b;
            r.Tick();
            Assert.Contains(r.Hand, x => x.Id == "hold_line");
            int g = 0;
            while (b.Bat != null && g++ < 400) r.Tick();
            Assert.DoesNotContain(r.Hand, x => x.Id == "hold_line");
            Assert.Null(r.SideBy);
        }

        [Fact]
        public void CardsShowYourCarAgainstTheCarYoureRacing()
        {
            var r = Scenario.Green("carver");
            var a = r.AheadOf(r.Me);
            a.Stats.Power = r.Me.Stats.Power + 3; a.Stats.Handling = r.Me.Stats.Handling + 3;
            var o = r.ComputeOdds(CardBook.Get("tuck_in"), r.Ctx());
            Assert.Contains(o.Tags, t => t.Label.StartsWith("Power ") || t.Label.StartsWith("Handling "));
            r.Bal.Natural = false;
            var o0 = r.ComputeOdds(CardBook.Get("tuck_in"), r.Ctx());
            Assert.True(o.Read < o0.Read, $"{o.Read} vs {o0.Read}");
        }

        [Fact]
        public void TiresFallOffACliffAndTireMgmtPushesItBack()
        {
            var r = Scenario.Green("carver");
            var c = r.AheadOf(r.Me);
            c.Effects.Clear(); c.Bat = null; c.BatBy = null;
            c.Tires = 40; double p40 = r.PaceMult(c);
            c.Tires = 20; double p20 = r.PaceMult(c);
            r.Bal.Natural = false; double lin20 = r.PaceMult(c); r.Bal.Natural = true;
            Assert.True(p20 < lin20, "past the cliff costs more than the linear wear");
            c.Tires = 30; c.Stats.TireMgmt = 2; double low = r.PaceMult(c);
            c.Stats.TireMgmt = 9; double high = r.PaceMult(c);
            Assert.True(high > low);
            Assert.True(p40 > p20);
        }

        [Fact]
        public void UpgradeReportCountsWhatTheUpgradesDid()
        {
            var car = Career.New("drafter", seed: 5);
            car.Car.Power += 3; car.Car.Racecraft += 3; car.Car.Defense += 3;
            var s = car.NextRace();
            s.PitPolicy = PitPolicy.Bot;
            Assert.NotNull(s.StartCar);
            Assert.Equal(car.Car.Power - 3, s.StartCar.Power);
            var r = new Race(s);
            var bots = 0;
            while (!r.Done && r.T < 2000)
            {
                r.Tick();
                if (r.Attempt == null && r.Phase == RacePhase.Green && bots++ % 40 == 0)
                {
                    var c = r.Ctx();
                    var h = r.Hand.FirstOrDefault(x => r.CardBlock(x) == null && (x.Def.Family == CardFamily.Pass || x.Def.Family == CardFamily.Draft || x.Def.Family == CardFamily.Defend));
                    if (h != null) r.PlayCard(h.Uid);
                }
            }
            Assert.True(r.Gear.Cards > 0, "no card used the upgraded stats");
            Assert.True(r.Gear.Pts > 0 && r.Gear.Succ > 0);
        }

        [Fact]
        public void TheStartCarIsSavedAndOldSavesGetOne()
        {
            var c = Career.New("bully", seed: 3);
            c.Car.Power += 2;
            var back = CareerSave.Read(CareerSave.Write(new SaveGame { Career = c })).Career;
            Assert.Equal(c.StartCar.Power, back.StartCar.Power);
            Assert.Equal(c.Car.Power - 2, back.StartCar.Power);
            var j = JsonValue.Obj().Set("base", JsonValue.Obj().Set("car", JsonValue.Obj().Set("power", 7)));
            Career.MigrateV8(j);
            Assert.Equal(7, j["startCar"]["power"].Int());
        }
    }
}
