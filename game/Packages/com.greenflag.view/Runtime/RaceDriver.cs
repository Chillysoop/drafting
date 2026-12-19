using System;
using System.Collections.Generic;
using GreenFlag.Sim;

namespace GreenFlag.View
{
    /// <summary>A flag or message across the top of the screen.</summary>
    public readonly struct Banner
    {
        public readonly string Text;
        public readonly Rgb Bg, Fg;
        /// <summary>Sim time it was raised and how long it stays (sim seconds).</summary>
        public readonly double At, For;
        public Banner(string text, Rgb bg, Rgb fg, double at, double secs) { Text = text; Bg = bg; Fg = fg; At = at; For = secs; }
    }

    /// <summary>
    /// Plays a race in real time: runs the sim's fixed 20 Hz tick from the frame clock (times the playback speed), interpolates
    /// each car's distance between ticks, steps the car motion, and turns the sim's events into banners and booth lines.
    /// The engine calls Advance once a frame and draws Poses; nothing here touches the race except Race.Tick().
    /// </summary>
    public sealed class RaceDriver
    {
        public static readonly double[] Speeds = { 1, 2, 4, 8 };
        /// <summary>A frame never runs more than this many ticks (a long hitch slows the race instead of freezing the frame).</summary>
        public const int MaxTicksPerFrame = 40;

        public readonly Race Race;
        public readonly TrackLayout Layout;
        public readonly CarMotion Motion;
        public readonly List<CarPose> Poses = new List<CarPose>();
        /// <summary>Booth lines, newest last (the last few notable events).</summary>
        public readonly List<string> Booth = new List<string>();
        public Banner? Banner { get; private set; }
        public int SpeedIndex;
        public bool Paused;
        /// <summary>Extra time factor on top of Speed: slow-mo while you aim a card (step 31), 0 while you plan a pit stop.</summary>
        public double TimeScale = 1;
        /// <summary>Called for every sim event after the driver has seen it (the hand UI pauses at draw beats). Setting Paused
        /// from here stops the frame on that tick.</summary>
        public Action<RaceEvent> EventHook;
        /// <summary>Board Q173: asked after every tick; true stops this frame's ticks there (a skip that found its battle).</summary>
        public Func<bool> StopTicks;
        /// <summary>Ticks run so far.</summary>
        public int Ticks { get; private set; }
        /// <summary>Sim time drawn this frame: the last tick's time plus the interpolated part of the next.</summary>
        public double ViewT => Race.T + acc;

        readonly double dt = 1.0 / SimInfo.TickHz;
        readonly Dictionary<RaceCar, double> prev = new Dictionary<RaceCar, double>();
        readonly Dictionary<RaceCar, double> before = new Dictionary<RaceCar, double>();
        readonly Func<RaceCar, double> distFn;
        double acc;

        public RaceDriver(Race race)
        {
            Race = race;
            Layout = TrackLayout.Of(race.Track);
            Motion = new CarMotion(race, Layout);
            foreach (var c in race.Cars) prev[c] = c.Dist;
            distFn = DistOf;
            Motion.Dist = distFn;
            Motion.Poses(distFn, Poses);
        }

        public double Speed => Speeds[Math.Max(0, Math.Min(Speeds.Length - 1, SpeedIndex))];

        /// <summary>The car's race distance for this frame, between its last two ticks.</summary>
        public double DistOf(RaceCar c)
        {
            if (!prev.TryGetValue(c, out double p)) return c.Dist;
            double f = acc / dt;
            return p + (c.Dist - p) * f;
        }

        /// <summary>Moves the race on by a frame of realSeconds. Returns the number of sim ticks it ran.</summary>
        public int Advance(double realSeconds)
        {
            if (Paused || realSeconds <= 0) { Motion.Poses(distFn, Poses); return 0; }
            double simDt = Math.Min(realSeconds, 0.25) * Speed * Math.Max(0, TimeScale);
            int n = 0;
            if (Race.Done) acc = 0;
            else
            {
                acc += simDt;
                while (acc >= dt && n < MaxTicksPerFrame && !Race.Done && !Paused)
                {
                    acc -= dt; TickOnce(); n++;
                    if (StopTicks != null && StopTicks()) { acc = Math.Min(acc, dt * 0.999); break; }
                }
                if (acc >= dt) acc = dt * 0.999;   // dropped time: the race runs slower than the wall clock this frame
                if (Race.Done) acc = 0;
            }
            Motion.Step(simDt, distFn);
            Motion.Poses(distFn, Poses);
            if (Banner is Banner b && ViewT > b.At + b.For) Banner = null;
            return n;
        }

