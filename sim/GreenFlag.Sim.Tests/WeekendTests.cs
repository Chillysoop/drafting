using System;
using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Board Q173: skip to the next battle (and to the restart under caution) and fast race weekends.</summary>
    public class WeekendTests
    {
        const double Frame = 1 / 60.0;

        static Race Quick(string track, uint seed, PitPolicy pol = PitPolicy.Bot)
        {
            var rs = RaceSetup.Quick(Tracks.ById(track), seed, PlayerLoadout.ForPersona(PlayDesk.PersonaFor(Tracks.ById(track), "drafter")));
            rs.PitPolicy = pol;
            return new Race(rs);
        }

        /// <summary>A whole race that skips whenever it can (setting the bot's caution call first), with each skip's end reason.</summary>
        static (Race r, List<(double from, double to, bool caution, string why)> skips) SkipAll(string track, uint seed)
        {
            var r = Quick(track, seed);
            var list = new List<(double, double, bool, string)>();
            double from = 0; bool caution = false;
            for (int i = 0; i < 200000 && !r.Done; i++)
            {
                r.Tick();
                if (r.Skipping)
                {
                    var why = r.SkipStep();
                    if (why != null) list.Add((from, r.T, caution, why));
                    continue;
                }
                if (r.SkipStart() == null) { from = r.T; caution = r.Phase == RacePhase.Caution; }
            }
            return (r, list);
        }

        // ================================================================== skip: the rule

        [Fact]
        public void Karts_never_skip()
        {
            var r = Quick("bramble", 61);
            for (int i = 0; i < 20 * 40; i++) r.Tick();
            Assert.False(r.SkipOn);
            Assert.NotNull(r.SkipBlock());
            Assert.NotNull(r.SkipStart());
            Assert.False(r.Skipping);
        }

        [Fact]
        public void No_skip_before_the_green_or_on_the_white_flag_lap()
        {
            var r = Quick("carver", 61);
            Assert.Equal("Not on green yet", r.SkipBlock());
            for (int i = 0; i < 200000 && !r.Done; i++)
            {
                r.Tick();
                if (r.LapOf(r.Leader) > r.Track.Laps - SkipRules.FinalLaps && !r.Done) { Assert.NotNull(r.SkipBlock()); }
            }
        }

        [Fact]
        public void A_skip_never_starts_in_a_battle_and_a_green_skip_ends_at_one_or_at_its_limit()
        {
            int battles = 0;
            foreach (var t in new[] { "carver", "mill", "harbor", "gran" })
                for (uint s = 61; s < 64; s++)
                {
                    var (r, skips) = SkipAll(t, s);
                    Assert.True(skips.Count > 0, $"{t} seed {s}: never quiet enough to skip");
                    foreach (var k in skips.Where(k => !k.caution))
                    {
                        Assert.True(k.to - k.from <= SkipRules.MaxSec + 0.06, $"{t} seed {s}: a green skip ran {k.to - k.from:F1} s");
                        if (k.why.StartsWith("Battle", StringComparison.Ordinal)) battles++;
                    }
                    Assert.Equal(skips.Count, r.SkipCount);
                    Assert.Equal(skips.Sum(k => k.to - k.from), r.SkipSecs, 3);
                }
            Assert.True(battles > 0, "no skip ever ended at a battle");
        }

        [Fact]
        public void Skip_start_needs_nobody_within_the_battle_gap()
        {
            var r = Quick("carver", 61);
            for (int i = 0; i < 200000 && !r.Done; i++)
            {
                r.Tick();
                if (r.Phase != RacePhase.Green || r.Me.Pit != null) continue;
                var near = r.BattleCar(out double g);
                if (near != null) { Assert.True(Math.Abs(g) <= SkipRules.BattleGap); Assert.NotNull(r.SkipBlock()); }
                else if (r.SkipBlock() == null) Assert.Null(r.BattleCar(out _));
            }
        }

        [Fact]
        public void Under_caution_a_skip_runs_to_the_restart_or_your_stop()
        {
            int seen = 0;
            foreach (var t in new[] { "carver", "mill", "iron", "harbor", "cedar", "gran" })
                for (uint s = 61; s < 66; s++)
                {
                    var (_, skips) = SkipAll(t, s);
                    foreach (var k in skips.Where(k => k.caution))
                    {
                        seen++;
                        Assert.Contains(k.why, new[] { "Restart: back to green", "Another caution", "Pit stop", "White flag", "The race is over", "A risky crew call is on the radio", "Wreck ahead", "You're out of the race" });
                    }
                }
            Assert.True(seen > 0, "no caution was ever skipped");
        }

        [Fact]
        public void A_green_skip_presses_PIT_on_the_crew_chiefs_plan_lap_and_stops_at_pit_road()
        {
            int stops = 0;
            foreach (var t in new[] { "carver", "mill", "harbor", "iron" })
                for (uint s = 61; s < 65; s++)
                {
                    var r = Quick(t, s);
                    for (int i = 0; i < 200000 && !r.Done; i++)
                    {
                        r.Tick();
                        if (r.Skipping)
                        {
                            bool wasPlan = r.Phase == RacePhase.Green && r.Me.Pit == null && r.MyPlan is PitPlan p && r.LapOf(r.Me) >= p.Lap;
                            var why = r.SkipStep();
                            if (wasPlan) Assert.True(r.PitRequest != null || r.Me.Pit != null || !r.Skipping || why != null);
                            if (why == "Pit stop" && !r.SkipToRestart) stops++;
                            continue;
                        }
                        if (r.Me.Pit == null && r.PitGame == null) r.SkipStart();
                    }
                }
            Assert.True(stops > 0, "no green skip ever ran into a pit stop");
        }

        [Fact]
        public void Skipping_plays_no_cards_and_changes_nothing_else()
        {
            // a hands-off race is the same race whether or not it skips, as long as no skip pressed PIT for the plan lap
            int same = 0;
            foreach (var t in new[] { "carver", "talon", "ridge", "mill", "cedar" })
                for (uint s = 61; s < 64; s++)
                {
                    var a = Quick(t, s, PitPolicy.Chief);
                    var b = Quick(t, s, PitPolicy.Chief);
                    for (int i = 0; i < 200000 && !a.Done; i++) a.Tick();
                    bool pressed = false;
                    for (int i = 0; i < 200000 && !b.Done; i++)
                    {
                        b.Tick();
                        bool before = b.PitRequest != null;
                        if (b.Skipping) b.SkipStep(); else b.SkipStart();
                        if (!before && b.PitRequest != null) pressed = true;
                    }
                    Assert.True(b.SkipCount > 0, $"{t} seed {s}: no skips");
                    Assert.Equal(0, b.PlayerPlays);
                    if (pressed) continue;
                    Assert.Equal(a.Fingerprint(), b.Fingerprint());
                    same++;
                }
            Assert.True(same > 0, "every race pressed PIT during a skip");
        }

        // ================================================================== skip: the HUD

        sealed class Rig
        {
            public PlayDesk D;
            public HudReadouts Ro = new HudReadouts();
            public HudLayout L = new HudLayout();
            public HudInput In;
            public Race R => D.Race;
            public void Step(int frames = 1) { for (int i = 0; i < frames; i++) { D.Frame(Frame); Ro.Update(D); L.Update(1920, 1080, D, Ro); } }
        }

        static Rig Desk(string track, uint seed = 61)
        {
            var d = new PlayDesk(new RaceDriver(PlayDesk.NewRace(Tracks.ById(track), seed))) { BeatPause = false };
            var g = new Rig { D = d };
            g.In = new HudInput(d, g.L);
            return g;
        }

        /// <summary>Runs until the skip key is up (quiet on green).</summary>
        static void UntilQuiet(Rig g)
        {
            for (int i = 0; i < 60 * 600 && !(g.L.SkipShown && g.R.Phase == RacePhase.Green); i++)
            {
                g.Step();
                if (g.R.Holding) g.D.PitGo();
            }
            Assert.True(g.L.SkipShown, "the race was never quiet");
        }

        [Fact]
        public void The_skip_key_shows_when_quiet_fast_forwards_and_hands_back_with_a_toast()
        {
            var g = Desk("carver");
            UntilQuiet(g);
            var box = g.L.PitBoxes.First(b => b.hit.Kind == HitKind.Skip);
            Assert.Equal("Skip to next battle", box.label);
            Assert.Equal(HitKind.Skip, g.L.HitTest(box.box.CX, box.box.CY, g.D).Kind);
            g.In.Down(box.box.CX, box.box.CY); g.In.Up(box.box.CX, box.box.CY);
            Assert.True(g.D.Skipping);
            double t0 = g.R.T;
            g.Step();
            Assert.Equal(SkipRules.Speed, g.D.Driver.TimeScale * g.D.Driver.Speed, 6);
            for (int i = 0; i < 60 * 60 && g.D.Skipping; i++) { g.Step(); if (g.R.Holding) g.D.PitGo(); }
            Assert.False(g.D.Skipping);
            Assert.True(g.R.T - t0 > 0);
            Assert.NotNull(g.D.SkipEnded);
            Assert.Equal("Back to racing", g.D.Toast?.Title);
            Assert.Equal(1, g.D.Skips);
        }

        [Fact]
        public void K_toggles_a_skip_and_picking_a_card_takes_over()
        {
            var g = Desk("carver", 62);
            UntilQuiet(g);
            g.In.Key(HudKey.Skip, true);
            Assert.True(g.D.Skipping);
            g.In.Key(HudKey.Skip, true);
            Assert.False(g.D.Skipping);
            Assert.Equal("You took over", g.D.SkipEnded);
            UntilQuiet(g);
            g.In.Key(HudKey.Skip, true);
            Assert.True(g.D.Skipping);
            var h = g.R.GiveCard("tuck_in");
            g.D.Select(h.Uid);
            Assert.False(g.D.Skipping);
            Assert.Equal("You picked a card", g.D.SkipEnded);
        }

        [Fact]
        public void No_beat_pause_while_skipping()
        {
            var g = Desk("carver");
            g.D.BeatPause = true;
            for (int i = 0; i < 60 * 600 && !(g.L.SkipShown && g.R.Phase == RacePhase.Green && !g.D.Driver.Paused); i++)
            {
                g.Step();
                if (g.D.BeatPaused) g.D.TogglePause();
                if (g.R.Holding) g.D.PitGo();
            }
            int beats = g.R.Beats;
            g.D.Skip();
            for (int i = 0; i < 60 * 60 && g.D.Skipping; i++) { g.Step(); Assert.False(g.D.BeatPaused); }
            Assert.True(g.R.Beats >= beats);
        }

        [Fact]
        public void Right_stick_click_is_skip_on_every_pad_and_K_on_the_keyboard()
        {
            foreach (var st in new[] { PadStyle.Xbox, PadStyle.PlayStation, PadStyle.Nintendo })
                Assert.Equal(PadButton.Skip, PadMap.Of(st, PadPhysical.RightStick));
            Assert.Equal("K", PadGlyphs.Of(PadStyle.Keyboard, PadButton.Skip));
            Assert.Equal("RS", PadGlyphs.Of(PadStyle.Xbox, PadButton.Skip));
            Assert.Equal("R3", PadGlyphs.Of(PadStyle.PlayStation, PadButton.Skip));
            var g = Desk("carver");
            UntilQuiet(g);
            var pad = new PadInput(g.D, g.L, g.In);
            pad.Press(PadButton.Skip, true);
            Assert.True(g.D.Skipping);
            Assert.Contains(PadPrompts.For(pad, g.D, g.L), x => x.label == "Take over");
        }

        [Fact]
        public void No_skip_key_in_a_kart_race()
        {
            var g = Desk("bramble");
            for (int i = 0; i < 60 * 60; i++) { g.Step(); Assert.False(g.L.SkipShown); }
            Assert.NotNull(g.D.Skip());
            Assert.False(g.D.Skipping);
        }

        // ================================================================== fast weekends

        static Race RunRace(RaceSetup s)
        {
            s.PitPolicy = PitPolicy.Bot;
            var r = new Race(s);
            for (int i = 0; i < 200000 && !r.Done; i++) r.Tick();
            return r;
        }

        static CareerMenu FastCareer(string persona = "drafter", uint seed = 5)
        {
            var m = new CareerMenu { PickPersona = persona, NewSeed = seed };
            Assert.True(m.Press("title.more"));
            Assert.True(m.Press("title.fast"));
            Assert.True(m.Press("title.start"));
            return m;
        }

        [Fact]
        public void Fast_weekends_are_off_by_default_and_a_title_option()
        {
            var m = new CareerMenu { PickPersona = "drafter", NewSeed = 5 };
            Assert.Contains(m.Page().Sections.SelectMany(s => s.Items), i => i.Id == "title.more");
            m.Press("title.more");
            Assert.Contains(m.Page().Sections.SelectMany(s => s.Items), i => i.Id == "title.fast" && !i.On);
            m.Press("title.start");
            Assert.False(m.Career.Fast);
            Assert.Equal(CareerScreen.Garage, m.Screen);
            var f = FastCareer();
            Assert.True(f.Career.Fast);
            Assert.Equal(CareerScreen.Weekend, f.Screen);
        }

        [Fact]
        public void One_go_racing_signs_the_sponsor_builds_the_deck_qualifies_and_starts_the_race()
        {
            var m = FastCareer();
            var c = m.Career;
            Assert.Null(c.Sponsor);
            Assert.Null(c.CantFastRace);
            var best = c.BestSponsor();
            var page = m.Page();
            Assert.Equal("fast.go", page.Default);
            Assert.True(m.Press("fast.go"));
            Assert.NotNull(m.RaceWanted);
            Assert.Equal(best.Id, c.Sponsor.Id);
            Assert.True(c.DeckOk());
            Assert.Equal(DeckRules.Auto(c, c.NextTrack).OrderBy(x => x), c.Deck.OrderBy(x => x));
            Assert.True(c.QualiDone);
            Assert.False(c.Qual.Skip);   // a simmed run, not the grid by car ratings
            Assert.Equal(CareerScreen.Weekend, m.Screen);
            var race = RunRace(m.TakeRace());
            m.RaceFinished(race);
            Assert.Equal(CareerScreen.Reward, m.Screen);
            while (m.Career.Reward.Picked == null) m.Press("reward.skip");
            m.Press("reward.go");
            Assert.Equal(m.Career.Offers != null ? CareerScreen.Season : CareerScreen.Weekend, m.Screen);
        }

        [Fact]
        public void Keep_my_deck_races_your_own_deck()
        {
            var m = FastCareer();
            var c = m.Career;
            Assert.True(m.Press("fast.deck:mine"));
            Assert.True(c.FastOwnDeck);
            var mine = new List<string>(c.Deck);
            Assert.True(c.DeckOk());
            m.Press("fast.go");
            Assert.Equal(mine, c.Deck);
        }

        [Fact]
        public void An_event_still_waits_for_your_answer()
        {
            var m = FastCareer();
            var c = m.Career;
            c.Event = new OffTrackEvent { Id = "press", Season = c.Season, After = c.RaceIdx, Ctx = new CheckCtx { Ev = "press", Fin = 10, Start = 10, Exp = 10, Track = "Carver Motor Speedway", TrackId = "carver", Rival = "Cole Mercer" }, Ceil = 1200 };
            Assert.NotNull(c.CantFastRace);
            Assert.False(m.Page().CanPress("fast.go"));
            Assert.Equal("ev.open", m.Page().Default);
            Assert.True(m.Press("ev.open"));
            Assert.True(m.Press("ev.walk"));
            Assert.Equal(CareerScreen.Weekend, m.Screen);
            Assert.True(m.Press("fast.go"));
        }

        [Fact]
        public void The_garage_is_one_press_away_and_can_switch_fast_weekends_off()
        {
            var m = FastCareer();
            Assert.True(m.Press("garage"));
            Assert.Equal(CareerScreen.Garage, m.Screen);
            Assert.True(m.Press("deck"));
            Assert.True(m.Press("deck.done"));
            Assert.Equal(CareerScreen.Garage, m.Screen);
            Assert.True(new MenuFocus().Back(m));
            Assert.Equal(CareerScreen.Weekend, m.Screen);
            Assert.True(m.Press("deck"));
            Assert.True(m.Press("deck.done"));
            Assert.Equal(CareerScreen.Weekend, m.Screen);
            Assert.True(m.Press("drv"));
            Assert.True(m.Press("drv.back"));
            Assert.Equal(CareerScreen.Weekend, m.Screen);
            m.Press("garage");
            Assert.True(m.Press("fast.toggle"));
            Assert.False(m.Career.Fast);
            Assert.Equal(CareerScreen.Garage, m.Screen);
            Assert.False(m.Page().CanPress("weekend"));
            Assert.True(m.Press("fast.toggle"));
            Assert.Equal(CareerScreen.Weekend, m.Screen);
        }

        [Fact]
        public void Garage_skip_qualifying_is_the_same_tidy_run_as_fast_weekends()
        {
            // board Q215: skipping the mini-game in the garage costs no places, giving up halfway still grids by ratings
            var m = FastCareer();
            Assert.True(m.Press("fast.quali"));
            var twin = m.Career.Clone();
            Assert.True(m.Press("quali.skip"));
            Assert.Equal(CareerScreen.QualiDone, m.Screen);
            Assert.False(m.Career.Qual.Skip);
            twin.TidyQuali();
            Assert.Equal(twin.Qual.Pos, m.Career.Qual.Pos);
            var g = FastCareer();
            Assert.True(g.Press("fast.quali"));
            Assert.True(g.Press("quali.start"));
            Assert.True(g.Press("quali.giveup"));
            Assert.True(g.Career.Qual.Skip);
        }

        [Fact]
        public void Run_qualifying_yourself_from_the_weekend()
        {
            var m = FastCareer();
            Assert.True(m.Press("fast.quali"));
            Assert.Equal(CareerScreen.Quali, m.Screen);
            Assert.NotNull(m.Career.Sponsor);
            Assert.True(m.Press("quali.skip"));
            Assert.True(m.Press("quali.race"));
            Assert.NotNull(m.RaceWanted);
            Assert.Equal(CareerScreen.Weekend, m.Screen);
        }

        [Fact]
        public void Fast_weekends_save_and_load_and_old_saves_read_as_off()
        {
            var store = new MemorySaveStore();
            var m = new CareerMenu(new SaveSlots(store) { Now = () => new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc), Build = "test" }) { PickPersona = "drafter", NewSeed = 5 };
            m.Press("title.more");
            m.Press("title.fast");
            m.Press("title.start");
            m.Press("fast.deck:mine");
            m.Flush();
            var text = store.Files.Values.First(f => f.Contains("\"career\""));
            var g = CareerSave.Read(text);
            Assert.True(g.Career.Fast);
            Assert.True(g.Career.FastOwnDeck);
            Assert.Equal(14, CareerSave.Version);
            var m2 = new CareerMenu(new SaveSlots(store) { Build = "test" });
            Assert.True(m2.Load(1));
            Assert.Equal(CareerScreen.Weekend, m2.Screen);
            var old = CareerSave.Read(System.IO.File.ReadAllText(System.IO.Path.Combine(SaveDir(), "v13-drafter-garage.json")));
            Assert.Equal(13, old.LoadedFrom);
            Assert.False(old.Career.Fast);
        }

        static string SaveDir() => System.IO.Path.Combine(AppContext.BaseDirectory, "Saves");

        [Fact]
        public void The_menu_bot_plays_fast_careers_and_needs_fewer_presses()
        {
            int Presses(bool fast)
            {
                var m = new CareerMenu { PickPersona = "brawler", NewSeed = 7, PickFast = fast };
                var bot = new MenuBot { QualiSkill = fast ? null : "avg" };
                m = MenuBot.Run(m, 4, RunRace, bot);
                Assert.Equal(4, m.Career.Results.Count);
                Assert.Equal(fast, m.Career.Fast);
                return bot.Presses;
            }
            Assert.True(Presses(true) < Presses(false));
        }
    }
}
