using System;
using System.Globalization;

namespace GreenFlag.Sim
{
    /// <summary>
    /// Board Q173: "skip to the next battle". In a stock car or late model race, when nobody is racing you (no car within
    /// BattleGap seconds ahead or behind) the race can fast-forward until something happens again: a car closes in, a caution,
    /// a risky crew call, a wreck ahead, the white flag, or MaxSec of racing. If your crew chief's pit plan comes up during a
    /// skip, the skip presses PIT for you and stops at pit entry, so you still play the stop. Under caution the same key skips
    /// the laps behind the pace car to the restart, going with the pit call on the board (the crew chief's unless you changed
    /// it), and stops at pit entry if that call is a stop.
    /// The sim runs exactly as it would; the player just plays no cards while it skips (draw beats still come, stale cards
    /// still go back). Karts never skip: kart sprints are busy from flag to flag.
    /// </summary>
    public static class SkipRules
    {
        /// <summary>A car this many seconds ahead of you or behind you (same lap, on track) is a battle.</summary>
        public static double BattleGap = 1.0;
        /// <summary>The last laps (leader's) are never skipped: 1 = the white flag lap.</summary>
        public static int FinalLaps = 1;
        /// <summary>A green-flag skip runs at most this much race time, then hands the race back so you can look around.</summary>
        public static double MaxSec = 90;
        /// <summary>Fast-forward speed (times real time; the playback speed buttons stack on top only when they are faster).</summary>
        public static double Speed = 16;
    }

    public sealed partial class Race
    {
        static readonly CultureInfo skipInv = CultureInfo.InvariantCulture;

        /// <summary>The skip exists in this race: a card race on a stock car or late model track.</summary>
        public bool SkipOn => CardsOn && !Track.Kart;
        /// <summary>A skip is running: the race time it started at.</summary>
        public double? SkipAt { get; private set; }
        public bool Skipping => SkipAt != null;
        /// <summary>The running skip (or the next one) is to the restart, under caution.</summary>
        public bool SkipToRestart => SkipAt != null ? skipCaution : Phase == RacePhase.Caution;
        /// <summary>Skips this race and the race seconds they covered.</summary>
        public int SkipCount;
        public double SkipSecs;
        bool skipCaution;
        int skipCautions;

        /// <summary>The nearest car within SkipRules.BattleGap ahead of or behind you on your lap (cars in the pits and out of the
        /// race don't count), with the gap in seconds (positive ahead). Null when nobody is that close.</summary>
        public RaceCar BattleCar(out double gap)
        {
            gap = 0;
            var me = Me;
            RaceCar best = null;
            double bestAbs = double.MaxValue;
            void Try(RaceCar c)
            {
                if (c == null || c.Dnf || c.Pit != null) return;
                double a = Math.Abs(GapSec(c, me));
                if (a <= SkipRules.BattleGap && a < bestAbs) { bestAbs = a; best = c; }
            }
            Try(AheadOf(me));
            Try(BehindOf(me));
            if (best != null) gap = GapSec(best, me);
            return best;
        }

        /// <summary>Your crew chief's pit plan is this lap (or past it) and you haven't asked for the stop.</summary>
        bool PlanLapNow => Phase == RacePhase.Green && Me.Pit == null && PitRequest == null && MyPlan is PitPlan p && LapOf(Me) >= p.Lap;

        string SkipCommon()
        {
            if (!SkipOn) return "No skipping in karts";
            if (Done || Phase == RacePhase.Finished) return "The race is over";
            if (Me.Dnf) return "You're out of the race";
            if (Me.Pit != null || PitGame != null) return "Pit stop";
            if (LapOf(Leader) > Track.Laps - SkipRules.FinalLaps) return "White flag";
            if (Radio != null && Radio.Kind == RadioKind.Mech) return "A risky crew call is on the radio";
            if (HazardCard != null) return "Wreck ahead";
            if (Attempt != null) return "A card is in play";
            return null;
        }

        string SkipBattle()
        {
            var b = BattleCar(out double g);
            if (b == null) return null;
            return g > 0 ? $"Battle: #{b.Ref.Number} is {g.ToString("0.0", skipInv)} s ahead" : $"Battle: #{b.Ref.Number} is {(-g).ToString("0.0", skipInv)} s behind";
        }

        /// <summary>Why a skip can't start right now, or null when it can.</summary>
        public string SkipBlock()
        {
            var why = SkipCommon();
            if (why != null) return why;
            if (Phase == RacePhase.Caution) return null;
            if (Phase == RacePhase.Restart) return "Restart";
            if (Phase != RacePhase.Green) return "Not on green yet";
            return SkipBattle();
        }

        /// <summary>Starts a skip. Returns null, or why it can't (SkipBlock).</summary>
        public string SkipStart()
        {
            if (Skipping) return null;
            var why = SkipBlock();
            if (why != null) return why;
            SkipAt = T; skipCaution = Phase == RacePhase.Caution; skipCautions = Cautions; SkipCount++;
            return null;
        }

        /// <summary>Call after each tick while skipping: presses PIT on the crew chief's plan lap, and ends the skip when its
        /// battle, caution, restart, stop or limit comes. Returns why it ended, or null while it runs on.</summary>
        public string SkipStep()
        {
            if (!Skipping) return null;
            if (!skipCaution && PlanLapNow) PressPit();
            string why = SkipCommon();
            if (why == null)
            {
                if (skipCaution)
                {
                    if (Cautions != skipCautions) why = "Another caution";
                    else if (Phase != RacePhase.Caution) why = "Restart: back to green";
                }
                else if (Cautions != skipCautions || Phase != RacePhase.Green) why = "Caution";
                else if (T - SkipAt.Value >= SkipRules.MaxSec) why = SkipRules.MaxSec.ToString("0", skipInv) + " s skipped";
                else why = SkipBattle();
            }
            if (why != null) SkipEnd();
            return why;
        }

        /// <summary>Ends a running skip (you took over).</summary>
        public void SkipEnd()
        {
            if (!Skipping) return;
            SkipSecs += T - SkipAt.Value;
            SkipAt = null;
        }
    }
}
