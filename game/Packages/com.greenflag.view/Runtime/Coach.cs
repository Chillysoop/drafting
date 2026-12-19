using System;
using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;

namespace GreenFlag.View
{
    /// <summary>Where a coach box points: the HUD module it rings (HudLayout has the boxes). None = no ring.</summary>
    public enum CoachSpot { None, Hand, Console, FocusBar, ComboBar, Gauge, Clock, PitDock, PitStop, Radio }

    /// <summary>What the coach box over the race says right now: a first-time tip or a tutorial step.</summary>
    public sealed class CoachBox
    {
        public string Key, Eyebrow, Title;
        public string[] Body;
        public CoachSpot Spot;
        /// <summary>What the player has to do to move on (null = press the button).</summary>
        public string Act;
        /// <summary>The main button ("Got it", "Next", "Start the race"); null when an action moves it on.</summary>
        public string Button;
        /// <summary>The small second button: "Turn off tips" on a tip, "Leave tutorial" in the tutorial.</summary>
        public string Alt;
        /// <summary>Drawn over the middle of the screen (an intro or a wrap-up), not next to a module.</summary>
        public bool Center;
        /// <summary>A slim strip at the top that leaves the race in view (the slice's banner steps).</summary>
        public bool Banner;
    }

    /// <summary>
    /// Which first-time tips the player has seen, whether tips are off and whether the first-lap tutorial was finished. The
    /// slice keeps this in localStorage (gfd-tips-seen); Unity keeps it in PlayerPrefs (PrefsTipStore) and tests in memory.
    /// </summary>
    public interface ITipStore
    {
        bool Seen(string key);
        void Mark(string key);
        bool Off { get; set; }
        bool TutorialDone { get; set; }
    }

    /// <summary>The tip store as one line of text ("hand,caution,_off,_tut"), for PlayerPrefs or a file.</summary>
    public class TextTipStore : ITipStore
    {
        readonly HashSet<string> seen = new HashSet<string>();
        public TextTipStore(string text = null) { foreach (var k in (text ?? "").Split(',')) if (k.Trim().Length > 0) seen.Add(k.Trim()); }
        public string Text => string.Join(",", seen.OrderBy(k => k, StringComparer.Ordinal));
        /// <summary>Called after every change (Unity writes PlayerPrefs here).</summary>
        protected virtual void Changed() { }
        public bool Seen(string key) => seen.Contains(key);
        public void Mark(string key) { if (seen.Add(key)) Changed(); }
        void Flag(string k, bool on) { if (on ? seen.Add(k) : seen.Remove(k)) Changed(); }
        public bool Off { get => seen.Contains("_off"); set => Flag("_off", value); }
        public bool TutorialDone { get => seen.Contains("_tut"); set => Flag("_tut", value); }
    }

    /// <summary>
    /// The coach over a race (board Q155 in Unity, Q162): first-time tips in a real career race, or the first-lap tutorial.
    /// Each frame, before the desk runs, call Frame: it decides what box is up and holds the race (PlayDesk.Held) while one
    /// that needs a button press is on screen. The HUD draws Box and sends the buttons back to Ok and AltPressed.
    /// </summary>
    public abstract class Coach
    {
        public CoachBox Box { get; protected set; }
        /// <summary>The tutorial asked to leave (Leave tutorial, or Keep practicing ran out at the flag): the engine ends the race.</summary>
        public bool LeaveWanted { get; protected set; }
        public abstract void Frame(PlayDesk desk);
        /// <summary>The main button (or Enter / A).</summary>
        public abstract void Ok(PlayDesk desk);
        /// <summary>The second button (Turn off tips, Leave tutorial).</summary>
        public abstract void AltPressed(PlayDesk desk);
        /// <summary>The box takes the keyboard and the pad (a button box); an action box lets them through to the hand.</summary>
        public bool Modal => Box != null && Box.Button != null;
    }

    /// <summary>
    /// Seven first-time tips (the slice's TIP_DEFS), each shown once, the first time it happens in a real race: the hand at
    /// the first draw beat, the pit window, a caution, the pit stall, Setups, a restart and a crew call. A tip holds the race
    /// until Got it; Turn off tips stops them for good.
    /// </summary>
    public sealed class FirstTips : Coach
    {
        readonly ITipStore store;
        public FirstTips(ITipStore store) { this.store = store; }

        sealed class Def
        {
            public string K, Title;
            public CoachSpot Spot;
            public Func<PlayDesk, ITipStore, bool> When;
            public string[] Body;
        }

