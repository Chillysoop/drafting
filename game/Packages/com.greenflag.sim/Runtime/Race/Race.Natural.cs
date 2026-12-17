using System;
using System.Collections.Generic;

namespace GreenFlag.Sim
{
    /// <summary>One AI move in progress (natural passing): the car it is attacking, which step it is on and the roll that decides it.</summary>
    public sealed class Battle
    {
        public RaceCar Target;
        public bool Side;
        public double T0, Until, Raw, Roll;
        public bool Wreck, High, Push;
    }

    /// <summary>Counts of natural passing moves in a race (the harness compares them with the slice).</summary>
    public sealed class NatStats
    {
        public int Looks, Covered, Sides, Held, Cleared, Wrecks, Covers;
        /// <summary>Side by sides on you that were not close enough for a Hold the Line card (board Q163).</summary>
        public int HoldSkip;
    }

    /// <summary>What your upgrades did this race, against the car you started your career with (the Upgrade report, board Q152).</summary>
    public sealed class GearTally
    {
        public int Cards, Battles, Held, Won;
        public double Pts, Succ;
    }

    /// <summary>One stat your upgrades moved: the car you started your career with against yours today.</summary>
    public sealed class StatUp
    {
        public string Stat;
        public int From, To;
    }

    /// <summary>The results screen's Upgrade report (board Q152): which stats moved since your first car, the pace they are
    /// worth, and what they did this race (the card odds they added and the side by side battles they decided).</summary>
    public sealed class UpgradeReport
    {
        public List<StatUp> Ups = new List<StatUp>();
        /// <summary>Pace from car and driver stats, in percent.</summary>
        public double Pace;
        /// <summary>Cards whose odds used an upgraded stat, and the average success chance it added (0..1).</summary>
        public int Cards;
        public double Succ;
        /// <summary>Side by side battles you were in, passes held off and made that your first car would have lost or missed.</summary>
        public int Battles, Held, Won;
    }

    public sealed partial class Race
    {
        public readonly NatStats Nat = new NatStats();
        public readonly GearTally Gear = new GearTally();
        /// <summary>The car you started your career with (RaceSetup.StartCar); null = no Upgrade report.</summary>
        public CarStats StartCar;
        /// <summary>Board Q160: how far the field has grown since you joined the series; each point reads Bal.GrowRead lower.</summary>
        public int FieldUp;
        /// <summary>Board Q164: the part of FieldUp your winning seasons earned; each also reads Bal.AnsRead lower.</summary>
        public int FieldAns;
        /// <summary>The car alongside you while the Hold the Line card is up, and how that card landed.</summary>
        public RaceCar SideBy;
        public Tier? HoldTier;
        HandCard holdCard;
        /// <summary>No Hold the Line card (the first-lap tutorial keeps the hand to the cards it is teaching, like the slice's TUT).</summary>
        public bool HoldOff;
        /// <summary>Board Q163: no new Hold the Line card before this race time, and how many you have played this race.</summary>
        public double HoldCdUntil;
        public int HoldsUsed;
        /// <summary>Hold the Line cards a race: NatHoldBase + your Defense / NatHoldPer (Defense 4 gives 2, 9 gives 4).</summary>
        public int HoldMax => Bal.NatHoldBase + Me.Stats.Defense / Bal.NatHoldPer;

        public static readonly string[] NatStatKeys = { "Power", "Handling", "Aero", "Durability", "Racecraft", "Defense", "Consistency", "TireMgmt" };

        static int StatOf(CarStats s, string k)
        {
            switch (k)
            {
                case "Power": return s.Power;
                case "Handling": return s.Handling;
                case "Aero": return s.Aero;
                case "Durability": return s.Durability;
                case "Racecraft": return s.Racecraft;
                case "Defense": return s.Defense;
                case "Consistency": return s.Consistency;
                default: return s.TireMgmt;
            }
        }

        string NatName(RaceCar c) => c.IsMe ? "you" : LastName(c);

        /// <summary>Q144: where a move can start (straights and corner entries; restarts anywhere; never esses or sweepers).</summary>
        bool NatZone(RaceCar car)
        {
            if (T - LastGreenAt < Bal.NatRestartSec) return true;
            var s = SpotOf(car);
            if (s.Turn) return false;
            if (Track.IsPath && (s.Kind == TurnKind.Esses || s.Kind == TurnKind.Sweeper)) return false;
            return true;
        }