        /// <summary>Runs the race straight to the end with no drawing (tests and the skip button).</summary>
        public void Finish(int maxTicks = 20 * 60 * 60)
        {
            for (int i = 0; i < maxTicks && !Race.Done; i++)
            {
                // a stop you are planning is planned by the crew chief (the race holds until GO)
                if (Race.Holding) { Race.PitAutoPlan(Race.PitGame, true); Race.PitGo(); }
                TickOnce();
            }
            acc = 0;
            Motion.Poses(distFn, Poses);
        }

        void TickOnce()
        {
            before.Clear();
            foreach (var c in Race.Cars) before[c] = c.Dist;
            Race.Tick();
            Ticks++;
            foreach (var c in Race.Cars)
            {
                double b = before[c], step = c.Dist - b;
                // a normal tick moves a car well under a hundredth of a lap; anything else is a line-up, a stall snap or a lucky dog
                double typical = Math.Max(0, c.Speed * dt);
                if (step < -1e-9 || step > typical + 0.004) Motion.Jumped(c, step - typical, c.Pit != null);
                prev[c] = c.Dist - (step < -1e-9 || step > typical + 0.004 ? typical : step);
            }
            foreach (var e in Race.Events) { OnEvent(e); Motion.OnEvent(e); EventHook?.Invoke(e); }
            TitleSwing();
        }

        /// <summary>Board Q171: the car holding the title in the finale (the best placed of the Championship 4), -1 before green.</summary>
        public int TitleHolder { get; private set; } = -1;
        double titleAt = -99;

        /// <summary>Board Q171: in the finale, a banner whenever the title changes hands on green (at most one every 6 s, so a
        /// side by side doesn't flicker it), and a booth line.</summary>
        void TitleSwing()
        {
            if (Race.TitleIds == null || Race.Phase == RacePhase.Start || Race.Done) return;
            int h = TitleBox.Holder(Race);
            if (h < 0 || h == TitleHolder) return;
            bool first = TitleHolder < 0;
            if (!first && Race.T - titleAt < 6) return;
            TitleHolder = h; titleAt = Race.T;
            if (first) return;
            var c = Car(h);
            if (c == null) return;
            if (c.IsMe) Raise("TITLE: YOU HOLD IT", Gold, Ink, 2.6);
            else Raise("TITLE: " + Pylon.ShortName(c) + " HOLDS IT", Purple, White, 2.6);
            Booth.Add(c.IsMe ? "You hold the title as they run!" : Label(c) + " holds the title as they run");
            if (Booth.Count > 4) Booth.RemoveAt(0);
        }

        /// <summary>Hands on the events a call between ticks raised (answering the radio), from index <paramref name="from"/> of
        /// Race.Events. The next tick clears them, so nothing is delivered twice.</summary>
        public void Deliver(int from)
        {
            for (int i = from; i < Race.Events.Count; i++) { var e = Race.Events[i]; OnEvent(e); Motion.OnEvent(e); EventHook?.Invoke(e); }
        }

        static readonly Rgb Green = Rgb.Hex("#2fb36a"), Yellow = Rgb.Hex("#e9b52f"), White = Rgb.Hex("#ffffff"), Black = Rgb.Hex("#000000"), Ink = Rgb.Hex("#0b0f18"),
            Purple = Rgb.Hex("#a98bff"), Red = Rgb.Hex("#d64545"), Gold = Rgb.Hex("#f2c94c");

        /// <summary>The stat that decided a side by side, for a banner: " on Power, 7 vs 5" becomes ": ON POWER, 7 VS 5".</summary>
        static string Why(string why) => string.IsNullOrWhiteSpace(why) ? "" : ":" + why.ToUpperInvariant();

