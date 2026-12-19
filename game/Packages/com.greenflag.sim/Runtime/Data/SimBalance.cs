namespace GreenFlag.Sim
{
    /// <summary>
    /// The dials from the slice's BAL "engine" preset (the default the slice ships with), plus the PIT, DZ, KART, LATE and pit
    /// mini-game (PG) constants. One instance per race, so the harness can sweep them.
    /// </summary>
    public sealed class SimBalance
    {
        // BAL (engine preset)
        public double AiWreck = 0.2;
        public double TireGrip = 0.08;
        public bool Hazard = true;
        public double HazardWin = 2.5;
        public double HazardCatch = 0.6;
        public double Pressure = 0.6;
        public double PressureCap = 18;
        public double WreckDmg = 1.3;
        public double AiStop = 0.9;
        public bool TrackWreck = true;
        public bool ChiefSmart = true;
        public int PitAuto = 3;

        // PIT
        public double PitLimit = 0.42;
        public double PitPace = 0.55;
        public double TireTwo = 6.5, TireFour = 11.5;
        public double FuelT = 6, FuelBase = 1.5;
        public double CautionBurn = 0.35;
        public double OpenAfter = 0.3;

        // DZ (damage zones)
        public double DzPaceNose = 0.12, DzPaceSide = 0.05, DzPaceTail = 0.06;
        public double DzDraft = 0.012, DzDraftMin = 0.5, DzWear = 0.012;

        // KART and LATE: how much car and driver stats move pace, as a share of a stock car
        public double KartSpec = 0.35;
        public double LateSpec = 0.6;
        /// <summary>Step 40: kart AI styles (train rats slingshot out of the tow, late brakers dive at hairpins, bumpers push your
        /// fairing in, blockers cover the inside). Off = the browser slice's kart field, for comparing with it.</summary>
        public bool KartField = true;
        public double KartBump = 0.35, KartCover = 6;
        /// <summary>Step 41: the late model field runs its own tire strategies (tire savers stay out under caution, chargers take four
        /// and charge), and on any late model track a car on much fresher tires gets a read on the car it is passing
        /// (LateFresh per point of tire past LateFreshGap, up to LateFreshCap). Off = the browser slice's late model field.</summary>
        public bool LateField = true;
        public double LateFresh = 0.4, LateFreshGap = 15, LateFreshCap = 12;
        /// <summary>Step 42: the premier stock series' track rules. Each kind of stock car track (superspeedway, intermediate,
        /// short track, road course) moves card reads and the race its own way (Race.Rules.cs). Off = the browser slice's stock races.</summary>
        public bool StockRules = true;
        /// <summary>Step 43: class drivers race you by their Grudge (Race.Rivals.cs). A field without class drivers is unchanged.</summary>
        public bool Rivals = true;
        /// <summary>Extra pace lost per point of tire wear on an intermediate, and pace per notch of aero on a road course.</summary>
        public double IntFalloff = 0.06, RoadAero = 0.002;
        /// <summary>Natural passing (board Q143-Q152, Race.Natural.cs and the slice's NAT block): Pressure instead of the 15 to 20 s
        /// pass timer, pass zones, Look / Alongside / Clear or Fall back, Hold the Line, dirty air, oval lines and pushes, AI covering AI,
        /// a tire cliff, AI memory, stat matchups on cards and in side by sides. Off = the timed auto move.</summary>
        public bool Natural = true;
        /// <summary>Board Q160: card read per point the late model or stock field has grown since you joined the series.</summary>
        public double GrowRead = 6;
        /// <summary>Board Q164: extra card read per answer point (the top teams' cars are already at 10, so the read carries it).</summary>
        public double AnsRead = 4;
        /// <summary>Board Q164: pace for every other stock car per answer point (about one Power point).</summary>
        public double AnsPace = 0.003;
        public double NatFollow = 0.7, NatPBase = 3.2, NatPPace = 80, NatPStat = 0.06, NatDecay = 12, NatRestartSec = 8, NatLookSec = 0.7;
        public double NatSideMin = 1.3, NatSideMax = 2.6, NatSideLoss = 0.97, NatHighK = 1.25, NatHighP = 0.3;
        public double NatDirty = 0.012, NatDirtyGap = 0.4, NatTrain = 0.004, NatPush = 0.002, NatPusher = 6, NatNoPush = -8;
        public int NatTrainMax = 3;
        public double NatCliffAt = 32, NatCliffK = 0.04, NatMemSec = 25, NatMemRead = 6, NatMemRate = 1.5;
        public double NatEdgeK = 3, NatEdgeTire = 0.15, NatEdgeCap = 15, NatCoverChance = 0.35, NatCoverDef = 15, NatCoverSec = 5;
        public double NatOddsK = 1.5, NatOddsCap = 6, NatIdleK = 0.08, NatVsMe = 1.3, NatWreckK = 1.3, NatHoldWait = 2.5, NatHunt = 3;
        /// <summary>Board Q163: Hold the Line comes only when the side by side is in doubt (roll + car edge in [NatHoldLo, NatHoldHi)),
        /// at least NatHoldCd seconds after you last played it, and NatHoldBase + Defense / NatHoldPer times a race.</summary>
        public double NatHoldCd = 20, NatHoldLo = 43, NatHoldHi = 95;
        public int NatHoldBase = 1, NatHoldPer = 3;
        public double LateCrossMe = 0.45, LateCrossAi = 0.004, LateCrossCd = 14, LateCrossWin = 0.6;

        // BAL: cards, beats, combos and Focus (only used when the race has a card layer, RaceSetup.Loadout)
        /// <summary>Seconds of slow-mo in a full Focus bar, and how much of the bar each draw beat refills.</summary>
        public double FocusSec = 8, FocusRegen = 0.5;
        /// <summary>Race speed while a card is selected and Focus lasts.</summary>
        public double Slowmo = 0.1;
        /// <summary>Crew chief warns you at Heat 3.</summary>
        public bool Overdrive = true;
        /// <summary>Unplayed green-flag cards go back to the deck after this many beats.</summary>
        public int Fleeting = 2;
        /// <summary>Share of a card's tire cost you pay, and how much of it a success refunds (1 = all).</summary>
        public double TireCost = 0.5, Refund = 1;
        /// <summary>Timed draws (only after a caution hands its restart cards back; draws are beats otherwise).</summary>
        public double DrawEvery = 30;
        /// <summary>Combos: cards drawn after a landed card (once per beat), weight of linked cards in that draw.</summary>
        public int ChainDraw = 1, FollowMin = 1, FollowCap = 1;
        public double LinkW = 3;
        public double ComboWin = 8, ComboBonus = 6, ComboCap = 12;
        /// <summary>A card can't combo off itself.</summary>
        public bool ComboNew = true;
        /// <summary>Crew Board: charges to fill, and cards drawn when it fills.</summary>
        public int Board = 3, BoardDraw = 1;
        public bool TossFx = true, RiskFocus = true, Reel = true;
        public double OddsAdj = -5, CfLine = 14, OddsCap = 0.9;
        /// <summary>Q153: kart cards cap lower than stock cards (0 = same cap).</summary>
        public double KartOddsCap = 0.85;
        /// <summary>The crew chief waves you out this long after the release window closes.</summary>
        public double ChiefLate = 5;
        /// <summary>Your stops are the pit mini-game (off = the step 26 timed stop).</summary>
        public bool PitGame = true;

        // PG (pit mini-game)
        public double PgPlanSec = 12, PgAdjT = 4, PgFixT = 4, PgEarly = 1, PgLooseK = 0.6, PgLooseT = 3, PgStaleK = 1;
        public int PgHand = 5, PgPrepMax = 3, PgMaxAdj = 3;

        public static SimBalance Engine() => new SimBalance();
    }
}