        /// <summary>Q143: Pressure builds while a car is stuck behind a slower one; when it is full the car attacks in the next pass zone.</summary>
        void NatTick(double dt)
        {
            if (Phase != RacePhase.Green)
            {
                foreach (var c in Cars) { c.Press = 0; if (c.Bat != null) NatEnd(c); }
                return;
            }
            var D = Diff;
            for (int i = 0; i < Order.Count; i++)
            {
                var c = Order[i];
                if (c.Dnf) continue;
                if (c.Bat != null) { NatBattle(c); continue; }
                var a = i > 0 ? Order[i - 1] : null;
                bool autoPass = !c.IsMe || D.Level == DifficultyLevel.Easy;
                if (a == null || a.Dnf || a.Pit != null || c.Pit != null || c.Spinning > 0 || !autoPass || c.Overtake != null || GapSec(a, c) > Bal.NatFollow)
                {
                    c.Press = Math.Max(0, c.Press - Bal.NatDecay * dt);
                    continue;
                }
                var s = SpotOf(c);
                double dp = PaceMult(c) - PaceMult(a);
                int sd = s.Turn ? c.Stats.Handling - a.Stats.Handling : c.Stats.Power - a.Stats.Power;
                double rate = Bal.NatPBase * (c.Trait == Trait.Aggressive ? 1 / 0.85 : 1) * (c.IsMe ? 1 : D.Aggr) * (1 + Math.Max(0, dp) * Bal.NatPPace) * SimMath.Clamp(1 + sd * Bal.NatPStat, 0.6, 1.6);
                if (c.MemFoe == a && T < c.MemUntil) rate *= Bal.NatMemRate;
                if (a.IsMe) rate *= Bal.NatVsMe * (1 + IdlePressure() * Bal.NatIdleK);
                if (a.IsMe && IsRival(c) && !rivalPaid.Contains(c.Id) && GrudgeOf(c) >= 6) rate *= Bal.NatHunt;   // a Hot rival hunts you down for payback
                c.Press = Math.Min(100, c.Press + rate * dt);
                if (c.Press >= 100 && a.Bat == null && a.BatBy == null && NatZone(c)) NatStart(c, a);
            }
        }

        /// <summary>The read a car gets on a pass of the car ahead, before noise (the timed auto move uses it too). Null = a rival
        /// paid you back instead.</summary>
        (double read, double def, double sd, double cfT)? PassRead(RaceCar car, RaceCar a)
        {
            var D = Diff;
            double read = 46 + (PaceMult(car) - PaceMult(a)) * 900 + (car.Stats.Racecraft - a.Stats.Defense) * 3 - (Track.PassDiff - 1) * 25 + ShapeAi(car);
            if (car.Trait == Trait.Aggressive) read += 8;
            if (!car.IsMe) read += (D.Aggr - 1) * 20;
            if (car.Trait == Trait.Closer && Leader.Dist > Track.Laps * 0.8) read += 10;
            if (car.Trait == Trait.Restarter && T - LastGreenAt < 12) read += 15;
            if (a.Trait == Trait.Wall) read -= 10;
            read += KartAi(car, a);
            read += LateRead(car, a);
            // defending makes a pass harder, but should not make the attacker more likely to crash
            double def = 0;
            if (a.HasEffect(EffectKind.Block)) def += 35;
            if (a.HasEffect(EffectKind.Hold)) def += 30;
            if (a.IsMe) read += D.VsMe + (Heat >= 3 ? Heat * 4 : 0) + IdlePressure();
            if (a.IsMe && IsRival(car)) { var lean = RivalAttack(car); if (lean == null) return null; read += lean.Value; }
            if (car.IsMe) read += D.Auto;
            double sd = Math.Max(8, 16 - car.Stats.Consistency * 0.6) + (car.Trait == Trait.Rookie ? 4 : 0);
            double cfT = 6 * Track.Contact;
            if (car.Trait == Trait.Aggressive) cfT += 3;
            if (car.Trait == Trait.Veteran) cfT -= 3;
            if (car.IsMe && D.Level == DifficultyLevel.Easy) cfT = -99;
            if (Bal.Natural && car.MemFoe == a && T < car.MemUntil) read += Bal.NatMemRead; // Q150: he just passed us, get him back
            return (read, def, sd, cfT);
        }

