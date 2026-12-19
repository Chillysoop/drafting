using System;
using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Every card in the slice exists as data, reads sensible odds, and does what its text says when it lands.</summary>
    public class CardTests
    {
        public static readonly string[] SliceStock =
        {
            "tuck_in", "bump_draft", "side_draft", "slingshot", "draft_train", "dive_bomb", "high_line", "bump_run", "crossover", "block", "clear_air",
            "save_tires", "push_limit", "hot_laps", "spotter_focus", "regroup", "restart_jump", "choose_lane", "fast_stop", "send_it", "stay_out",
            "evade", "hold_line", "reel_in", "tape_grille",
        };
        public static readonly string[] SliceKart =
        {
            "k_tow", "k_push", "k_pullout", "k_show", "k_switch", "k_outside", "k_owninside", "k_latebrake", "k_door", "k_cover", "k_smooth", "k_limit", "k_board",
        };

        /// <summary>Board Q169: the bigger pool (C# only; the browser slice keeps its 38).</summary>
        public static readonly string[] PoolStock =
        {
            "ride_bumper", "fuel_draft", "run_down", "pull_alongside", "lead_draft", "freight_train",
            "late_apex", "go_around", "fake_switch", "rub_racing", "corner_exit", "slide_job", "three_wide", "chrome_horn",
            "cover_bottom", "kill_run", "hold_lane", "drive_mirror", "own_race", "manage_gap", "pinch_exit", "iron_wall",
            "feather", "pedal_down", "quali_trim", "long_run_setup", "brake_bias", "cool_brakes", "smooth_inputs", "clean_lap", "track_bar",
            "clear_high", "chief_plan", "radio_check", "second_wind", "cool_head",
            "outside_restart", "push_restart", "restart_ace", "warm_tires", "two_tires", "crew_huddle",
            "last_lap_lunge", "all_in", "banzai", "wild_line", "apron_dive",
        };
        public static readonly string[] PoolKart =
        {
            "k_pair", "k_cutback", "k_dummy", "k_squeeze", "k_door_shut", "k_tires_in", "k_kerb", "k_wrench", "k_breath", "k_kamikaze",
            "k_train_boss", "k_smooth_op", "k_last_corner",
        };

        public static IEnumerable<object[]> AllCards() => CardBook.All.Select(c => new object[] { c.Id });

        [Fact]
        public void EverySliceCardExistsAndNothingElse()
        {
            var ids = CardBook.All.Select(c => c.Id).OrderBy(x => x).ToArray();
            Assert.Equal(SliceStock.Concat(SliceKart).Concat(PoolStock).Concat(PoolKart).OrderBy(x => x).ToArray(), ids);
            Assert.Equal(38 + 47 + 13, ids.Length);
            Assert.Equal(72, SliceStock.Length + PoolStock.Length);
            Assert.Equal(26, SliceKart.Length + PoolKart.Length);
            Assert.True(CardBook.All.Count(c => c.Rarity == Rarity.Rare) >= 12);
        }

        [Theory]
        [MemberData(nameof(AllCards))]
        public void CardIsCompleteData(string id)
        {
            var cd = CardBook.Get(id);
            Assert.False(string.IsNullOrWhiteSpace(cd.Name));
            Assert.False(string.IsNullOrWhiteSpace(cd.Text));
            Assert.False(string.IsNullOrWhiteSpace(cd.Real));
            Assert.NotNull(cd.Read);
            Assert.NotNull(cd.OnSuccess);
            Assert.NotNull(cd.OnCritSuccess);
            Assert.NotNull(cd.OnNeutral);
            Assert.Equal(cd.Kart, id.StartsWith("k_"));
            if (cd.Special) Assert.Equal(TossKind.None, cd.Toss);
            else Assert.NotEqual(TossKind.None, cd.Toss);
            if (cd.Kart) Assert.NotNull(cd.Next);
            if (cd.Next != null) foreach (var n in cd.Next) Assert.True(CardBook.Exists(n), n);
        }

        [Theory]
        [MemberData(nameof(AllCards))]
        public void OddsAreAProbabilityDistribution(string id)
        {
            var cd = CardBook.Get(id);
            var r = Scenario.Green(cd.Kart ? "hollow" : "carver");
            var o = r.ComputeOdds(cd, r.Ctx());
            Assert.Equal(1.0, o.P.Sum(), 9);
            Assert.All(o.P, p => Assert.True(p >= -1e-12));
            Assert.True(o.Succ <= r.Bal.OddsCap + 1e-9);
            if (!cd.CanWreck) Assert.Equal(0, o.Wreck);
            if (cd.NoFail) { Assert.Equal(0, o[Tier.Fail]); Assert.Equal(0, o[Tier.CritFail]); }
            Assert.InRange(o.Read, -100, 200);
        }

        // ---------------------------------------------------------------- what each card does

        sealed class Spec
        {
            public string Track = "carver";
            /// <summary>Play it on the grid before the green (restart cards).</summary>
            public bool Start;
            public Tier Tier = Tier.Success;
            public Action<Race> Setup;
            public Action<Race, Snap> Check;
        }

        sealed class Snap
        {
            public RaceCar Ahead, Behind;
            public int Mom, Hand, Heat, Tow, Fair;
            public double Tires, Damage;
            public int Wrecks;
        }

        static bool HasPace(RaceCar c, double m) => c.Effects.Exists(e => e.Kind == EffectKind.Pace && Math.Abs(e.Mult - m) < 1e-9);
        static bool HasWear(RaceCar c, double m) => c.Effects.Exists(e => e.Kind == EffectKind.Wear && Math.Abs(e.Mult - m) < 1e-9);
        static bool Slowed(RaceCar c) => c.Effects.Exists(e => e.Yield);
        static bool Passing(Race r, int n) => r.Me.Overtake != null && r.Me.Overtake.Left == n - 1;
        static double BlockLeft(RaceCar c, Race r) => c.Effects.Where(e => e.Kind == EffectKind.Block).Select(e => e.Until - r.T).DefaultIfEmpty(0).Max();

        static readonly Dictionary<string, Spec> Specs = new Dictionary<string, Spec>
        {
            ["tuck_in"] = new Spec { Check = (r, s) => { Assert.True(HasPace(r.Me, 1.03)); Assert.Equal(s.Mom + 1, r.Momentum); } },
            ["bump_draft"] = new Spec { Check = (r, s) => { Assert.True(HasPace(r.Me, 1.05)); Assert.True(HasPace(s.Ahead, 1.03)); TireCost(r, s, 0); } },
            ["side_draft"] = new Spec { Check = (r, s) => { Assert.True(Slowed(s.Ahead)); Assert.True(HasPace(r.Me, 1.02)); } },
            ["slingshot"] = new Spec { Setup = r => r.Momentum = 2, Check = (r, s) => { Assert.True(Passing(r, 1)); Assert.Equal(0, r.Momentum); } },
            ["draft_train"] = new Spec { Check = (r, s) => Assert.True(Passing(r, 2)) },
            ["dive_bomb"] = new Spec { Tier = Tier.Fail, Check = (r, s) => { Assert.True(r.Me.Damage > s.Damage); Assert.True(r.Me.Zones.Side > 0); TireCost(r, s, 3); Assert.Equal(s.Heat + 1, r.Heat); } },
            ["high_line"] = new Spec { Check = (r, s) => Assert.True(Passing(r, 1)) },
            ["bump_run"] = new Spec { Check = (r, s) => { Assert.True(Passing(r, 1)); Assert.True(Slowed(s.Ahead)); } },
            ["crossover"] = new Spec { Setup = r => { r.LostTo = r.AheadOf(r.Me); r.LostAt = r.T; }, Check = (r, s) => Assert.True(Passing(r, 1)) },
            ["block"] = new Spec { Setup = Scenario.CarBehind, Check = (r, s) => Assert.InRange(BlockLeft(r.Me, r), 19, 20) },
            ["clear_air"] = new Spec { Setup = r => { var a = r.AheadOf(r.Me); a.Dist += 0.1; }, Check = (r, s) => Assert.True(HasPace(r.Me, 1.025)) },
            ["save_tires"] = new Spec { Check = (r, s) => { Assert.True(HasWear(r.Me, 0.5)); Assert.True(HasPace(r.Me, 0.99)); } },
            ["push_limit"] = new Spec { Tier = Tier.Fail, Check = (r, s) => { TireCost(r, s, 5); Assert.True(r.Me.Damage > s.Damage); Assert.True(Slowed(r.Me)); } },
            ["hot_laps"] = new Spec { Check = (r, s) => { Assert.True(HasPace(r.Me, 1.04)); Assert.True(r.Hand.Count >= s.Hand); } },
            ["spotter_focus"] = new Spec { Check = (r, s) => Assert.Equal(15, r.Buffs.Single().V) },
            ["regroup"] = new Spec { Setup = r => r.Momentum = 1, Check = (r, s) => { Assert.True(r.Hand.Count >= s.Hand + 1); Assert.Equal(0, r.Momentum); } },
            ["restart_jump"] = new Spec { Start = true, Check = (r, s) => Assert.True(Passing(r, 2)) },
            ["choose_lane"] = new Spec { Setup = Scenario.ToCaution, Check = (r, s) => { Assert.Equal(20, r.RestartBuff); Assert.Equal(1, r.StartGain); } },
            ["fast_stop"] = new Spec { Setup = Scenario.ToCaution, Check = (r, s) => Assert.Equal(2, r.PitBonus) },
            ["send_it"] = new Spec { Tier = Tier.CritFail, Check = (r, s) => { Assert.Equal(s.Wrecks + 1, r.Wrecks); Assert.True(r.Me.Damage > s.Damage); Assert.Equal(s.Heat + 2, r.Heat); } },
            ["stay_out"] = new Spec { Setup = Scenario.ToCaution, Check = (r, s) => { Assert.Equal(PitService.Stay, r.Caution.Mine); Assert.Equal(1, r.StartGain); Assert.Equal(10, r.RestartBuff); } },
            ["evade"] = new Spec { Check = (r, s) => Assert.True(HasPace(r.Me, 1.02)) },
            ["hold_line"] = new Spec { Setup = r => { Scenario.CarBehind(r); r.SideBy = r.BehindOf(r.Me); }, Check = (r, s) => Assert.Equal(Tier.Success, r.HoldTier) },
            ["reel_in"] = new Spec { Check = (r, s) => Assert.True(HasPace(r.Me, 1.10)) },
            ["tape_grille"] = new Spec { Tier = Tier.CritFail, Check = (r, s) => { Assert.True(r.Me.Damage >= s.Damage + 20); Assert.True(r.Me.Zones.Nose > 0); } },
            ["k_tow"] = new Spec { Track = "hollow", Check = (r, s) => { Assert.Equal(s.Tow + 1, r.Tow); Assert.True(HasPace(r.Me, 1.03)); } },
            ["k_push"] = new Spec { Track = "hollow", Tier = Tier.Neutral, Check = (r, s) => { Assert.Equal(s.Fair + 1, r.Fairing); Assert.True(HasPace(r.Me, 1.01)); } },
            ["k_pullout"] = new Spec { Track = "hollow", Setup = r => r.Tow = 2, Check = (r, s) => { Assert.Equal(1, r.Tow); Assert.True(Passing(r, 1)); } },
            ["k_show"] = new Spec { Track = "hollow", Check = (r, s) => Assert.True(r.Covering(s.Ahead)) },
            ["k_switch"] = new Spec { Track = "hollow", Check = (r, s) => Assert.True(Passing(r, 1)) },
            ["k_outside"] = new Spec { Track = "hollow", Check = (r, s) => { Assert.True(Passing(r, 1)); Assert.True(r.OutsideFresh); } },
            ["k_owninside"] = new Spec { Track = "hollow", Setup = r => r.KOutAt = r.T, Check = (r, s) => { Assert.True(Passing(r, 1)); Assert.False(r.OutsideFresh); } },
            ["k_latebrake"] = new Spec { Track = "hollow", Tier = Tier.CritSuccess, Setup = r => r.Tow = 3, Check = (r, s) => { Assert.Equal(0, r.Tow); Assert.True(Passing(r, 2)); } },
            ["k_door"] = new Spec { Track = "hollow", Tier = Tier.Fail, Check = (r, s) => { Assert.Equal(s.Fair + 2, r.Fairing); Assert.True(r.Me.Damage > s.Damage); } },
            ["k_cover"] = new Spec { Track = "hollow", Setup = Scenario.CarBehind, Check = (r, s) => Assert.InRange(BlockLeft(r.Me, r), 17, 18) },
            ["k_smooth"] = new Spec { Track = "hollow", Check = (r, s) => { Assert.True(HasPace(r.Me, 1.03)); Assert.True(HasWear(r.Me, 0.6)); } },
            ["k_limit"] = new Spec { Track = "hollow", Check = (r, s) => Assert.True(HasPace(r.Me, 1.05)) },
            ["k_board"] = new Spec { Track = "hollow", Check = (r, s) => Assert.Equal(18, r.Buffs.Single().V) },
            // board Q169
            ["ride_bumper"] = new Spec { Check = (r, s) => { Assert.True(HasPace(r.Me, 1.025)); Assert.True(Slowed(s.Ahead)); } },
            ["fuel_draft"] = new Spec { Check = (r, s) => { Assert.True(HasPace(r.Me, 1.015)); Assert.True(HasWear(r.Me, 0.75)); } },
            ["run_down"] = new Spec { Setup = r => GapAhead(r, 1.5), Check = (r, s) => Assert.True(HasPace(r.Me, 1.04)) },
            ["pull_alongside"] = new Spec { Check = (r, s) => Assert.True(Passing(r, 1)) },
            ["lead_draft"] = new Spec { Setup = r => { Scenario.CarBehind(r); ToFront(r); }, Check = (r, s) => { Assert.True(HasPace(r.Me, 1.025)); Assert.InRange(BlockLeft(r.Me, r), 9, 10); } },
            ["freight_train"] = new Spec { Check = (r, s) => Stance(r, s, PoolCards.FreightTrain, "tuck_in", CardFamily.Draft) },
            ["late_apex"] = new Spec { Check = (r, s) => { Assert.True(Passing(r, 1)); TireCost(r, s, 0); } },
            ["go_around"] = new Spec { Check = (r, s) => Assert.True(Passing(r, 1)) },
            ["fake_switch"] = new Spec { Check = (r, s) => { Assert.True(Slowed(s.Ahead)); var b = r.Buffs.Single(); Assert.Equal(12, b.V); Assert.Equal(CardFamily.Pass, b.Family); Assert.Equal(s.Heat, r.Heat); } },
            ["rub_racing"] = new Spec { Check = (r, s) => { Assert.True(Slowed(s.Ahead)); Assert.True(HasPace(r.Me, 1.02)); } },
            ["corner_exit"] = new Spec { Check = (r, s) => Assert.True(Passing(r, 1)) },
            ["slide_job"] = new Spec { Check = (r, s) => { Assert.True(Passing(r, 1)); Assert.True(Slowed(s.Ahead)); } },
            ["three_wide"] = new Spec { Setup = r => ToMid(r), Check = (r, s) => Assert.True(Passing(r, 2)) },
            ["chrome_horn"] = new Spec { Check = (r, s) => Stance(r, s, PoolCards.ChromeHorn, "dive_bomb", CardFamily.Pass) },
            ["cover_bottom"] = new Spec { Setup = Scenario.CarBehind, Tier = Tier.Fail, Check = (r, s) => { Assert.True(Slowed(r.Me)); Assert.False(CardBook.Get("cover_bottom").CanWreck); } },
            ["kill_run"] = new Spec { Setup = Scenario.CarBehind, Check = (r, s) => Assert.True(Slowed(s.Behind)) },
            ["hold_lane"] = new Spec { Setup = r => { Scenario.CarBehind(r); r.SideBy = r.BehindOf(r.Me); }, Check = (r, s) => { Assert.InRange(BlockLeft(r.Me, r), 9, 10); Assert.True(HasPace(r.Me, 1.01)); } },
            ["drive_mirror"] = new Spec { Setup = Scenario.CarBehind, Check = (r, s) => { Assert.InRange(BlockLeft(r.Me, r), 19, 20); Assert.True(HasPace(r.Me, 0.99)); } },
            ["own_race"] = new Spec { Check = (r, s) => { Assert.True(HasPace(r.Me, 1.015)); Assert.True(HasWear(r.Me, 0.85)); Assert.True(CardBook.Get("own_race").NoFail); } },
            ["manage_gap"] = new Spec { Setup = r => GapBehind(r, 1.5), Check = (r, s) => Assert.True(HasPace(r.Me, 1.02)) },
            ["pinch_exit"] = new Spec { Setup = Scenario.CarBehind, Check = (r, s) => { Assert.True(Slowed(s.Behind)); Assert.InRange(BlockLeft(r.Me, r), 9, 10); } },
            ["iron_wall"] = new Spec { Check = (r, s) => Stance(r, s, PoolCards.IronWall, "block", CardFamily.Defend) },
            ["feather"] = new Spec { Check = (r, s) => { Assert.True(HasWear(r.Me, 0.6)); Assert.True(HasPace(r.Me, 0.995)); } },
            ["pedal_down"] = new Spec { Tier = Tier.Fail, Check = (r, s) => { TireCost(r, s, 2.5); Assert.True(r.Me.Damage > s.Damage); } },
            ["quali_trim"] = new Spec { Check = (r, s) => { Assert.True(HasPace(r.Me, 1.05)); Assert.True(r.Hand.Count >= s.Hand); } },
            ["long_run_setup"] = new Spec { Check = (r, s) =>
                {
                    Stance(r, s, PoolCards.LongRun, "save_tires", CardFamily.Car);
                    // a missed card costs half the tires from now on: a failed Push to the Limit's 5 becomes 2.5
                    var h = r.GiveCard("push_limit"); r.ForceNextTier = Tier.Fail; double t0 = r.Me.Tires;
                    Assert.Null(r.PlayCard(h.Uid)); int g = 0; while (r.Attempt != null && g++ < 200) r.Tick();
                    Assert.InRange(t0 - r.Me.Tires, 2.5, 3.5);
                } },
            ["brake_bias"] = new Spec { Check = (r, s) => { var b = r.Buffs.Single(); Assert.Equal(10, b.V); Assert.Equal(CardFamily.Pass, b.Family); } },
            ["cool_brakes"] = new Spec { Setup = r => r.AddDamage(r.Me, 20, 1, 0, 0), Check = (r, s) => Assert.True(r.Me.Damage <= s.Damage - 5.9) },
            ["smooth_inputs"] = new Spec { Setup = r => r.FocusMeter = 0.5, Check = (r, s) => { Assert.True(HasWear(r.Me, 0.7)); Assert.True(r.FocusMeter >= 0.7); } },
            ["clean_lap"] = new Spec { Check = (r, s) => { Assert.True(HasPace(r.Me, 1.02)); Assert.Equal(s.Mom + 1, r.Momentum); } },
            ["track_bar"] = new Spec { Setup = r => r.AddDamage(r.Me, 20, 0, 1, 0), Check = (r, s) => { Assert.True(r.Me.Damage <= s.Damage - 5.9); Assert.True(HasPace(r.Me, 1.015)); } },
            ["clear_high"] = new Spec { Check = (r, s) => { Assert.True(r.Hand.Count >= s.Hand + 1); Assert.Equal(6, r.Buffs.Single().V); } },
            ["chief_plan"] = new Spec { Setup = r => r.FocusMeter = 0.5, Check = (r, s) => { Assert.Equal(s.Mom + 1, r.Momentum); Assert.True(r.FocusMeter >= 0.64); } },
            ["radio_check"] = new Spec { Setup = r => r.Heat = 3, Check = (r, s) => { Assert.Equal(1, r.Heat); Assert.True(r.Hand.Count >= s.Hand + 1); } },
            ["second_wind"] = new Spec { Setup = r => r.FocusMeter = 0.1, Check = (r, s) => { Assert.Equal(1, r.FocusMeter); Assert.True(r.Hand.Count >= s.Hand + 2); } },
            ["cool_head"] = new Spec { Setup = r => r.Heat = 3, Check = (r, s) =>
                {
                    Assert.Same(PoolCards.CoolHead, r.Stance); Assert.Equal(1, r.Heat);
                    // Heat 1 now costs a passing card 1 instead of 3
                    var o = r.ComputeOdds(CardBook.Get("dive_bomb"), r.Ctx());
                    Assert.Equal(-1, o.Mods["heat"]);
                } },
            ["outside_restart"] = new Spec { Start = true, Check = (r, s) => Assert.True(Passing(r, 1)) },
            ["push_restart"] = new Spec { Start = true, Check = (r, s) => Assert.True(HasPace(r.Me, 1.05)) },
            ["restart_ace"] = new Spec { Check = (r, s) => Stance(r, s, PoolCards.RestartAce, null, CardFamily.Restart) },
            ["warm_tires"] = new Spec { Setup = Scenario.ToCaution, Check = (r, s) => Assert.Equal(12, r.RestartBuff) },
            ["two_tires"] = new Spec { Setup = Scenario.ToCaution, Check = (r, s) => { Assert.Equal(PitService.Two, r.Caution.Mine); Assert.Equal(1, r.StartGain); } },
            ["crew_huddle"] = new Spec { Setup = r => { r.AddDamage(r.Me, 20, 0, 1, 0); Scenario.ToCaution(r); }, Check = (r, s) => { Assert.True(r.Me.Damage <= s.Damage - 7.9); Assert.Equal(1, r.PitBonus); } },
            ["last_lap_lunge"] = new Spec { Setup = r => LastLap(r), Check = (r, s) => Assert.True(Passing(r, 2)) },
            ["all_in"] = new Spec { Check = (r, s) =>
                {
                    Stance(r, s, PoolCards.AllIn, "send_it", CardFamily.Risk);
                    Assert.Equal(-3, r.ComputeOdds(CardBook.Get("tuck_in"), r.Ctx()).Mods["stance"]);
                } },
            ["banzai"] = new Spec { Check = (r, s) => Assert.True(HasPace(r.Me, 1.07)) },
            ["wild_line"] = new Spec { Check = (r, s) => Assert.True(Passing(r, 1)) },
            ["apron_dive"] = new Spec { Check = (r, s) => Assert.True(Passing(r, 1)) },
            ["k_pair"] = new Spec { Track = "hollow", Check = (r, s) => { Assert.Equal(s.Tow + 1, r.Tow); Assert.True(HasPace(r.Me, 1.03)); Assert.True(HasPace(s.Ahead, 1.03)); } },
            ["k_cutback"] = new Spec { Track = "hollow", Check = (r, s) => Assert.True(Passing(r, 1)) },
            ["k_dummy"] = new Spec { Track = "hollow", Check = (r, s) => { Assert.True(r.Covering(s.Ahead)); Assert.True(Slowed(s.Ahead)); Assert.Equal(s.Heat, r.Heat); } },
            ["k_squeeze"] = new Spec { Track = "hollow", Setup = Scenario.CarBehind, Check = (r, s) => { Assert.InRange(BlockLeft(r.Me, r), 11, 12); Assert.True(Slowed(s.Behind)); } },
            ["k_door_shut"] = new Spec { Track = "hollow", Setup = Scenario.CarBehind, Check = (r, s) => Assert.InRange(BlockLeft(r.Me, r), 14, 15) },
            ["k_tires_in"] = new Spec { Track = "hollow", Check = (r, s) => { Assert.True(HasWear(r.Me, 0.6)); Assert.True(HasPace(r.Me, 1.01)); } },
            ["k_kerb"] = new Spec { Track = "hollow", Check = (r, s) => Assert.True(HasPace(r.Me, 1.035)) },
            ["k_wrench"] = new Spec { Track = "hollow", Setup = r => { r.AddDamage(r.Me, 20, 1, 0, 0); r.Fairing = 2; }, Check = (r, s) => { Assert.True(r.Me.Damage <= s.Damage - 7.9); Assert.Equal(1, r.Fairing); } },
            ["k_breath"] = new Spec { Track = "hollow", Setup = r => r.FocusMeter = 0.5, Check = (r, s) => { Assert.Equal(10, r.Buffs.Single().V); Assert.True(r.FocusMeter >= 0.74); } },
            ["k_kamikaze"] = new Spec { Track = "hollow", Check = (r, s) => Assert.True(Passing(r, 1)) },
            ["k_train_boss"] = new Spec { Track = "hollow", Check = (r, s) =>
                {
                    Assert.Same(KartPoolCards.TrainBoss, r.Stance);
                    var h = r.GiveCard("k_tow"); r.ForceNextTier = Tier.Success; int tow = r.Tow;
                    Assert.Null(r.PlayCard(h.Uid)); int g = 0; while (r.Attempt != null && g++ < 200) r.Tick();
                    Assert.True(r.Tow >= Math.Min(3, tow + 2), $"tow {tow} -> {r.Tow}");
                } },
            ["k_smooth_op"] = new Spec { Track = "hollow", Check = (r, s) => Stance(r, s, KartPoolCards.SmoothOperator, "k_smooth", CardFamily.Car) },
            ["k_last_corner"] = new Spec { Track = "hollow", Setup = r => LastLap(r, 0.5), Check = (r, s) => Assert.True(Passing(r, 1)) },
        };

        [Fact]
        public void OneSignatureCardARace()
        {
            var r = Scenario.Green("carver");
            var h = r.GiveCard("iron_wall"); r.ForceNextTier = Tier.Neutral;
            Assert.Null(r.PlayCard(h.Uid)); int g = 0; while (r.Attempt != null && g++ < 200) r.Tick();
            Assert.Same(PoolCards.IronWall, r.Stance); Assert.Equal(0.5, r.StanceLevel);
            // half strength: Defending +5, and no Momentum for landed Defending cards
            Assert.Equal(5, r.ComputeOdds(CardBook.Get("block"), r.Ctx()).Mods["stance"]);
            var h2 = r.GiveCard("all_in");
            Assert.Equal("One signature card a race", r.CardBlock(h2));
            Assert.True(CardBook.All.Where(c => c.Stance != null).All(c => c.NoFail && c.Rarity == Rarity.Rare));
        }

        [Fact]
        public void EveryCardHasAnOutcomeTest() => Assert.Equal(CardBook.All.Select(c => c.Id).OrderBy(x => x), Specs.Keys.OrderBy(x => x));

        [Theory]
        [MemberData(nameof(AllCards))]
        public void CardDoesWhatItSays(string id)
        {
            var sp = Specs[id];
            var r = sp.Start ? Scenario.Make(sp.Track) : Scenario.Green(sp.Track);
            if (sp.Start) { r.Tick(); r.Hand.Clear(); }
            sp.Setup?.Invoke(r);
            var snap = new Snap
            {
                Ahead = r.AheadOf(r.Me), Behind = r.BehindOf(r.Me), Mom = r.Momentum, Heat = r.Heat, Tow = r.Tow, Fair = r.Fairing,
                Tires = r.Me.Tires, Damage = r.Me.Damage, Wrecks = r.Wrecks,
            };
            var h = r.GiveCard(id);
            Assert.Null(r.CardBlock(h));
            r.ForceNextTier = sp.Tier;
            Assert.Null(r.PlayCard(h.Uid));
            snap.Hand = r.Hand.Count;
            if (CardBook.Get(id).MomCost > 0) snap.Mom = r.Momentum;
            var tires = r.Me.Tires;
            int guard = 0;
            while (r.Attempt != null && guard++ < 200) r.Tick();
            Assert.Null(r.Attempt);
            var res = r.Log.Last(e => e.Kind == RaceEventKind.CardResolved || e.Kind == RaceEventKind.CardReturned);
            Assert.Equal(RaceEventKind.CardResolved, res.Kind);
            Assert.Equal(id, res.Card);
            Assert.Contains(CardRules.TierName(sp.Tier), res.Text);
            snap.Tires = tires;
            sp.Check(r, snap);
        }

        /// <summary>A stance landed: it's set at full strength, gave its Momentum, and a card of its family now reads +Bonus.</summary>
        static void Stance(Race r, Snap s, StanceDef st, string probe, CardFamily fam)
        {
            Assert.Same(st, r.Stance); Assert.Equal(1, r.StanceLevel); Assert.Equal(s.Mom + 1, r.Momentum);
            Assert.True(st.Helps(fam));
            if (probe != null) Assert.Equal(st.Bonus, r.ComputeOdds(CardBook.Get(probe), r.Ctx()).Mods["stance"]);
            Assert.Contains(r.Log, e => e.Kind == RaceEventKind.Stance);
        }

        /// <summary>Move the whole field so your car is on the last laps (everyone keeps their gaps).</summary>
        static void LastLap(Race r, double left = 1.5)
        {
            double d = r.Track.Laps - left - r.Me.Dist;
            foreach (var c in r.Order) c.Dist += d;
        }

        /// <summary>Your car mid-pack with two cars right ahead (Three Wide needs P3 or worse).</summary>
        static void ToMid(Race r)
        {
            int i = r.Order.IndexOf(r.Me);
            if (i >= 2) return;
            var me = r.Me; r.Order.RemoveAt(i); r.Order.Insert(3, me);
            for (int k = 0; k < r.Order.Count; k++) r.Order[k].Dist = r.Order[0].Dist - k * r.MinGap * 1.3;
        }

        /// <summary>Your car in the top 5 with a car right behind.</summary>
        static void ToFront(Race r)
        {
            int i = r.Order.IndexOf(r.Me);
            if (i < 4) return;
            var me = r.Me; r.Order.RemoveAt(i); r.Order.Insert(2, me);
            for (int k = 0; k < r.Order.Count; k++) r.Order[k].Dist = r.Order[0].Dist - k * r.MinGap * 1.3;
        }

        static void GapAhead(Race r, double sec) { var a = r.AheadOf(r.Me); a.Dist = r.Me.Dist + sec / r.Track.LapTime; }
        static void GapBehind(Race r, double sec) { Scenario.CarBehind(r); var b = r.BehindOf(r.Me); b.Dist = r.Me.Dist - sec / r.Track.LapTime; }

        /// <summary>Tires lost since the card was played, less up to 1.5 for normal wear during its setup seconds.</summary>
        static void TireCost(Race r, Snap s, double cost) => Assert.InRange(s.Tires - r.Me.Tires, cost, cost + 1.5);
    }

    /// <summary>Races set up for card tests: green flag, your car mid-pack with cars close ahead and behind.</summary>
    public static class Scenario
    {
        public static PlayerLoadout Plain(bool kart) => new PlayerLoadout { Deck = new List<string>(kart ? CardBook.KartBase : CardBook.StockBase) };

        public static Race Make(string track, PlayerLoadout l = null, uint seed = 61, PitPolicy pit = PitPolicy.Bot)
        {
            var t = Tracks.ById(track);
            var s = RaceSetup.Quick(t, seed, l ?? Plain(t.Kart));
            s.PitPolicy = pit;
            return new Race(s) { Log = new List<RaceEvent>() };
        }

        public static Race Green(string track, PlayerLoadout l = null, uint seed = 61)
        {
            var r = Make(track, l, seed);
            while (r.Phase != RacePhase.Green) r.Tick();
            r.Tick();
            r.Hand.Clear();
            return r;
        }

        /// <summary>Drop the car ahead in behind you (your car starts at the back on some seeds).</summary>
        public static void CarBehind(Race r)
        {
            if (r.BehindOf(r.Me) != null) return;
            var a = r.AheadOf(r.Me);
            a.Dist = r.Me.Dist - r.MinGap * 1.3;
            int i = r.Order.IndexOf(a);
            r.Order[i] = r.Me; r.Order[i + 1] = a;
        }

        public static void ToCaution(Race r)
        {
            r.StartCaution("test");
            r.Tick();
        }
    }
}