        static readonly Def[] defs =
        {
            new Def { K = "hand", Title = "Your cards", Spot = CoachSpot.Hand,
                When = (d, s) => !s.TutorialDone && d.BeatPaused && d.Race.Phase == RacePhase.Green,
                Body = new[] { "The race paused at a braking zone: this is a draw beat. The big number on each card is its success chance.",
                               "Drag a card up and let go to play it, or hold Space to aim your best card in slow-mo and let go. Land one, then play what glows blue for a combo. P goes green without playing." } },
            new Def { K = "pitwin", Title = "Pit window", Spot = CoachSpot.PitDock,
                When = (d, s) => { var r = d.Race; return !r.Track.Kart && r.Phase == RacePhase.Green && r.Me.Pit == null && r.MyPlan is PitPlan p && p.Lap > 0 && r.LapOf(r.Me) >= Math.Max(1, p.Lap - 1); },
                Body = new[] { "A tank of fuel doesn't last the race. The pit stop module shows your planned stop lap next to the lap you're on.",
                               "Press PIT (or B) to come in. It glows yellow a lap early, blinks green on the plan lap and turns red when you're late. Safe pits early for four tires, Gamble stretches fuel and hopes for a yellow." } },
            new Def { K = "caution", Title = "Caution", Spot = CoachSpot.PitDock,
                When = (d, s) => d.Race.Phase == RacePhase.Caution && !d.Race.Track.Kart,
                Body = new[] { "A caution: the field slows behind the pace car and everyone can pit. Your crew chief has a call ready. Pick another one if you disagree." } },
            new Def { K = "stall", Title = "Your pit stall", Spot = CoachSpot.PitStop,
                When = (d, s) => d.Race.PitGame != null && d.Race.PitGame.Phase == PitGamePhase.Plan && d.Race.PitGame.Auto == PitPolicy.Player,
                Body = new[] { "Your crew works three lanes at once: Tires, Fuel and Adjust. The stop lasts as long as the slowest lane.",
                               "Click cards (or press 1 to 8) to cut a lane or install a blue Setup, then press GO. When the jack drops, hit RELEASE (Space) in the green window." } },
            new Def { K = "setups", Title = "Setups", Spot = CoachSpot.PitDock,
                When = (d, s) => d.Race.Setups.Count > 0 && d.Race.Phase == RacePhase.Green && d.Race.Me.Pit == null,
                Body = new[] { "Your Setups sit with the pit module: race-long bonuses. Install the same one again for Level II, pair two into a Package, and freshen them at each stop before they go stale." } },
            new Def { K = "restart", Title = "Restart", Spot = CoachSpot.Hand,
                When = (d, s) => d.Race.Phase == RacePhase.Restart,
                Body = new[] { "A restart is coming. Yellow Restart cards only work in this short window, and they go back into your deck at the green if you don't use them." } },
            new Def { K = "radio", Title = "Crew call", Spot = CoachSpot.Radio,
                When = (d, s) => !s.TutorialDone && d.Race.Radio != null && d.Race.Radio.Kind != RadioKind.Advice,
                Body = new[] { "Your crew offers a crew call: a risky extra move on top of your cards. Press Y to try it or N to pass (RB / LB on a controller). Better crew in Crew HQ makes calls land more often." } },
        };

        /// <summary>The tip keys in the order they are checked.</summary>
        public static IEnumerable<string> Keys => defs.Select(d => d.K);

        public override void Frame(PlayDesk desk)
        {
            if (Box == null && !store.Off && !desk.Race.Done)
                foreach (var d in defs)
                {
                    if (store.Seen(d.K) || !d.When(desk, store)) continue;
                    store.Mark(d.K);
                    Box = new CoachBox { Key = d.K, Eyebrow = "Tip · first time", Title = d.Title, Body = d.Body, Spot = d.Spot, Button = "Got it", Alt = "Turn off tips" };
                    break;
                }
            desk.Held = Box != null;
        }

        public override void Ok(PlayDesk desk) { Box = null; desk.Held = false; }
        public override void AltPressed(PlayDesk desk) { store.Off = true; Ok(desk); }
    }

    /// <summary>
    /// The first-lap tutorial (boards Q154 and Q155 in Unity, Q162): a practice race in a kart at Pinewood that never touches
    /// your career or your save. Fifteen steps, the slice's kartTutSteps: some wait for a button, some for you to do the thing
    /// (pick a card, hold Space, play it), and the race only moves when a step lets it. Holding Space on the Focus step really
    /// runs the race in slow-mo (the slice's Hold Space fix). After the last step you keep lapping; Leave tutorial ends it.
    /// </summary>
    public sealed class KartTutorial : Coach
    {
        public const string Track = "pinek", Persona = "packrat";
        readonly ITipStore store;