        void NatStart(RaceCar c, RaceCar a)
        {
            var pr = PassRead(c, a);
            c.Press = 0;
            if (pr == null) return;
            var (read, d0, sd, cfT) = pr.Value;
            double raw = read + Rng.Gauss() * sd, def = d0;
            if (a.HasEffect(EffectKind.Cover)) def += Bal.NatCoverDef;
            double trackK = Bal.TrackWreck && Track.AiWreckK.HasValue ? Track.AiWreckK.Value : 1;
            bool wr = raw < cfT && Rng.NextDouble() < Bal.NatWreckK * Bal.AiWreck * trackK;
            bool oval = !Track.IsPath && !Track.Kart, high = false;
            if (oval && (def > 0 || Rng.NextDouble() < Bal.NatHighP)) high = true;
            var b = BehindOf(c);
            bool push = high && b != null && b.Pit == null && GapSec(c, b) < Track.DraftRange;
            c.Bat = new Battle { Target = a, T0 = T, Until = T + Bal.NatLookSec, Raw = raw, Roll = raw - def, Wreck = wr, High = high, Push = push };
            a.BatBy = c;
            Nat.Looks++;
        }

        void NatEnd(RaceCar c)
        {
            var B = c.Bat;
            if (B == null) return;
            c.Bat = null;
            if (B.Target.BatBy == c) B.Target.BatBy = null;
            if (B.Target.IsMe) NatDropHold();
        }

        /// <summary>Q145: Look (the defender can cover), Alongside (both lose a little time, the car stats decide), Clear or Fall back.</summary>
        void NatBattle(RaceCar c)
        {
            var B = c.Bat; var a = B.Target;
            if (a.Dnf || a.Pit != null || c.Pit != null || c.Spinning > 0 || a.Spinning > 0 || AheadOf(c) != a) { NatEnd(c); return; }
            if (T < B.Until) return;
            if (!B.Side)
            {
                if (!B.Wreck && B.Roll < 30)
                {
                    Slow(c, 0.25); c.Press = 30; Nat.Covered++;
                    if (!KartBumped(c, a)) Emit(RaceEventKind.AutoLift, c, a, a.IsMe ? "you shut the door" : "tucks back in");
                    NatEnd(c);
                    return;
                }
                B.Side = true;
                double dur = Rng.Rand(Bal.NatSideMin, Bal.NatSideMax) * (B.High ? Bal.NatHighK : 1);
                B.Until = T + dur; Nat.Sides++;
                if (a.IsMe)
                {
                    double f = B.Roll + NatEdge(c, a, B, null, null).v;
                    if (f >= Bal.NatHoldLo && f < Bal.NatHoldHi) NatOfferHold(c); else Nat.HoldSkip++;
                }
                Emit(RaceEventKind.AutoAlongside, c, a, B.High ? (B.Push ? "up top with a push" : "up top with no help") : "on the inside");
                return;
            }
            if (a.IsMe && Attempt != null && Attempt.Def.Id == "hold_line" && T < B.Until + Bal.NatHoldWait) return;
            var e = NatEdge(c, a, B, null, null);
            double fin = B.Roll + e.v;
            var ht = a.IsMe ? HoldTier : null;
            if (ht != null) fin += HoldShift(ht.Value);
            if (B.Wreck || (ht == Tier.CritFail && Rng.NextDouble() < 0.5))
            {
                NatEnd(c); Nat.Wrecks++;
                Wreck(c, ht == Tier.CritFail || Rng.NextDouble() < (a.IsMe ? 0.3 : 0.5) ? a : null, "makes contact side by side");
                return;
            }
            NatGearTip(c, a, B, e.v, fin);
            NatEnd(c);
            if (fin < 55)
            {
                Slow(c, 0.3); c.Press = 35; Nat.Held++;
                Emit(RaceEventKind.SideHeld, c, a, NatWhy(e.top, false));
            }
            else
            {
                StartOvertake(c, 1);
                if (fin > 92) AddPace(c, 1.01, 6);
                a.MemFoe = c; a.MemUntil = T + Bal.NatMemSec;
                Nat.Cleared++;
                Emit(RaceEventKind.SideCleared, c, a, NatWhy(e.top, true));
            }
        }

        double HoldShift(Tier t) => t == Tier.CritSuccess ? -60 : t == Tier.Success ? -35 : t == Tier.Fail ? 12 : t == Tier.CritFail ? 25 : 0;

