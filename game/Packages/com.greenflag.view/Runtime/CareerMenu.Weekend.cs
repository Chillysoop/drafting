using System;
using System.Linq;
using GreenFlag.Sim;

namespace GreenFlag.View
{
    // Board Q173: the fast race weekend. With fast weekends on, the menus rest on this one screen between races: the next race,
    // what Go racing will do (sign the best sponsor if the season has none, the crew's deck for the track or yours, an average
    // qualifying lap), anything that waits for your answer (tonight's event, a rival team's offer for your crew, rivals'
    // messages), the standings and the race objectives. One press races. The garage, deck builder, your own qualifying run,
    // the driver sheet, Crew HQ and the rivals stay one press away, and the garage can switch fast weekends off.
    public sealed partial class CareerMenu
    {
        bool DoWeekend(string key, string arg)
        {
            var c = Career;
            switch (key)
            {
                case "garage": Screen = CareerScreen.Garage; return true;
                case "weekend": if (!c.Fast) return false; Screen = CareerScreen.Weekend; return true;
                case "fast.toggle":
                    c.Fast = !c.Fast;
                    Screen = Home;
                    Toast = c.Fast ? "Fast weekends on: one screen and one press before each race." : "Fast weekends off: the garage is home again.";
                    return true;
                case "fast.deck": c.FastOwnDeck = arg == "mine"; return true;
                case "fast.go":
                {
                    var done = c.FastPrep();
                    if (done == null) { Toast = c.CantFastRace ?? c.CantRace; return false; }
                    // the retry snapshot is taken after the prep, so a retried race keeps its deck and grid
                    snap = c.Clone(); snapSeed = c.RaceSeed;
                    RaceWanted = c.NextRace();
                    Toast = done.Count > 0 ? string.Join(" · ", done) + "." : null;
                    return true;
                }
                case "fast.quali":
                {
                    // the prep without the simmed lap, then the qualifying screen as from the garage
                    if (c.QualiDone || c.CantFastRace != null) return false;
                    var done = c.FastPrep(qualify: false);
                    if (done == null) { Toast = c.CantFastRace ?? c.CantRace; return false; }
                    QualiCard = null;
                    Screen = CareerScreen.Quali;
                    return true;
                }
            }
            return false;
        }

        MenuPage WeekendPage()
        {
            var c = Career; var t = c.NextTrack;
            var why = c.CantFastRace;
            var p = new MenuPage
            {
                Screen = CareerScreen.Weekend,
                Eyebrow = $"Race weekend · season {c.Season} · race {c.RaceIdx + 1} of {c.SeasonLength} · {SeasonRules.SeriesName(c.Series)} · {c.Diff} AI",
                Title = t.Name, Sub = $"{t.Type} · {t.Laps} laps" + (t.VariantText != null ? " · " + t.VariantText : ""),
                Money = Money(c.Money), Notice = Toast ?? c.DeckNote,
            };
            p.Actions.Add(new MenuItem { Kind = MenuKind.Button, Id = "fast.go", Label = "Go racing", Enabled = why == null, Primary = true, Note = why ?? string.Join(" · ", c.WeekendPlan()) });
            p.Default = why == null ? "fast.go" : c.Event != null && !c.Event.Done ? "ev.open" : c.Poach != null && !c.Poach.Done ? "crew" : "garage";
            p.Actions.Add(new MenuItem { Kind = MenuKind.Button, Id = "garage", Label = "Open the garage", Note = "Tune, shop, parts, sponsor pick and the full deck rules" });
            p.Actions.Add(new MenuItem { Kind = MenuKind.Button, Id = "deck", Label = "Build race deck" + (c.FastOwnDeck ? "" : " (the crew rebuilds it on Go racing)") });
            if (!c.QualiDone) p.Actions.Add(new MenuItem { Kind = MenuKind.Button, Id = "fast.quali", Label = "Run qualifying yourself", Enabled = why == null, Note = "The timed run instead of the crew's simmed one" });
            p.Actions.Add(new MenuItem { Kind = MenuKind.Button, Id = "drv", Label = "Driver sheet" + (c.Driver.Pts > 0 ? $" · {c.Driver.Pts} point{(c.Driver.Pts > 1 ? "s" : "")} to spend" : "") });
            p.Actions.Add(new MenuItem { Kind = MenuKind.Button, Id = "crew", Label = CrewButtonLabel() });
            if (c.Class.Count > 0) p.Actions.Add(new MenuItem { Kind = MenuKind.Button, Id = "rivals", Label = RivalsButtonLabel() });
            if (Saves != null && Slot > 0) p.Actions.Add(new MenuItem { Kind = MenuKind.Button, Id = "quit", Label = "Save and quit", Note = $"Saves to slot {Slot} and goes back to the title screen" });

            var nx = p.Section("This weekend", 0, null, Green);
            nx.Row("Expected finish (car ratings)", "P" + c.ExpectedFinish().ToString(inv));
            nx.Row("Points", c.SeasonResults.Count > 0 ? $"P{c.MyRank()} · {c.MyPoints} pts" : "Season starts here");
            var pl = c.PlayoffLine();
            if (pl != null) nx.Text(pl, c.PlayoffNow != null && c.PlayoffNow.Stage == PlayoffStage.Final && c.PlayoffNow.Final.Contains(c.MeEntrant.Id) ? Amber : (Rgb?)null);
            if (c.Sponsor != null) nx.Row("Sponsor", $"{SeasonRules.Sponsor(c.Sponsor.Id).Name} · {Money(c.Sponsor.Per)} a race · {SeasonRules.GoalStateName(c.GoalStatus().st)}");
            var rules = TrackRules.Text(t);
            if (rules != null) nx.Text(rules);
            if (c.Series == Series.Late && !c.Results.Any(r => Tracks.ById(r.TrackId).Late))
                nx.Text("New in late models: pit stops and tire strategy. Your crew chief plans a stop in the fuel window (press PIT on the plan lap, or leave it to the crew chief).", Amber);

            if (c.AllMaxed) TestDayItem(nx);
            var go = p.Section("Go racing does this", 0, "Fast weekends are on. Everything here is one press away if you want to do it yourself; the garage can turn fast weekends off.");
            foreach (var line in c.WeekendPlan()) go.Text("• " + line);
            if (why != null) go.Text(why + ".", Red);
            go.Chip("fast.deck:crew", "Crew builds my deck", !c.FastOwnDeck, note: "Every race: the best cards in your collection for this track and your tune");
            go.Chip("fast.deck:mine", "Keep my deck", c.FastOwnDeck, note: "Your race deck as you left it (the crew only fixes a rule it breaks)");

            EventPanel(p);
            PoachPanel(p);
            RivalPanel(p);
            ObjectivesSection(p);
            StandingsSection(p, 1, $"Season {c.Season} standings", c.StandingsTop(5), c.PlayoffNow != null ? "The Chase leads the table on playoff points." : null);
            return p;
        }
    }
}