        sealed class Step
        {
            public string Title, Act, Button;
            public Func<PlayDesk, string[]> Body;
            public CoachSpot Spot;
            public bool Center, Banner;
            /// <summary>The race waits while this step is up (a button step always holds).</summary>
            public bool Hold;
            public Func<PlayDesk, bool> Skip, Wait;
        }

        readonly List<Step> steps;
        public int Index { get; private set; } = -1;
        public int Count => steps.Count;
        public bool Finished { get; private set; }
        /// <summary>The step titles in order (tests and the docs).</summary>
        public IEnumerable<string> Titles => steps.Select(s => s.Title);

        public KartTutorial(ITipStore store)
        {
            this.store = store;
            steps = Build();
        }

        /// <summary>The practice race the tutorial runs: Pinewood in a kart, with the Pack Rat deck, no Hold the Line.</summary>
        public static Race NewRace(uint seed)
        {
            var r = PlayDesk.NewRace(Tracks.ById(Track), seed, Persona);
            r.HoldOff = true;
            return r;
        }

        static string[] T(params string[] p) => p;

        static List<Step> Build() => new List<Step>
        {
            new Step { Title = "Your first laps", Center = true, Button = "Let's go", Hold = true,
                Body = d => T("A practice race in a kart at Pinewood. Nothing here counts for your career, and you can leave any time.",
                              "The race runs by itself. You race it with the cards at the bottom. The list on the left is the running order: your row is green.",
                              "Hover a card to see what it does and what moves its odds.") },
            new Step { Title = "Your hand", Spot = CoachSpot.Hand, Button = "Next", Hold = true,
                Body = d => T("The big number on each card is its success chance: green is good, red is a long shot. The bar under it shows the five outcomes, critical success to critical failure, and the wreck risk in red.",
                              "The chips under the bar are what moves the odds: combo, boost, Setup, tune and Heat. What it costs sits at the top: tire, Momentum or Heat.") },
            new Step { Title = "Go green", Spot = CoachSpot.Hand, Button = "Start the race", Hold = true,
                Body = d => T("Five seconds to green. The race pauses by itself at the next braking zone so you can draw and plan.") },
            new Step { Title = "Racing to the first draw beat", Banner = true,
                Body = d => T("Watch your car (the green row on the left). The race will stop at the braking zone. The beat clock bottom right counts down to it."),
                Wait = d => d.BeatPaused },
            new Step { Title = "Draw beat", Spot = CoachSpot.Hand, Button = "Next", Hold = true,
                Body = d => T("Every time you reach a braking zone the race pauses and you draw cards. This is your moment to plan.",
                              "Unplayed cards go back into your deck after 2 beats, so use them or lose them. P goes green without playing. Holding Space aims your best card in slow-mo; let go to play it.") },
            new Step { Title = "Pick a card", Spot = CoachSpot.Hand, Act = "Select a card: click it once, or press its number key (1 is the best one).",
                Body = d => T("Selecting a card puts it on the live odds gauge (bottom right), so you can watch its chance move before you commit. The tags there say what is pushing it up or down."),
                Wait = d => d.Race.Selected != null || d.Race.Attempt != null },
            new Step { Title = "Slow-mo and Focus", Spot = CoachSpot.FocusBar, Act = "Hold Space. The race goes green in slow-mo with this card aimed. Keep holding for a moment.",
                Body = d => T("While you aim a card the race runs in slow-mo so you can time it. Slow-mo spends Focus, the bar above your cards."),
                Skip = d => d.Race.Bal.FocusSec <= 0 || d.Race.Selected == null || d.Race.Attempt != null || !d.Driver.Paused,
                Wait = d => !d.Driver.Paused },
            new Step { Title = "Watch the Focus bar", Spot = CoachSpot.FocusBar, Banner = true,
                Body = d => T("Slow motion. Focus drains while you aim, and every draw beat refills half of it. Let go of Space when you like the odds."),
                Skip = d => d.Race.Bal.FocusSec <= 0 || d.Race.Attempt != null || d.Aim == null,
                Wait = d => d.Race.FocusMeter <= 0.6 || d.Aim == null },
            new Step { Title = "Play it", Spot = CoachSpot.Hand, Act = "Let go of Space, or drag a card up out of your hand and let go.",
                Body = d => T("Commit the move."),
                Skip = d => d.Race.Attempt != null,
                Wait = d => d.Race.Attempt != null },
            new Step { Title = "Setting up the move", Spot = CoachSpot.Gauge, Banner = true,
                Body = d => T("Your car takes a moment to set up the move. The gauge counts down. The odds locked the moment you played it, so what you saw is what rolls, combo bonus included."),
                Wait = d => d.Race.Attempt == null },
            new Step { Title = "The result", Center = true, Button = "Next", Hold = true, Body = ResultText },
            new Step { Title = "Combos", Spot = CoachSpot.ComboBar, Button = "Next", Hold = true,
                Body = d => T("Every card that lands starts a combo. Cards that glow blue chain off it for bonus odds, and in a kart the chain is worth more. The icons along the bottom of each card show what it sets up."),
                Skip = d => d.Race.Bal.ChainDraw <= 0 },
            new Step { Title = "Tow and fairing", Spot = CoachSpot.PitDock, Button = "Next", Hold = true,
                Body = d => T("Tow pips come from sitting in a train of karts or from Tuck In the Tow. Pull Out and Late Brake spend them for big odds.",
                              "Every scruffy push bends your fairing. The third one costs +5 s at the flag."),
                Skip = d => !d.Race.Track.Kart },
            new Step { Title = "Crew call", Spot = CoachSpot.Radio, Button = "Next", Hold = true,
                Body = d => T("Now and then your crew offers a crew call over the radio: a risky extra move on top of your cards. Press Y to try it or N to pass. Better crew in Crew HQ makes calls land more often.") },
            new Step { Title = "You're on your own", Center = true, Button = "Keep practicing", Hold = true,
                Body = d => T("That's the basics. Keep lapping here as long as you like, then press Leave tutorial (or Enter at the flag) to go back and start your career.",
                              "Land a card, then play what glows blue. P pauses, Y / N answer crew calls.",
                              "Pits, cautions and Setups arrive in late models. You get a short tip the first time each one happens.") },
        };