        /// <summary>Q151: the car stats that decide a side by side. Power on a straight, Handling in a turn, fresher tires, and up top on
        /// an oval a push from the car behind (Aero makes it work). cs / as swap in other stats (the Upgrade report's first car).</summary>
        public (double v, (string what, double v, int mine, int theirs) top) NatEdge(RaceCar c, RaceCar a, Battle B, CarStats cs, CarStats aS)
        {
            cs = cs ?? c.Stats; aS = aS ?? a.Stats;
            var s = SpotOf(c);
            var T = new List<(string, double, int, int)>();
            if (s.Turn) T.Add(("Handling", (cs.Handling - aS.Handling) * Bal.NatEdgeK, cs.Handling, aS.Handling));
            else T.Add(("Power", (cs.Power - aS.Power) * Bal.NatEdgeK, cs.Power, aS.Power));
            T.Add(("fresher tires", (c.Tires - a.Tires) * Bal.NatEdgeTire, (int)Math.Round(c.Tires), (int)Math.Round(a.Tires)));
            if (B.High) T.Add(B.Push ? ("the push", Bal.NatPusher + (cs.Aero - aS.Aero) * 2, cs.Aero, aS.Aero) : ("no push up top", Bal.NatNoPush, 0, 0));
            double v = 0;
            foreach (var x in T) v += x.Item2;
            v = SimMath.Clamp(v, -Bal.NatEdgeCap, Bal.NatEdgeCap);
            SimMath.StableSort(T, (x, y) => Math.Abs(y.Item2).CompareTo(Math.Abs(x.Item2)));
            return (v, T[0]);
        }

        /// <summary>Q152: the stat that won it, for the call-out ("on Power, 7 vs 5"). Empty when nothing stood out.</summary>
        static string NatWhy((string what, double v, int mine, int theirs) t, bool won)
        {
            if (t.what == null || Math.Abs(t.v) < 3 || (t.v > 0) != won) return "";
            return t.what == "Power" || t.what == "Handling" ? $"on {t.what}, {(won ? t.mine + " vs " + t.theirs : t.theirs + " vs " + t.mine)}" : "on " + t.what;
        }

        /// <summary>Q146: a Hold the Line card while someone is alongside you (Q163: close battles only, 20 s apart, HoldMax a race).</summary>
        void NatOfferHold(RaceCar by)
        {
            if (HoldOff || !CardsOn || holdCard != null || Hand.Count >= HandMax || T < HoldCdUntil || HoldsUsed >= HoldMax) return;
            HoldTier = null; SideBy = by;
            holdCard = new HandCard { Uid = nextUid++, Id = "hold_line", Special = true, Beat = Beats };
            Hand.Add(holdCard);
            if (Selected == null) Selected = holdCard.Uid;
            Emit(RaceEventKind.HoldOffered, by, Me, "alongside you");
        }

        void NatDropHold()
        {
            SideBy = null; HoldTier = null; holdCard = null;
            if (!CardsOn) return;
            for (int i = Hand.Count - 1; i >= 0; i--)
                if (Hand[i].Id == "hold_line") { if (Selected == Hand[i].Uid) Selected = null; Hand.RemoveAt(i); }
        }

        /// <summary>Q149: an AI car covers the inside from any car pressing it, not only from you.</summary>
        bool NatCover(RaceCar car)
        {
            var b = BehindOf(car);
            if (b == null || b.IsMe || b.Pit != null || GapSec(car, b) >= 0.6 || b.Press < 50) return false;
            double k = car.Trait == Trait.Wall ? 1.5 : car.Trait == Trait.Veteran ? 1.2 : 1;
            if (Rng.NextDouble() >= Bal.NatCoverChance * k * Diff.Aggr) return false;
            car.Effects.Add(new CarEffect { Kind = EffectKind.Cover, Until = T + Bal.NatCoverSec });
            Nat.Covers++;
            return true;
        }

        /// <summary>Q147 + Q148: dirty air in corners (less with Handling) and, on ovals, a line of cars in the draft pushes the whole line.</summary>
        double NatAir(RaceCar c, RaceCar a, int i)
        {
            double g = GapSec(a, c), x = 0;
            if (g < Bal.NatDirtyGap && SpotOf(c).Turn) x -= Bal.NatDirty * (1 - g / Bal.NatDirtyGap) * SimMath.Clamp(1 - (c.Stats.Handling - 5) * 0.08, 0.5, 1.5);
            if (!Track.IsPath && !Track.Kart)
            {
                double k = Track.Draft / 0.012;
                if (g < Track.DraftRange)
                {
                    int n = 0; var b = c; int j = i - 1;
                    while (j >= 0 && n < Bal.NatTrainMax) { var q = Order[j]; if (q.Dnf || q.Pit != null || GapSec(q, b) >= Track.DraftRange) break; n++; b = q; j--; }
                    x += Bal.NatTrain * Math.Max(0, n - 1) * k;
                }
                var bh = i + 1 < Order.Count ? Order[i + 1] : null;
                if (bh != null && !bh.Dnf && bh.Pit == null && GapSec(c, bh) < 0.3) x += Bal.NatPush * k;
            }
            return x;
        }