        void OnEvent(RaceEvent e)
        {
            switch (e.Kind)
            {
                case RaceEventKind.GreenFlag: Raise("GREEN FLAG", Green, White, 2.5); break;
                case RaceEventKind.Restart: Raise("GREEN FLAG", Green, White, 2.5); break;
                case RaceEventKind.Caution: Raise("CAUTION", Yellow, Ink, 3); break;
                case RaceEventKind.PitRoadOpen: Raise("PIT ROAD OPEN", Yellow, Ink, 2.5); break;
                case RaceEventKind.OneToGo: Raise("ONE TO GO", Yellow, Ink, 2.5); break;
                case RaceEventKind.Checkered: Raise("CHECKERED FLAG", White, Black, 4); break;
                // board Q146 in Unity (Q162): a car alongside you hands you Hold the Line, and the side by side ends HELD or PASSED
                case RaceEventKind.HoldOffered: Raise("ALONGSIDE: HOLD THE LINE", Purple, White, 1.6); break;
                case RaceEventKind.SideHeld:
                    if (Car(e.Other) is RaceCar held && held.IsMe) Raise("HELD" + Why(e.Text), Green, White, 2.4);
                    break;
                case RaceEventKind.SideCleared:
                    if (Car(e.Other) is RaceCar passed && passed.IsMe) Raise("PASSED" + Why(e.Text), Red, White, 2.4);
                    break;
            }
            string line = BoothLine(e);
            if (line != null)
            {
                Booth.Add(line);
                if (Booth.Count > 4) Booth.RemoveAt(0);
            }
        }

        void Raise(string text, Rgb bg, Rgb fg, double secs) => Banner = new Banner(text, bg, fg, Race.T, secs);

        string BoothLine(RaceEvent e)
        {
            RaceCar car = Car(e.Car), other = Car(e.Other);
            bool mine = (car != null && car.IsMe) || (other != null && other.IsMe);
            switch (e.Kind)
            {
                case RaceEventKind.Caution: return "Caution is out" + (e.Text != null ? ": " + e.Text : "");
                case RaceEventKind.Wreck: return car != null ? Label(car) + (other != null ? " and " + Label(other) : "") + " wreck" : null;
                case RaceEventKind.Dnf: return car != null ? Label(car) + (car.IsMe ? " are out of the race" : " is out of the race") : null;
                case RaceEventKind.Pass: return mine && car != null && other != null ? Label(car) + (car.IsMe ? " get by " : " gets by ") + Label(other) : null;
                case RaceEventKind.LuckyDog: return car != null ? Label(car) + (car.IsMe ? " get the free pass" : " gets the free pass") : null;
                case RaceEventKind.PitPenalty: return car != null ? Label(car) + ": pit road penalty" : null;
                // the slice's natCall: who got alongside you, and which stat won the side by side
                case RaceEventKind.HoldOffered: return car != null ? Label(car) + " is alongside you" + (e.Text != null && e.Text != "alongside you" ? " " + e.Text : "") + "!" : null;
                case RaceEventKind.SideHeld:
                    if (other != null && other.IsMe) return "You hold off " + Name(car) + (e.Text ?? "") + "!";
                    if (car != null && car.IsMe) return "Your driver can't make it stick and falls back in line" + (e.Text ?? "") + ". (auto move)";
                    return null;
                case RaceEventKind.SideCleared:
                    if (other != null && other.IsMe) return Name(car) + " clears you" + (e.Text ?? "") + ".";
                    if (car != null && car.IsMe) return "Your driver clears " + Name(other) + (e.Text ?? "") + ". (auto move)";
                    return null;
                case RaceEventKind.OutOfFuel: return car != null ? Label(car) + (car.IsMe ? " are out of fuel" : " is out of fuel") : null;
                // the slice's commentate on acceptRadio
                case RaceEventKind.RadioAnswered:
                    var who = RadioCalls.Get(e.Card).Who;
                    return e.Tier == (int)Tier.Success ? who + " call works." : e.Tier == (int)Tier.Neutral ? who + " call goes wrong. The spotter bailed you out: no harm done." : who + " call goes wrong.";
                case RaceEventKind.Checkered:
                    var lead = Race.Leader;
                    return lead.IsMe ? "You win it!" : Label(lead) + " takes the checkered flag";
            }
            return null;
        }

        RaceCar Car(int id)
        {
            if (id < 0) return null;
            foreach (var c in Race.Cars) if (c.Id == id) return c;
            return null;
        }

        static string Name(RaceCar c) => c == null ? "a car" : c.IsMe ? "you" : c.Ref.Name;

        static string Label(RaceCar c) => c.IsMe ? "You" : "#" + c.Ref.Number + " " + c.Ref.Name;
    }
}