        static string[] ResultText(PlayDesk d)
        {
            var log = d.Race.PlayLog;
            if (log.Count == 0) return T("Your move landed.");
            var l = log[log.Count - 1];
            var cd = CardBook.Get(l.Card);
            var lines = new List<string>
            {
                $"{cd.Name}: {CardRules.TierName(l.Tier)} at {Math.Round(l.Succ * 100)}%.",
                "Every play rolls one of the five outcomes. The banner over the track showed how it went, and the booth called it.",
            };
            if (cd.Family == CardFamily.Pass || cd.Family == CardFamily.Risk) lines.Add("That was an aggressive card, so your Heat went up.");
            lines.Add("Every card you play appears in the \"Your calls\" table after a career race.");
            return lines.ToArray();
        }

        void Go(int i, PlayDesk desk)
        {
            for (Index = i; Index < steps.Count; Index++)
                if (steps[Index].Skip == null || !steps[Index].Skip(desk)) break;
            if (Index >= steps.Count) { Finish(); return; }
            var s = steps[Index];
            Box = new CoachBox
            {
                Key = "tut" + Index, Eyebrow = $"First-lap tutorial · {Index + 1} of {steps.Count}", Title = s.Title, Body = s.Body(desk), Spot = s.Spot,
                Act = s.Act, Button = s.Button, Alt = "Leave tutorial", Center = s.Center, Banner = s.Banner,
            };
        }

        void Finish()
        {
            Finished = true; Box = null;
            if (store != null) store.TutorialDone = true;
        }

        public override void Frame(PlayDesk desk)
        {
            if (!Finished && Index < 0) Go(0, desk);
            if (!Finished)
            {
                var s = steps[Index];
                if (s.Skip != null && s.Skip(desk) && s.Wait != null) Go(Index + 1, desk);
                else if (s.Wait != null && s.Wait(desk)) Go(Index + 1, desk);
            }
            desk.Held = !Finished && steps[Index].Hold;
        }

        public override void Ok(PlayDesk desk)
        {
            if (Finished || steps[Index].Button == null) return;
            Go(Index + 1, desk);
            desk.Held = !Finished && steps[Index].Hold;
        }

        public override void AltPressed(PlayDesk desk) { LeaveWanted = true; desk.Held = false; }

        /// <summary>The engine asks to leave the practice race from its own controls (Esc menu, Enter at the flag).</summary>
        public void Leave() => LeaveWanted = true;
    }
}