        /// <summary>Q150: past the cliff (later with Tire Mgmt) worn tires lose grip fast.</summary>
        double NatCliff(RaceCar car)
        {
            double cl = Bal.NatCliffAt - (car.Stats.TireMgmt - 5) * 3;
            return car.Tires < cl ? 1 - Bal.NatCliffK * (cl - car.Tires) / cl : 1;
        }

        double NatSide(RaceCar car) => (car.Bat != null && car.Bat.Side) || (car.BatBy != null && car.BatBy.Bat != null && car.BatBy.Bat.Side) ? Bal.NatSideLoss : 1;

        /// <summary>Q151: your car against the car you're racing, on the card: Power on a straight, Handling in a turn.</summary>
        int NatOdds(CardDef cd, CardCtx c, OddsBuilder R, CarStats st)
        {
            var f = cd.Family;
            var o = f == CardFamily.Defend ? c.Behind : f == CardFamily.Pass || f == CardFamily.Draft ? c.Ahead : null;
            if (o == null) return 0;
            bool turn = c.Seg.Turn;
            int mine = turn ? st.Handling : st.Power, th = turn ? o.Stats.Handling : o.Stats.Power;
            int v = (int)SimMath.Clamp(SimMath.RoundJs((mine - th) * Bal.NatOddsK), -Bal.NatOddsCap, Bal.NatOddsCap);
            if (R != null && v != 0) R.A(v, $"{(turn ? "Handling" : "Power")} {mine} vs {th}", "gear");
            return v;
        }

        /// <summary>The stat lines of a card's read for a given car (the Upgrade report compares yours with the car you started with).</summary>
        int GearPts(CardDef cd, CardCtx c, CarStats st)
        {
            var f = cd.Family; int v = 0;
            if (f == CardFamily.Pass || f == CardFamily.Draft) v += (st.Racecraft - 5) * 2;
            if (f == CardFamily.Defend) v += Rd((st.Defense - 5) * 2.5);
            if (f == CardFamily.Pass && c.Seg.Turn) v += Rd((st.Handling - 5) * 1.5);
            if (Bal.Natural) v += NatOdds(cd, c, null, st);
            return v;
        }

        void NatGearCard(CardDef cd, CardCtx c, Odds o)
        {
            if (StartCar == null) return;
            int d = GearPts(cd, c, Me.Stats) - GearPts(cd, c, StartCar);
            if (d == 0) return;
            Gear.Cards++; Gear.Pts += d;
            Gear.Succ += OddsMath.Phi((o.Read - 58) / o.Sd) - OddsMath.Phi((o.Read - d - 58) / o.Sd);
        }

        /// <summary>A battle you were in: would the car you started with have got the same result?</summary>
        void NatGearTip(RaceCar c, RaceCar a, Battle B, double ev, double fin)
        {
            if (StartCar == null || !(c.IsMe || a.IsMe)) return;
            Gear.Battles++;
            var e0 = c.IsMe ? NatEdge(c, a, B, StartCar, null) : NatEdge(c, a, B, null, StartCar);
            double f0 = fin - ev + e0.v;
            if (a.IsMe) f0 += (Me.Stats.Defense - StartCar.Defense) * 3; else f0 -= (Me.Stats.Racecraft - StartCar.Racecraft) * 3;
            if (a.IsMe && fin < 55 && f0 >= 55) Gear.Held++;
            if (c.IsMe && fin >= 55 && f0 < 55) Gear.Won++;
        }


        /// <summary>A stat's name as the Upgrade report prints it.</summary>
        public static string GearStatName(string k) => k == "TireMgmt" ? "Tire Mgmt" : k;

        /// <summary>The Upgrade report for this race (the slice's gearReport), or null when nothing has changed since your first
        /// car, there is no first car, or natural passing is off.</summary>
        public UpgradeReport GearReport()
        {
            if (StartCar == null || !Bal.Natural) return null;
            var r = new UpgradeReport();
            foreach (var k in NatStatKeys)
            {
                int a = StatOf(StartCar, k), b = StatOf(Me.Stats, k);
                if (a != b) r.Ups.Add(new StatUp { Stat = k, From = a, To = b });
            }
            if (r.Ups.Count == 0) return null;
            r.Pace = (Me.Stats.Rating - StartCar.Rating) * 100;
            r.Cards = Gear.Cards; r.Succ = Gear.Cards > 0 ? Gear.Succ / Gear.Cards : 0;
            r.Battles = Gear.Battles; r.Held = Gear.Held; r.Won = Gear.Won;
            return r;
        }
    }
}
