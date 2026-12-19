using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Board Q162: the browser playtest fixes ported to Unity. The results-screen Upgrade report, the Hold the Line
    /// banners, the short title with More options and the tutorial button, first-time tips and the first-lap kart tutorial.</summary>
    public class PlaytestPortTests
    {
        static IEnumerable<MenuItem> Items(MenuPage p) => p.Sections.SelectMany(s => s.Items).Concat(p.Actions);

        // ------------------------------------------------------------------ the Upgrade report

        /// <summary>A career whose car has been upgraded runs one race through the menus.</summary>
        static CareerMenu UpgradedRace(uint seed = 5)
        {
            var m = new CareerMenu { PickPersona = "drafter", NewSeed = seed };
            Assert.True(m.Press("title.start"));
            var c = m.Career;
            c.Car.Power += 3; c.Car.Handling += 2; c.Car.Racecraft += 3; c.Car.Defense += 3;
            var bot = new MenuBot { QualiSkill = null, SkipEvents = true };
            for (int i = 0; i < 200 && m.RaceWanted == null; i++) if (!bot.Step(m)) break;
            var s = m.TakeRace();
            Assert.NotNull(s);
            s.PitPolicy = PitPolicy.Bot;
            var r = new Race(s);
            int n = 0;
            while (!r.Done)
            {
                r.Tick();
                if (r.Attempt == null && r.Phase == RacePhase.Green && n++ % 40 == 0)
                {
                    var h = r.Hand.FirstOrDefault(x => r.CardBlock(x) == null && (x.Def.Family == CardFamily.Pass || x.Def.Family == CardFamily.Draft || x.Def.Family == CardFamily.Defend));
                    if (h != null) r.PlayCard(h.Uid);
                }
            }
            m.RaceFinished(r);
            return m;
        }

        [Fact]
        public void TheRewardScreenHasTheUpgradeReport()
        {
            var m = UpgradedRace();
            var g = m.Career.Reward.Res.Gear;
            Assert.NotNull(g);
            Assert.Contains(g.Ups, u => u.Stat == "Power" && u.To == u.From + 3);
            Assert.True(g.Pace > 0);
            var p = m.Page();
            var sec = p.Sections.Single(s => s.Title == "Upgrade report");
            Assert.Contains("Power", sec.Note);
            Assert.Contains(sec.Items, i => i.Label == "Pace from car and driver stats" && i.Value.StartsWith("+"));
            if (g.Cards > 0) Assert.Contains(sec.Items, i => i.Label.StartsWith("Card odds on "));
        }

        [Fact]
        public void NoUpgradesNoReport()
        {
            var car = Career.New("drafter", seed: 9);
            var r = new Race(car.NextRace());
            Assert.Null(r.GearReport());
            r.Bal.Natural = false;
            r.Me.Stats.Power += 2;
            Assert.Null(r.GearReport());
        }

        [Fact]
        public void TheUpgradeReportSurvivesASaveOnTheRewardScreen()
        {
            var m = UpgradedRace(7);
            var g = m.Career.Reward.Res.Gear;
            var back = CareerSave.Read(CareerSave.Write(m.Snapshot())).Career;
            var g2 = back.Reward.Res.Gear;
            Assert.NotNull(g2);
            Assert.Equal(g.Ups.Count, g2.Ups.Count);
            Assert.Equal(g.Ups[0].Stat, g2.Ups[0].Stat);
            Assert.Equal(g.Pace, g2.Pace, 6);
            Assert.Equal(g.Cards, g2.Cards);
            Assert.Equal(g.Battles, g2.Battles);
        }

        // ------------------------------------------------------------------ Hold the Line

        static (RaceDriver d, RaceCar b) Alongside()
        {
            var r = Scenario.Green("carver");
            Scenario.CarBehind(r);
            var b = r.BehindOf(r.Me);
            b.Dist = r.Me.Dist - r.MinGap * 1.2;
            b.Bat = new Battle { Target = r.Me, T0 = r.T, Until = r.T, Raw = 80, Roll = 80 };
            r.Me.BatBy = b;
            return (new RaceDriver(r), b);
        }

        [Fact]
        public void AlongsideRaisesTheHoldTheLineBannerAndTheBoothCallsIt()
        {
            var (d, b) = Alongside();
            var seen = new List<RaceEventKind>();
            d.EventHook = e => seen.Add(e.Kind);
            for (int i = 0; i < 4 && !seen.Contains(RaceEventKind.HoldOffered); i++) d.Advance(0.05);
            Assert.Contains(RaceEventKind.HoldOffered, seen);
            Assert.Equal("ALONGSIDE: HOLD THE LINE", d.Banner?.Text);
            Assert.Contains(d.Booth, l => l.Contains("is alongside you"));
        }

        [Fact]
        public void TheSideBySideEndsHeldOrPassedOnTheBanner()
        {
            var (d, b) = Alongside();
            var r = d.Race;
            for (int i = 0; i < 4 && !r.Hand.Exists(x => x.Id == "hold_line"); i++) d.Advance(0.05);
            var h = r.Hand.Find(x => x.Id == "hold_line");
            Assert.NotNull(h);
            r.ForceNextTier = Tier.CritSuccess;
            Assert.Null(r.PlayCard(h.Uid));
            string text = null;
            d.EventHook = e => { if (e.Kind == RaceEventKind.SideHeld || e.Kind == RaceEventKind.SideCleared) text = d.Banner?.Text; };
            for (int i = 0; i < 400 && text == null; i++) d.Advance(0.05);
            Assert.NotNull(text);
            Assert.StartsWith("HELD", text);
            Assert.Contains(d.Booth, l => l.StartsWith("You hold off "));
        }

        // ------------------------------------------------------------------ the title

        [Fact]
        public void TheTitleIsShortAndTheRestFoldsUnderMoreOptions()
        {
            var m = new CareerMenu();
            var p = m.Page();
            Assert.Contains(p.Actions, a => a.Id == "title.start");
            Assert.Contains(p.Actions, a => a.Id == "title.tutorial" && a.Label == "First-lap tutorial");
            Assert.Contains(Items(p), i => i.Id == "title.persona:drafter");
            Assert.DoesNotContain(Items(p), i => i.Id != null && (i.Id.StartsWith("title.diff") || i.Id.StartsWith("title.bg") || i.Id.StartsWith("title.stakes")));
            var more = Items(p).Single(i => i.Id == "title.more");
            Assert.Contains("Normal AI", more.Note);
            Assert.False(m.Press("title.diff:Hard"));
            Assert.True(m.Press("title.more"));
            p = m.Page();
            Assert.Contains(Items(p), i => i.Id == "title.diff:Hard");
            Assert.Contains(Items(p), i => i.Id != null && i.Id.StartsWith("title.bg:"));
            Assert.True(m.Press("title.diff:Hard"));
            Assert.Contains("Hard AI", Items(m.Page()).Single(i => i.Id == "title.more").Note);
        }

        [Fact]
        public void TheTutorialButtonAsksForTheTutorialAndSaysReplayOnceDone()
        {
            var tips = new TextTipStore();
            var m = new CareerMenu { Tips = tips };
            Assert.NotEqual("title.tutorial", m.Page().Default ?? "title.start");
            Assert.True(m.Press("title.tutorial"));
            Assert.True(m.TakeTutorial());
            Assert.False(m.TakeTutorial());
            Assert.Null(m.Career);
            tips.TutorialDone = true;
            Assert.Equal("Replay first-lap tutorial", m.Page().Actions.Single(a => a.Id == "title.tutorial").Label);
        }

        // ------------------------------------------------------------------ tips

        [Fact]
        public void TheTipStoreRoundTripsAsText()
        {
            var a = new TextTipStore();
            a.Mark("hand"); a.Mark("caution"); a.Off = true; a.TutorialDone = true;
            var b = new TextTipStore(a.Text);
            Assert.True(b.Seen("hand") && b.Seen("caution") && !b.Seen("radio"));
            Assert.True(b.Off && b.TutorialDone);
            b.Off = false;
            Assert.False(new TextTipStore(b.Text).Off);
        }

        static PlayDesk Desk(string track = "carver", uint seed = 61) => new PlayDesk(new RaceDriver(PlayDesk.NewRace(Tracks.ById(track), seed)));

        [Fact]
        public void TheFirstDrawBeatShowsTheHandTipOnceAndHoldsTheRace()
        {
            var store = new TextTipStore();
            var desk = Desk();
            var tips = new FirstTips(store);
            for (int i = 0; i < 20000 && tips.Box == null; i++) { tips.Frame(desk); desk.Frame(1 / 60.0); }
            Assert.NotNull(tips.Box);
            Assert.Equal("hand", tips.Box.Key);
            Assert.True(tips.Modal && desk.Held);
            Assert.True(store.Seen("hand"));
            double t = desk.Race.T;
            for (int i = 0; i < 120; i++) { tips.Frame(desk); desk.Frame(1 / 60.0); }
            Assert.Equal(t, desk.Race.T);
            tips.Ok(desk);
            Assert.Null(tips.Box);
            Assert.False(desk.Held);
            // a new race: the hand tip is not shown again
            var desk2 = Desk(seed: 62);
            var tips2 = new FirstTips(store);
            for (int i = 0; i < 6000; i++) { tips2.Frame(desk2); desk2.Frame(1 / 60.0); if (tips2.Box != null) Assert.NotEqual("hand", tips2.Box.Key); if (tips2.Box != null) tips2.Ok(desk2); }
        }

        [Fact]
        public void TurnOffTipsStopsThemAndTheTutorialSkipsTheHandTip()
        {
            var store = new TextTipStore();
            var desk = Desk();
            var tips = new FirstTips(store);
            for (int i = 0; i < 20000 && tips.Box == null; i++) { tips.Frame(desk); desk.Frame(1 / 60.0); }
            tips.AltPressed(desk);
            Assert.True(store.Off);
            for (int i = 0; i < 3000; i++) { tips.Frame(desk); Assert.Null(tips.Box); desk.Frame(1 / 60.0); }

            var done = new TextTipStore { TutorialDone = true };
            var d2 = Desk();
            var t2 = new FirstTips(done);
            for (int i = 0; i < 3000; i++) { t2.Frame(d2); if (t2.Box != null) { Assert.NotEqual("hand", t2.Box.Key); t2.Ok(d2); } d2.Frame(1 / 60.0); }
        }

        [Fact]
        public void PitAndCautionTipsShowInAStockRace()
        {
            var store = new TextTipStore { TutorialDone = true };
            var desk = Desk("mill", 3);
            var tips = new FirstTips(store);
            var shown = new List<string>();
            for (int i = 0; i < 20 * 60 * 60 * 2 && !desk.Race.Done; i++)
            {
                tips.Frame(desk);
                if (tips.Box != null) { shown.Add(tips.Box.Key); tips.Ok(desk); }
                if (desk.Race.Holding && desk.Race.PitGame != null && desk.Race.PitGame.Phase == PitGamePhase.Plan && !tips.Modal) { desk.Race.PitAutoPlan(desk.Race.PitGame, true); desk.Race.PitGo(); }
                if (desk.BeatPaused) desk.TogglePause();
                desk.Frame(1 / 20.0);
            }
            Assert.Contains("pitwin", shown);
            Assert.Equal(shown.Count, shown.Distinct().Count());
        }

        // ------------------------------------------------------------------ the first-lap tutorial

        [Fact]
        public void TheKartTutorialRunsAllTheWayThroughWithoutACareer()
        {
            var store = new TextTipStore();
            var race = KartTutorial.NewRace(11);
            Assert.True(race.Track.Kart);
            var desk = new PlayDesk(new RaceDriver(race));
            var tut = new KartTutorial(store);
            var titles = new List<string>();
            bool aimed = false;
            for (int f = 0; f < 60 * 60 * 10 && !tut.Finished; f++)
            {
                tut.Frame(desk);
                var b = tut.Box;
                if (b != null && (titles.Count == 0 || titles[titles.Count - 1] != b.Title)) titles.Add(b.Title);
                if (b != null && b.Button != null) { Assert.True(desk.Held); tut.Ok(desk); }
                else if (b != null)
                {
                    // do what the step asks, like a player would
                    switch (b.Title)
                    {
                        case "Pick a card": if (desk.Race.Selected == null && desk.Shown.Count > 0) desk.Select(desk.Shown[0]); break;
                        case "Slow-mo and Focus": if (!aimed) { aimed = desk.AimStart(true); } break;
                        case "Play it": if (desk.Aim != null) desk.AimEnd(false); else if (desk.Race.Selected is int u) desk.Play(u); break;
                    }
                    Assert.False(desk.Held);
                }
                Assert.DoesNotContain(desk.Race.Hand, h => h.Id == "hold_line");
                desk.Frame(1 / 60.0);
            }
            Assert.True(tut.Finished, "stuck on " + tut.Box?.Title);
            Assert.True(store.TutorialDone);
            Assert.Equal("Your first laps", titles.First());
            Assert.Equal("You're on your own", titles.Last());
            foreach (var t in new[] { "Racing to the first draw beat", "Pick a card", "Play it", "Setting up the move", "The result", "Tow and fairing" }) Assert.Contains(t, titles);
            Assert.True(desk.Race.PlayLog.Count >= 1);
            Assert.Null(tut.Box);
            Assert.False(desk.Held);
        }

        [Fact]
        public void LeaveTutorialAsksTheEngineToEndIt()
        {
            var desk = new PlayDesk(new RaceDriver(KartTutorial.NewRace(3)));
            var tut = new KartTutorial(new TextTipStore());
            tut.Frame(desk);
            Assert.Equal("Leave tutorial", tut.Box.Alt);
            Assert.Equal("First-lap tutorial · 1 of " + tut.Count, tut.Box.Eyebrow);
            tut.AltPressed(desk);
            Assert.True(tut.LeaveWanted);
            Assert.False(desk.Held);
        }
    }
}
