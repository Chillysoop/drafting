using System;
using System.Collections.Generic;
using static GreenFlag.Sim.CardFamily;

namespace GreenFlag.Sim
{
    /// <summary>
    /// Board Q169: the bigger stock car and late model card pool (48 cards on top of the slice's 25, so 73 with the three race-dealt
    /// specials). They come from reward picks like any other card; the personas' starting decks are unchanged, so the browser
    /// parity check is not affected. Signature cards (rare) set a stance for the rest of the race: see <see cref="StanceDef"/>.
    /// Kin says which older card a new one counts as for the track rules, conditions and the deck builder's track fit.
    /// </summary>
    public static class PoolCards
    {
        static int Rd(double x) => (int)SimMath.RoundJs(x);
        const string NoAhead = "No car ahead";

        /// <summary>A short race (the Millbrook night sprint, 18 laps with no stop): cards that cost no tires or push hard read better.</summary>
        internal static bool Sprint(CardCtx c) => c.Track.Laps <= 30;
        static double Left(CardCtx c) => c.Track.Laps - c.Car.Dist;

        /// <summary>A signature card: lands its stance (full on a success, more Momentum on a critical, half strength on a neutral). Never fails:
        /// a signature card is a commitment, not a gamble, so its read starts high and the bot plays it early.</summary>
        internal static CardDef Signature(string id, string name, CardFamily fam, StanceDef st, string text, string real, int b, Action<CardCtx, OddsBuilder> extra = null, bool kart = false)
        {
            return new CardDef
            {
                Id = id, Name = name, Family = fam, Rarity = Rarity.Rare, Kart = kart, Stance = st, Zone = CardRules.ZoneOf(fam), Toss = TossKind.Draw,
                Text = text + " One signature card a race.", Real = real,
                Can = c => c.R.StanceCard != null ? "One signature card a race" : null,
                Read = (c, R) =>
                {
                    R.B(b);
                    extra?.Invoke(c, R);
                },
                OnCritSuccess = c => { c.R.SetStance(c.Card, 1); c.Mom(2); },
                OnSuccess = c => { c.R.SetStance(c.Card, 1); c.Mom(1); },
                OnNeutral = c => c.R.SetStance(c.Card, 0.5),
            };
        }

        public static readonly StanceDef FreightTrain = new StanceDef { Name = "Freight Train", Fams = new[] { Draft }, Bonus = 8, MomOn = new[] { Draft } };
        public static readonly StanceDef ChromeHorn = new StanceDef { Name = "Chrome Horn", Fams = new[] { Pass }, Bonus = 6, HeatMul = 0.5, MomOn = new[] { Pass } };
        public static readonly StanceDef IronWall = new StanceDef { Name = "Iron Wall", Fams = new[] { Defend }, Bonus = 10, MomOn = new[] { Defend } };
        public static readonly StanceDef LongRun = new StanceDef { Name = "Long Run Setup", Fams = new[] { Car }, Bonus = 6, TireMul = 0.5, Wear = 0.8 };
        public static readonly StanceDef CoolHead = new StanceDef { Name = "Cool Head", Fams = new[] { Crew }, Bonus = 8, HeatMul = 0.4, MomOn = new[] { Crew } };
        public static readonly StanceDef RestartAce = new StanceDef { Name = "Restart Ace", Fams = new[] { Restart, Pit }, Bonus = 12, MomOn = new[] { Restart } };
        public static readonly StanceDef AllIn = new StanceDef { Name = "All In", Fams = new[] { Risk }, Bonus = 12, Other = -3, MomOn = new[] { Risk } };

        public static IEnumerable<CardDef> All()
        {
            // ---------------------------------------------------------------- drafting
            yield return new CardDef
            {
                Id = "ride_bumper", Name = "Ride His Bumper", Family = Draft, Rarity = Rarity.Common, Kin = "tuck_in", Zone = DamageZone.Nose, Toss = TossKind.Chain,
                Text = "Sit right on his bumper: +2.5% speed for 15 s. He gets nervous: -0.2 s for him.", Real = "Filling his mirror so he has to think about you instead of the car ahead.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 0.8 ? "Get closer first" : null,
                Read = (c, R) =>
                {
                    R.B(58);
                    if (c.GapA < 0.3) R.A(14, "On his bumper"); else if (c.GapA < 0.6) R.A(4, "Close"); else R.A(-10, "A bit far back");
                    R.A(Rd(c.Track.DraftBias * 10), c.Track.Type);
                    if (c.Ahead != null && c.Ahead.Trait == Trait.Rookie) R.A(6, "Rookie ahead");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.03, 18); c.Slow(c.Ahead, 0.35); c.Mom(1); },
                OnSuccess = c => { c.Pace(c.Car, 1.025, 15); c.Slow(c.Ahead, 0.2); },
                OnNeutral = c => c.Pace(c.Car, 1.01, 8),
                OnFail = c => c.Slow(c.Car, 0.3),
            };
            yield return new CardDef
            {
                Id = "fuel_draft", Name = "Coast in the Draft", Family = Draft, Rarity = Rarity.Common, Kin = "tuck_in", Zone = DamageZone.Nose, Toss = TossKind.Cool,
                Text = "Let the car ahead pull you along: +1.5% speed and tire wear -25% for 25 s.", Real = "Riding in the draft to save the car while you wait for the run.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > c.Track.DraftRange * 1.5 ? "Out of the draft" : null,
                Read = (c, R) =>
                {
                    R.B(64); double d = c.Track.DraftRange;
                    if (c.GapA < d * 0.6) R.A(10, "Tucked in"); else if (c.GapA > d) R.A(-12, "Edge of the draft");
                    R.A(Rd(c.Track.DraftBias * 8), c.Track.Type);
                    if (c.Behind != null && c.GapB < 0.4) R.A(-8, "Pressure behind");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.02, 30); c.WearFx(c.Car, 0.65, 30); c.Mom(1); },
                OnSuccess = c => { c.Pace(c.Car, 1.015, 25); c.WearFx(c.Car, 0.75, 25); },
                OnNeutral = c => c.WearFx(c.Car, 0.85, 15),
                OnFail = c => c.Slow(c.Car, 0.25),
            };
            yield return new CardDef
            {
                Id = "run_down", Name = "Run Him Down", Family = Draft, Rarity = Rarity.Common, Kin = "tuck_in", Zone = DamageZone.Nose, Toss = TossKind.Buff, TossFamily = Pass,
                Text = "Close a gap of 0.6 to 3 s: +4% speed for 8 s.", Real = "Hitting your marks lap after lap to catch the car ahead.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA < 0.6 ? "Already on him" : c.GapA > 3 ? "Too far to catch" : null,
                Read = (c, R) =>
                {
                    R.B(60);
                    if (c.Tires > 70) R.A(8, "Fresh tires"); else if (c.Tires < 45) R.A(-12, "Worn tires");
                    if (c.Car.Damage > 20) R.A(-8, "Damaged car");
                    if (Sprint(c)) R.A(6, "Sprint race");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.05, 9); c.Mom(1); },
                OnSuccess = c => c.Pace(c.Car, 1.04, 8),
                OnNeutral = c => c.Pace(c.Car, 1.02, 6),
                OnFail = c => c.Slow(c.Car, 0.2),
            };
            yield return new CardDef
            {
                Id = "pull_alongside", Name = "Pull Alongside", Family = Draft, Rarity = Rarity.Uncommon, Kin = "side_draft", Zone = DamageZone.Side, Toss = TossKind.Charge,
                Text = "Use the run to pull alongside at the end of the straight and clear him into the corner.", Real = "Pulling out of the draft with enough run to get your nose to his door.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 0.9 ? "Get in the draft first" : null,
                Read = (c, R) =>
                {
                    R.B(48);
                    if (c.GapA < 0.35) R.A(12, "Big run"); else if (c.GapA > 0.6) R.A(-8, "Small run");
                    if (c.Seg.Approach) R.A(14, "End of the straight"); else if (c.Seg.Turn) R.A(-16, "In the corner");
                    R.A(Rd(c.Track.DraftBias * 12), c.Track.Type);
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 1); c.Mom(2); },
                OnSuccess = c => { c.Overtake(c.Car, 1); c.Mom(1); },
                OnNeutral = c => c.Pace(c.Car, 1.015, 5),
                OnFail = c => c.Slow(c.Car, 0.4),
                OnCritFail = c => c.Wreck(c.Car, c.Ahead, "pulls out right into his quarter panel"),
            };
            yield return new CardDef
            {
                Id = "lead_draft", Name = "Lead the Draft", Family = Draft, Rarity = Rarity.Uncommon, Kin = "clear_air", Zone = DamageZone.Tail, Toss = TossKind.Focus, TossValue = 0.25,
                Text = "Up front with a line behind you: +2.5% speed for 20 s and cars behind barely get by for 10 s.", Real = "Picking the lane the pack follows, so the push comes to you.",
                Can = c => c.Behind == null || c.GapB > c.Track.DraftRange ? "Needs a car in your draft" : c.Pos > 5 ? "Top 5 only" : null,
                Read = (c, R) =>
                {
                    R.B(58);
                    if (c.Pos == 1) R.A(10, "Leading");
                    R.A(Rd(c.Track.DraftBias * 12), c.Track.Type);
                    if (c.GapB < 0.3) R.A(6, "Pushed from behind");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.03, 24); c.BlockFor(c.Car, 14); c.Mom(1); },
                OnSuccess = c => { c.Pace(c.Car, 1.025, 20); c.BlockFor(c.Car, 10); },
                OnNeutral = c => c.Pace(c.Car, 1.01, 10),
                OnFail = c => { if (c.Behind != null) c.Overtake(c.Behind, 1); },
            };
            yield return Signature("freight_train", "Freight Train", Draft, FreightTrain,
                "Signature. Stance for the rest of the race: Drafting cards +8, and each landed Drafting card gives +1 Momentum.",
                "A driver who lives in the draft and knows every pack's next move.", 82,
                (c, R) => R.A(Rd(c.Track.DraftBias * 10), c.Track.Type));

            // ---------------------------------------------------------------- passing
            yield return new CardDef
            {
                Id = "late_apex", Name = "Late Apex", Family = Pass, Rarity = Rarity.Common, TireCost = 4, Kin = "crossover", Zone = DamageZone.Side, Toss = TossKind.Chain,
                Text = "Square off the corner and beat him off it. Pass the car ahead.", Real = "Turning in late so you can get on the throttle first.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 1 ? "Too far back" : null,
                Read = (c, R) =>
                {
                    R.B(48);
                    if (c.GapA < 0.4) R.A(10, "Right on him"); else if (c.GapA > 0.7) R.A(-10, "Not close yet");
                    if (c.Seg.Turn) R.A(14, "Through the corner"); else if (c.Seg.Approach) R.A(4, "Corner entry"); else R.A(-14, "On the straight");
                    if (c.Tires > 70) R.A(6, "Fresh tires");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 1); c.Mom(2); },
                OnSuccess = c => { c.Overtake(c.Car, 1); c.Mom(1); },
                OnNeutral = c => { },
                OnFail = c => c.Slow(c.Car, 0.5),
            };
            yield return new CardDef
            {
                Id = "go_around", Name = "Go Around Him", Family = Pass, Rarity = Rarity.Common, TireCost = 3, Kin = "high_line", Zone = DamageZone.Side, Toss = TossKind.Setup,
                Text = "Take the long way round the outside. Pass the car ahead.", Real = "Carrying more speed on the outside line than he can on the bottom.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 1 ? "Too far back" : null,
                Read = (c, R) =>
                {
                    R.B(46);
                    if (c.Seg.Turn) R.A(12, "Mid-corner"); else if (c.Seg.Straight) R.A(-10, "No corner to go round");
                    if (c.Ahead != null && c.Tires > c.Ahead.Tires + 8) R.A(10, "Better tires than him");
                    if (c.GapA < 0.4) R.A(6, "Alongside");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 1); c.Pace(c.Car, 1.02, 8); c.Mom(1); },
                OnSuccess = c => c.Overtake(c.Car, 1),
                OnNeutral = c => c.Pace(c.Car, 1.01, 6),
                OnFail = c => c.Slow(c.Car, 0.5),
            };
            yield return new CardDef
            {
                Id = "fake_switch", Name = "Fake and Switch", Family = Pass, Rarity = Rarity.Common, NoHeat = true, Zone = DamageZone.Side, Toss = TossKind.Buff, TossFamily = Pass,
                Text = "Show him one lane, take the other. He loses 0.3 s and your next passing card gets +12.", Real = "A look to the inside that makes the driver ahead protect the wrong lane.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 1.2 ? "Too far back" : null,
                Read = (c, R) =>
                {
                    R.B(60);
                    if (c.GapA < 0.5) R.A(8, "In his mirrors");
                    if (c.Ahead == null) return;
                    if (c.Ahead.Trait == Trait.Veteran) R.A(-10, "He has seen it before");
                    if (c.Ahead.Trait == Trait.Rookie) R.A(8, "Rookie bites");
                },
                OnCritSuccess = c => { c.Slow(c.Ahead, 0.5); c.R.SetBuff(16, Pass, "Fake and Switch"); },
                OnSuccess = c => { c.Slow(c.Ahead, 0.3); c.R.SetBuff(12, Pass, "Fake and Switch"); },
                OnNeutral = c => c.R.SetBuff(5, Pass, "Fake and Switch"),
                OnFail = c => c.Slow(c.Car, 0.2),
            };
            yield return new CardDef
            {
                Id = "rub_racing", Name = "Rubbin' Is Racin'", Family = Pass, Rarity = Rarity.Common, TireCost = 3, Kin = "bump_run", Zone = DamageZone.Side, Toss = TossKind.Cool,
                Text = "Lean on his door. He loses 0.5 s and you gain +2% speed for 6 s. Critical: you clear him.", Real = "Door to door contact that nobody calls dirty.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 0.6 ? "Get alongside first" : null,
                Read = (c, R) =>
                {
                    R.B(52);
                    if (c.GapA < 0.25) R.A(10, "Door to door");
                    if (c.Track.Contact > 1.2) R.A(12, "Short track");
                    if (c.Track.DraftBias > 0.8) R.A(-16, "Too fast here");
                    if (c.Ahead != null && c.Ahead.Trait == Trait.Wall) R.A(-8, "He leans back");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 1); c.Slow(c.Ahead, 0.6); c.Mom(1); },
                OnSuccess = c => { c.Slow(c.Ahead, 0.5); c.Pace(c.Car, 1.02, 6); c.Mom(1); },
                OnNeutral = c => c.Slow(c.Ahead, 0.15),
                OnFail = c => { c.Slow(c.Car, 0.4); c.Dmg(c.Car, 5); },
                OnCritFail = c => c.Wreck(c.Car, c.Ahead, "hooks him in the right rear"),
            };
            yield return new CardDef
            {
                Id = "corner_exit", Name = "Drive Off the Corner", Family = Pass, Rarity = Rarity.Common, Kin = "high_line", Zone = DamageZone.Side, Toss = TossKind.Chain,
                Text = "Better drive off the corner: pass him down the next straight. Never wrecks.", Real = "Getting to the throttle a beat earlier than the car ahead.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 0.9 ? "Too far back" : null,
                Read = (c, R) =>
                {
                    R.B(44);
                    if (c.Seg.Turn) R.A(12, "Corner exit"); else if (c.Seg.Approach) R.A(-8, "Corner entry");
                    if (c.Ahead != null && c.Tires > c.Ahead.Tires + 10) R.A(10, "Better tires than him");
                    if (c.GapA < 0.4) R.A(6, "Right on him");
                    R.A(Rd((c.Car.Stats.Handling - 5) * 1.5), "Handling");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 1); c.Mom(1); },
                OnSuccess = c => c.Overtake(c.Car, 1),
                OnNeutral = c => c.Pace(c.Car, 1.01, 5),
                OnFail = c => c.Slow(c.Car, 0.3),
            };
            yield return new CardDef
            {
                Id = "slide_job", Name = "Slide Job", Family = Pass, Rarity = Rarity.Uncommon, TireCost = 6, Kin = "bump_run", Zone = DamageZone.Nose, Toss = TossKind.Cool,
                Text = "Drive in under him and slide up across his nose. Pass him; he loses 0.6 s.", Real = "The dirt-track move: dive low, slide up in front, close the door.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 1 ? "Too far back" : null,
                Read = (c, R) =>
                {
                    R.B(46);
                    if (c.Seg.Approach) R.A(12, "Corner entry"); else if (c.Seg.Straight) R.A(-12, "Nowhere to slide");
                    if (c.Track.Contact > 1.2) R.A(10, "Short track");
                    if (c.GapA < 0.4) R.A(8, "Right on him");
                    if (c.Tires < 45) R.A(-10, "Worn tires");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 1); c.Slow(c.Ahead, 1); c.Mom(2); },
                OnSuccess = c => { c.Overtake(c.Car, 1); c.Slow(c.Ahead, 0.6); c.Mom(1); },
                OnNeutral = c => { },
                OnFail = c => { c.Slow(c.Car, 0.7); c.Dmg(c.Car, 6); },
                OnCritFail = c => c.Wreck(c.Car, c.Ahead, "slides up into his nose and they both go"),
            };
            yield return new CardDef
            {
                Id = "three_wide", Name = "Three Wide", Family = Pass, Rarity = Rarity.Rare, TireCost = 6, Kin = "dive_bomb", Zone = DamageZone.Side, Toss = TossKind.Draw,
                Text = "Make it three wide and come out ahead of both. Pass 2 cars, or 3 on a critical.", Real = "Splitting two cars that are racing each other.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 0.8 ? "Too far back" : c.Pos <= 2 ? "Needs two cars ahead" : null,
                Read = (c, R) =>
                {
                    R.B(46);
                    var a2 = c.Ahead != null ? c.R.AheadOf(c.Ahead) : null;
                    if (a2 != null && c.R.GapSec(a2, c.Ahead) < 0.4) R.A(12, "They're racing each other"); else R.A(-10, "Spread out ahead");
                    if (c.Seg.Approach || c.Seg.Turn) R.A(8, "Corner"); else R.A(-8, "On the straight");
                    if (c.Tires > 70) R.A(6, "Fresh tires");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 3); c.Mom(2); },
                OnSuccess = c => { c.Overtake(c.Car, 2); c.Mom(1); },
                OnNeutral = c => c.Overtake(c.Car, 1),
                OnFail = c => { c.Slow(c.Car, 0.8); c.Dmg(c.Car, 6); },
                OnCritFail = c => c.Wreck(c.Car, c.Ahead, "runs out of room three wide", true),
            };
            yield return Signature("chrome_horn", "Chrome Horn", Pass, ChromeHorn,
                "Signature. Stance for the rest of the race: Passing cards +6, Heat costs you half as much, and each landed Passing card gives +1 Momentum.",
                "The driver everyone knows will move them, so they leave the door open.", 80,
                (c, R) => { if (c.Track.Contact > 1.2) R.A(6, "Short track"); });

            // ---------------------------------------------------------------- defending
            yield return new CardDef
            {
                Id = "cover_bottom", Name = "Cover the Bottom", Family = Defend, Rarity = Rarity.Common, Kin = "block", Zone = DamageZone.Tail, Toss = TossKind.Chain,
                Text = "Take the inside line into the corner. Cars behind barely get by you for 15 s. Never wrecks.", Real = "Protecting the bottom lane so he has to go the long way.",
                Can = c => c.Behind == null ? "No one behind" : c.GapB > 1.5 ? "No one close behind" : null,
                Read = (c, R) =>
                {
                    R.B(56);
                    if (c.GapB < 0.4) R.A(10, "He's on you"); else if (c.GapB > 0.9) R.A(-8, "Early");
                    if (c.Seg.Approach) R.A(10, "Corner entry"); else if (c.Seg.Straight) R.A(-4, "On the straight");
                },
                OnCritSuccess = c => { c.BlockFor(c.Car, 22); c.Mom(1); },
                OnSuccess = c => c.BlockFor(c.Car, 15),
                OnNeutral = c => c.BlockFor(c.Car, 6),
                OnFail = c => c.Slow(c.Car, 0.3),
            };
            yield return new CardDef
            {
                Id = "kill_run", Name = "Kill His Run", Family = Defend, Rarity = Rarity.Common, Kin = "block", Zone = DamageZone.Tail, Toss = TossKind.Cool,
                Text = "Pull up in front of his nose to take his air. The car behind loses 0.5 s.", Real = "Moving up to take the air off the nose of a car with a run.",
                Can = c => c.Behind == null ? "No one behind" : c.GapB > 1 ? "No one close behind" : null,
                Read = (c, R) =>
                {
                    R.B(56);
                    if (c.GapB < 0.4) R.A(10, "He's got a run");
                    if (!c.Seg.Turn) R.A(8, "On the straight"); else R.A(-6, "Mid-corner");
                    R.A(Rd(c.Track.DraftBias * 6), c.Track.Type);
                },
                OnCritSuccess = c => { c.Slow(c.Behind, 0.8); c.Mom(1); },
                OnSuccess = c => c.Slow(c.Behind, 0.5),
                OnNeutral = c => c.Slow(c.Behind, 0.2),
                OnFail = c => c.Slow(c.Car, 0.3),
                OnCritFail = c => c.Wreck(c.Car, c.Behind, "moves up just as he pulls out"),
            };
            yield return new CardDef
            {
                Id = "hold_lane", Name = "Hold Your Lane", Family = Defend, Rarity = Rarity.Common, Kin = "block", Zone = DamageZone.Side, Toss = TossKind.Focus, TossValue = 0.25,
                Text = "Close racing: run your line and don't give an inch. Cars behind barely get by you for 10 s and +1% speed.", Real = "Staying predictable in a close fight so he has to make the move work.",
                Can = c => c.R.SideBy != null || (c.Behind != null && c.GapB < 0.6) ? null : "Only in close racing",
                Read = (c, R) =>
                {
                    R.B(64);
                    if (c.R.SideBy != null) R.A(6, "Side by side");
                    if (c.Seg.Turn) R.A(4, "You have the line");
                    if (c.Behind != null && c.Tires < c.Behind.Tires - 10) R.A(-8, "His tires are fresher");
                },
                OnCritSuccess = c => { c.BlockFor(c.Car, 14); c.Pace(c.Car, 1.015, 10); c.Mom(1); },
                OnSuccess = c => { c.BlockFor(c.Car, 10); c.Pace(c.Car, 1.01, 10); },
                OnNeutral = c => c.BlockFor(c.Car, 4),
                OnFail = c => c.Slow(c.Car, 0.25),
            };
            yield return new CardDef
            {
                Id = "drive_mirror", Name = "Drive the Mirror", Family = Defend, Rarity = Rarity.Uncommon, Kin = "block", Zone = DamageZone.Tail, Toss = TossKind.Setup,
                Text = "Watch him and cover every look: cars behind barely get by you for 20 s, but -1% speed.", Real = "Racing the car behind instead of the car ahead.",
                Can = c => c.Behind == null ? "No one behind" : c.GapB > 1.2 ? "No one close behind" : null,
                Read = (c, R) =>
                {
                    R.B(56);
                    if (c.GapB < 0.5) R.A(8, "He's on you");
                    if (Left(c) < 5) R.A(8, "Closing laps");
                },
                OnCritSuccess = c => { c.BlockFor(c.Car, 25); c.Mom(1); },
                OnSuccess = c => { c.BlockFor(c.Car, 20); c.Pace(c.Car, 0.99, 20); },
                OnNeutral = c => { c.BlockFor(c.Car, 10); c.Pace(c.Car, 0.99, 10); },
                OnFail = c => { if (c.Behind != null) c.Overtake(c.Behind, 1); },
            };
            yield return new CardDef
            {
                Id = "own_race", Name = "Run Your Own Race", Family = Defend, Rarity = Rarity.Common, Kin = "clear_air", Zone = DamageZone.Tail, Toss = TossKind.Focus, TossValue = 0.25,
                Text = "Ignore the cars around you: +1.5% speed and tire wear -15% for 20 s. Never fails.", Real = "Hitting your marks and letting the race come to you.",
                Read = (c, R) =>
                {
                    R.B(62);
                    if (c.Behind != null && c.GapB < 0.4) R.A(-8, "Pressure behind");
                    if (c.Ahead == null || c.GapA > 1.5) R.A(6, "Clean air");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.02, 24); c.WearFx(c.Car, 0.8, 24); c.Mom(1); },
                OnSuccess = c => { c.Pace(c.Car, 1.015, 20); c.WearFx(c.Car, 0.85, 20); },
                OnNeutral = c => c.Pace(c.Car, 1.005, 10),
            };
            yield return new CardDef
            {
                Id = "manage_gap", Name = "Manage the Gap", Family = Defend, Rarity = Rarity.Common, Kin = "clear_air", Zone = DamageZone.Tail, Toss = TossKind.Charge,
                Text = "Keep the car behind out of reach: +2% speed for 20 s. Needs a car 0.5 to 3 s behind.", Real = "Watching the board and answering every lap he gains.",
                Can = c => c.Behind == null ? "No one behind" : c.GapB < 0.5 ? "He's already on you" : c.GapB > 3 ? "Nobody near" : null,
                Read = (c, R) =>
                {
                    R.B(62);
                    if (c.Tires > 60) R.A(6, "Tires are good");
                    if (c.Pos <= 3) R.A(6, "Running up front");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.03, 22); c.Mom(1); },
                OnSuccess = c => c.Pace(c.Car, 1.02, 20),
                OnNeutral = c => c.Pace(c.Car, 1.01, 10),
                OnFail = c => c.Slow(c.Car, 0.2),
            };
            yield return new CardDef
            {
                Id = "pinch_exit", Name = "Pinch Him on Exit", Family = Defend, Rarity = Rarity.Uncommon, TireCost = 2, Kin = "block", Zone = DamageZone.Tail, Toss = TossKind.Cool,
                Text = "Run him out of room off the corner. The car behind loses 0.8 s and backs off for 10 s.", Real = "Drifting up off the corner so he has to lift.",
                Can = c => c.Behind == null ? "No one behind" : c.GapB > 0.8 ? "No one close behind" : null,
                Read = (c, R) =>
                {
                    R.B(50);
                    if (c.Seg.Turn) R.A(12, "Corner exit"); else R.A(-10, "No corner");
                    if (c.GapB < 0.3) R.A(8, "He's alongside");
                    if (c.Behind != null && c.Behind.Trait == Trait.Wall) R.A(-8, "He won't lift");
                },
                OnCritSuccess = c => { c.Slow(c.Behind, 1.2); c.BlockFor(c.Car, 14); c.Mom(1); },
                OnSuccess = c => { c.Slow(c.Behind, 0.8); c.BlockFor(c.Car, 10); },
                OnNeutral = c => c.Slow(c.Behind, 0.2),
                OnFail = c => { c.Slow(c.Car, 0.4); c.Dmg(c.Car, 4); },
                OnCritFail = c => c.Wreck(c.Car, c.Behind, "pinches him into the wall and gets turned"),
            };
            yield return Signature("iron_wall", "Iron Wall", Defend, IronWall,
                "Signature. Stance for the rest of the race: Defending cards +10, and each landed Defending card gives +1 Momentum.",
                "The driver who is never easy to pass, and everybody knows it.", 82,
                (c, R) => { if (c.Pos <= 5) R.A(6, "Running up front"); });

            // ---------------------------------------------------------------- car
            yield return new CardDef
            {
                Id = "feather", Name = "Feather the Throttle", Family = Car, Rarity = Rarity.Common, Kin = "save_tires", Zone = DamageZone.Side, Toss = TossKind.Cool,
                Text = "Gentle on the gas off the corners: tire wear -40% for 25 s, -0.5% speed.", Real = "Rolling into the throttle so the rear tires don't spin.",
                Read = (c, R) =>
                {
                    R.B(64);
                    if (c.Tires > 70) R.A(10, "Early in the run"); else if (c.Tires < 40) R.A(-16, "Too late");
                    if (c.Behind != null && c.GapB < 0.4) R.A(-10, "Pressure behind");
                },
                OnCritSuccess = c => { c.WearFx(c.Car, 0.5, 30); c.Mom(1); },
                OnSuccess = c => { c.WearFx(c.Car, 0.6, 25); c.Pace(c.Car, 0.995, 25); },
                OnNeutral = c => { c.WearFx(c.Car, 0.8, 15); c.Pace(c.Car, 0.995, 15); },
                OnFail = c => c.Pace(c.Car, 0.98, 8),
            };
            yield return new CardDef
            {
                Id = "pedal_down", Name = "Pedal Down", Family = Car, Rarity = Rarity.Common, TireCost = 5, Kin = "push_limit", Zone = DamageZone.Side, Toss = TossKind.Chain,
                Text = "Flat out: +3% speed for 15 s. Reads better in a sprint race.", Real = "No saving anything: every lap at ten tenths.",
                Read = (c, R) =>
                {
                    R.B(58);
                    if (c.Tires > 70) R.A(8, "Fresh tires"); else if (c.Tires < 45) R.A(-16, "Worn tires");
                    if (Sprint(c)) R.A(10, "Sprint race");
                    if (c.Car.Damage > 20) R.A(-8, "Damaged car");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.04, 16); c.Mom(1); },
                OnSuccess = c => c.Pace(c.Car, 1.03, 15),
                OnNeutral = c => c.Pace(c.Car, 1.015, 8),
                OnFail = c => { c.Slow(c.Car, 0.4); c.Dmg(c.Car, 4); },
            };
            yield return new CardDef
            {
                Id = "quali_trim", Name = "Qualifying Trim", Family = Car, Rarity = Rarity.Rare, TireCost = 10, Kin = "hot_laps", Zone = DamageZone.Side, Toss = TossKind.Draw,
                Text = "Everything taped up and trimmed out: +5% speed for 15 s, draw a card, and in a sprint race you go by a car less than 1 s ahead.", Real = "The car on the edge, the way it ran in qualifying.",
                Read = (c, R) =>
                {
                    R.B(48);
                    if (c.Tires > 75) R.A(12, "Fresh tires"); else if (c.Tires < 45) R.A(-20, "Worn tires");
                    if (Sprint(c)) R.A(14, "Sprint race");
                    if (c.Car.Damage > 15) R.A(-12, "Damaged car");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.06, 16); c.Draw(1); c.Mom(1); if (Sprint(c) && c.Ahead != null && c.GapA < 1) c.Overtake(c.Car, 1); },
                OnSuccess = c => { c.Pace(c.Car, 1.05, 15); c.Draw(1); if (Sprint(c) && c.Ahead != null && c.GapA < 1) c.Overtake(c.Car, 1); },
                OnNeutral = c => c.Pace(c.Car, 1.025, 8),
                OnFail = c => { c.Slow(c.Car, 0.5); c.Dmg(c.Car, 8); },
                OnCritFail = c => c.Wreck(c.Car, null, "gets loose on the edge and backs it in"),
            };
            yield return Signature("long_run_setup", "Long Run Setup", Car, LongRun,
                "Signature. Stance for the rest of the race: tire wear -20%, a missed card costs half the tires, and Car cards +6.",
                "A car built to be fastest at the end of a run, not the start.", 82,
                (c, R) => { if (c.Track.Wear > 1) R.A(6, "Tires wear here"); if (Sprint(c)) R.A(-10, "Sprint race"); });
            yield return new CardDef
            {
                Id = "brake_bias", Name = "Brake Bias Adjust", Family = Car, Rarity = Rarity.Common, Zone = DamageZone.Side, Toss = TossKind.Setup,
                Text = "Dial the brakes forward: your next Passing card +10 and +1% speed for 10 s. Never fails.", Real = "A turn of the bias knob in the cockpit before the braking zone.",
                Read = (c, R) =>
                {
                    R.B(66);
                    if (c.Car.Zones.Nose > 10) R.A(-8, "Nose damage");
                    if (c.Track.Contact > 1.2 || c.Track.IsPath) R.A(6, "Heavy braking here");
                },
                OnCritSuccess = c => { c.R.SetBuff(14, Pass, "Brake Bias"); c.Pace(c.Car, 1.015, 10); c.Mom(1); },
                OnSuccess = c => { c.R.SetBuff(10, Pass, "Brake Bias"); c.Pace(c.Car, 1.01, 10); },
                OnNeutral = c => c.R.SetBuff(5, Pass, "Brake Bias"),
            };
            yield return new CardDef
            {
                Id = "cool_brakes", Name = "Cool the Car Down", Family = Car, Rarity = Rarity.Common, Zone = DamageZone.Side, Toss = TossKind.Cool,
                Text = "Ease off a lap to cool the brakes and engine: fixes 6 damage (10 on a critical), -1% speed for 10 s. Never fails.", Real = "Getting out of the draft and into clean air to bring the temps down.",
                Read = (c, R) =>
                {
                    R.B(64);
                    if (c.Car.Damage > 10) R.A(8, "Car is hurting");
                    if (c.Behind != null && c.GapB < 0.4) R.A(-10, "Pressure behind");
                },
                OnCritSuccess = c => { c.R.Repair(c.Car, 10, DamageZone.Nose); c.Mom(1); },
                OnSuccess = c => { c.R.Repair(c.Car, 6, DamageZone.Nose); c.Pace(c.Car, 0.99, 10); },
                OnNeutral = c => { c.R.Repair(c.Car, 3, DamageZone.Nose); c.Pace(c.Car, 0.99, 10); },
            };
            yield return new CardDef
            {
                Id = "smooth_inputs", Name = "Smooth Inputs", Family = Car, Rarity = Rarity.Uncommon, Kin = "save_tires", Zone = DamageZone.Side, Toss = TossKind.Focus, TossValue = 0.3,
                Text = "Quiet hands and feet: tire wear -30% for 40 s and +25% Focus.", Real = "The smooth driver who is quicker than he looks.",
                Read = (c, R) =>
                {
                    R.B(64);
                    R.A(Rd((c.Car.Stats.Consistency - 5) * 2), "Consistency");
                    if (c.Behind != null && c.GapB < 0.4) R.A(-8, "Pressure behind");
                },
                OnCritSuccess = c => { c.WearFx(c.Car, 0.6, 45); c.R.FocusMeter = Math.Min(1, c.R.FocusMeter + 0.35); c.Mom(1); },
                OnSuccess = c => { c.WearFx(c.Car, 0.7, 40); c.R.FocusMeter = Math.Min(1, c.R.FocusMeter + 0.25); },
                OnNeutral = c => c.WearFx(c.Car, 0.85, 20),
                OnFail = c => c.Pace(c.Car, 0.985, 8),
            };
            yield return new CardDef
            {
                Id = "clean_lap", Name = "Clean Lap", Family = Car, Rarity = Rarity.Common, Zone = DamageZone.Side, Toss = TossKind.Chain,
                Text = "One tidy lap: +2% speed for 12 s, no tire cost. Reads better in a sprint race.", Real = "Hitting every mark on one lap without abusing the tires.",
                Read = (c, R) =>
                {
                    R.B(62);
                    if (c.Car.Damage > 20) R.A(-8, "Damaged car");
                    if (Sprint(c)) R.A(8, "Sprint race");
                    if (c.Behind != null && c.GapB < 0.3) R.A(-6, "Pressure behind");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.025, 14); c.Mom(1); },
                OnSuccess = c => { c.Pace(c.Car, 1.02, 12); c.Mom(1); },
                OnNeutral = c => c.Pace(c.Car, 1.01, 8),
                OnFail = c => c.Slow(c.Car, 0.2),
            };
            yield return new CardDef
            {
                Id = "track_bar", Name = "Track Bar Adjustment", Family = Car, Rarity = Rarity.Uncommon, Zone = DamageZone.Side, Toss = TossKind.Setup,
                Text = "Free the car up from the cockpit: fixes 6 damage and +1.5% speed for 20 s.", Real = "Moving the track bar to fix a tight or loose car on the fly.",
                Read = (c, R) =>
                {
                    R.B(60);
                    if (c.Car.Damage > 10) R.A(6, "Car is off");
                    R.A(Rd((c.R.Loadout.CrewChief - 5) * 1.5), "Crew chief skill");
                },
                OnCritSuccess = c => { c.R.Repair(c.Car, 8, DamageZone.Side); c.Pace(c.Car, 1.02, 24); c.Mom(1); },
                OnSuccess = c => { c.R.Repair(c.Car, 6, DamageZone.Side); c.Pace(c.Car, 1.015, 20); },
                OnNeutral = c => c.R.Repair(c.Car, 3, DamageZone.Side),
                OnFail = c => c.Pace(c.Car, 0.985, 10),
            };

            // ---------------------------------------------------------------- crew
            yield return new CardDef
            {
                Id = "clear_high", Name = "Clear High", Family = Crew, Rarity = Rarity.Common, Zone = DamageZone.Nose, Toss = TossKind.Draw,
                Text = "The spotter calls it: draw a card and your next card gets +6. Never fails.", Real = "\"Clear high, clear high\" from the spotter's stand.",
                Read = (c, R) => { R.B(70); R.A((c.R.Loadout.Spotter - 5) * 2, "Spotter skill"); },
                OnCritSuccess = c => { c.Draw(1); c.Buff(10, "Clear High"); c.Mom(1); },
                OnSuccess = c => { c.Draw(1); c.Buff(6, "Clear High"); },
                OnNeutral = c => c.Draw(1),
            };
            yield return new CardDef
            {
                Id = "chief_plan", Name = "Chief's Plan", Family = Crew, Rarity = Rarity.Common, Zone = DamageZone.Nose, Toss = TossKind.Charge,
                Text = "The crew chief lays out the next run: +1 Momentum and +15% Focus. Never fails.", Real = "A plan on the radio that makes the next 20 laps make sense.",
                Read = (c, R) => { R.B(68); R.A((c.R.Loadout.CrewChief - 5) * 2, "Crew chief skill"); },
                OnCritSuccess = c => { c.Mom(2); c.R.FocusMeter = Math.Min(1, c.R.FocusMeter + 0.25); },
                OnSuccess = c => { c.Mom(1); c.R.FocusMeter = Math.Min(1, c.R.FocusMeter + 0.15); },
                OnNeutral = c => c.R.FocusMeter = Math.Min(1, c.R.FocusMeter + 0.1),
            };
            yield return new CardDef
            {
                Id = "radio_check", Name = "Radio Check", Family = Crew, Rarity = Rarity.Common, Zone = DamageZone.Nose, Toss = TossKind.Cool,
                Text = "The crew talks you down: Heat -2 and draw a card. Never fails.", Real = "\"Breathe. It's a long race.\"",
                Read = (c, R) => { R.B(70); if (c.R.Heat >= 3) R.A(6, "You need it"); },
                OnCritSuccess = c => { c.R.Heat = Math.Max(0, c.R.Heat - 3); c.Draw(1); c.Mom(1); },
                OnSuccess = c => { c.R.Heat = Math.Max(0, c.R.Heat - 2); c.Draw(1); },
                OnNeutral = c => c.R.Heat = Math.Max(0, c.R.Heat - 1),
            };
            yield return new CardDef
            {
                Id = "second_wind", Name = "Second Wind", Family = Crew, Rarity = Rarity.Rare, Zone = DamageZone.Nose, Toss = TossKind.Draw,
                Text = "Everything slows down: full Focus, draw 2 cards and +1 Momentum. Never fails.", Real = "The moment late in a race when the driver locks in.",
                Read = (c, R) =>
                {
                    R.B(64);
                    if (c.Car.Dist / c.Track.Laps >= 0.5) R.A(8, "Second half");
                    if (c.R.FocusMeter < 0.3) R.A(6, "Running on empty");
                },
                OnCritSuccess = c => { c.R.FocusMeter = 1; c.Draw(2); c.Mom(2); },
                OnSuccess = c => { c.R.FocusMeter = 1; c.Draw(2); c.Mom(1); },
                OnNeutral = c => { c.R.FocusMeter = Math.Min(1, c.R.FocusMeter + 0.4); c.Draw(1); },
            };
            {
                var ch = Signature("cool_head", "Cool Head", Crew, CoolHead,
                    "Signature. Stance for the rest of the race: Heat costs 60% less, Crew cards +8, and each landed Crew card gives +1 Momentum. Landing it also clears 2 Heat.",
                    "The driver who never takes the bait.", 84,
                    (c, R) => { if (c.R.Heat >= 2) R.A(6, "Heat's up"); });
                var cs = ch.OnCritSuccess; var s = ch.OnSuccess;
                ch.OnCritSuccess = c => { cs(c); c.R.Heat = Math.Max(0, c.R.Heat - 2); };
                ch.OnSuccess = c => { s(c); c.R.Heat = Math.Max(0, c.R.Heat - 2); };
                yield return ch;
            }

            // ---------------------------------------------------------------- restarts and cautions
            yield return new CardDef
            {
                Id = "outside_restart", Name = "Fire Off the Outside", Family = Restart, Rarity = Rarity.Common, Narrow = true, Kin = "restart_jump", Zone = DamageZone.Nose, Toss = TossKind.Charge,
                Text = "Drive it hard into turn one on the outside. Gain a spot, or 2 on a critical. Restarts only. Never wrecks.", Real = "Using the momentum of the outside lane on a restart.",
                Can = c => c.R.RestartWindow ? null : "Restarts only",
                Read = (c, R) =>
                {
                    R.B(60);
                    if (c.R.RestartBuff != 0) R.A(c.R.RestartBuff, "Chose the right lane");
                    if (c.Pos <= 3) R.A(-6, "Front row");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 2); c.Mom(1); },
                OnSuccess = c => { c.Overtake(c.Car, 1); c.Mom(1); },
                OnNeutral = c => { },
                OnFail = c => c.Slow(c.Car, 0.4),
            };
            yield return new CardDef
            {
                Id = "push_restart", Name = "Push on the Restart", Family = Restart, Rarity = Rarity.Common, Narrow = true, Kin = "restart_jump", Zone = DamageZone.Nose, Toss = TossKind.Setup,
                Text = "Push the car ahead through the restart zone: +5% speed for 6 s. Restarts only.", Real = "Getting to the bumper of the car ahead as the green waves.",
                Can = c => !c.R.RestartWindow ? "Restarts only" : c.Ahead == null ? NoAhead : null,
                Read = (c, R) =>
                {
                    R.B(60);
                    if (c.R.RestartBuff != 0) R.A(c.R.RestartBuff, "Chose the right lane");
                    R.A(Rd(c.Track.DraftBias * 8), c.Track.Type);
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.06, 7); c.Mom(2); },
                OnSuccess = c => { c.Pace(c.Car, 1.05, 6); c.Mom(1); },
                OnNeutral = c => c.Pace(c.Car, 1.02, 4),
                OnFail = c => c.Slow(c.Car, 0.4),
                OnCritFail = c => c.Wreck(c.Car, c.Ahead, "pushes him sideways on the restart"),
            };
            var ra = Signature("restart_ace", "Restart Ace", Restart, RestartAce,
                "Signature. Stance for the rest of the race: Restart and Caution cards +12, and each landed Restart card gives +1 Momentum. Play it any time.",
                "The driver who is worth two spots every time the green flag waves.", 84);
            ra.Narrow = true;
            yield return ra;
            yield return new CardDef
            {
                Id = "warm_tires", Name = "Warm the Tires", Family = Pit, Rarity = Rarity.Common, Narrow = true, Zone = DamageZone.Side, Toss = TossKind.Charge,
                Text = "Weave behind the pace car: your restart cards get +12 at the next restart. Caution only. Never fails.", Real = "Scrubbing heat into the tires under yellow.",
                Can = c => c.R.Phase == RacePhase.Caution ? null : "Caution only",
                Read = (c, R) => R.B(70),
                OnCritSuccess = c => c.R.RestartBuff = Math.Max(c.R.RestartBuff, 16),
                OnSuccess = c => c.R.RestartBuff = Math.Max(c.R.RestartBuff, 12),
                OnNeutral = c => c.R.RestartBuff = Math.Max(c.R.RestartBuff, 6),
            };
            yield return new CardDef
            {
                Id = "two_tires", Name = "Two Tires", Family = Pit, Rarity = Rarity.Uncommon, Narrow = true, Zone = DamageZone.Side, Toss = TossKind.Charge,
                Text = "Right sides only: a quicker stop that beats the cars taking four. Success: gain a spot at the green (2 on a critical). Caution only, before your pit call locks.",
                Real = "Trading left-side tire grip for track position.",
                Can = c => c.R.Phase == RacePhase.Caution && c.R.Caution != null && !c.R.Caution.Done ? null : "Caution only, before your pit call locks",
                Read = (c, R) =>
                {
                    R.B(58);
                    if (c.Tires > 45) R.A(8, "Lefts can go");
                    double left = Left(c);
                    if (c.Car.Burn != 0 && c.Car.Fuel / c.Car.Burn >= left) R.A(6, "Fuel to the end");
                    if (c.Pos > 15) R.A(-8, "Deep in the field");
                },
                OnCritSuccess = c => { c.R.Caution.Mine = PitService.Two; c.R.StartGain = Math.Max(c.R.StartGain, 2); c.R.RestartBuff = Math.Max(c.R.RestartBuff, 10); },
                OnSuccess = c => { c.R.Caution.Mine = PitService.Two; c.R.StartGain = Math.Max(c.R.StartGain, 1); },
                OnNeutral = c => c.R.Caution.Mine = PitService.Two,
                OnFail = c => { c.R.Caution.Mine = PitService.Two; c.R.StartGain = -1; },
            };
            yield return new CardDef
            {
                Id = "crew_huddle", Name = "Crew Huddle", Family = Pit, Rarity = Rarity.Common, Narrow = true, Zone = DamageZone.Side, Toss = TossKind.Charge,
                Text = "The crew gets the tape and the hammer ready: fixes 8 damage and your stop is 1 s faster if you pit. Caution only. Never fails.", Real = "The over-the-wall crew planning a repair before the car arrives.",
                Can = c => c.R.Phase == RacePhase.Caution ? null : "Caution only",
                Read = (c, R) => { R.B(64); R.A((c.R.Loadout.CrewChief - 5) * 2, "Crew chief skill"); if (c.Car.Damage > 10) R.A(6, "Car is hurting"); },
                OnCritSuccess = c => { c.R.Repair(c.Car, 12, DamageZone.Side); c.R.PitBonus = Math.Max(c.R.PitBonus, 1.5); },
                OnSuccess = c => { c.R.Repair(c.Car, 8, DamageZone.Side); c.R.PitBonus = Math.Max(c.R.PitBonus, 1); },
                OnNeutral = c => c.R.Repair(c.Car, 4, DamageZone.Side),
            };

            // ---------------------------------------------------------------- high risk
            yield return new CardDef
            {
                Id = "last_lap_lunge", Name = "Last Lap Lunge", Family = Risk, Rarity = Rarity.Rare, Narrow = true, TireCost = 6, Kin = "send_it", Zone = DamageZone.Side, Toss = TossKind.Draw,
                Text = "Everything you have left. Pass 2 cars, or 3 on a critical. The last 2 laps only.", Real = "The move you only make when there is no next lap.",
                Can = c => Left(c) > 2 ? "The last 2 laps only" : c.Ahead == null ? NoAhead : c.GapA > 1.2 ? "Too far back" : null,
                Read = (c, R) =>
                {
                    R.B(50);
                    if (Left(c) <= 1) R.A(8, "White flag");
                    if (c.GapA < 0.4) R.A(8, "Right on him");
                    if (c.Seg.Approach) R.A(8, "Corner entry");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 3); c.Mom(2); },
                OnSuccess = c => { c.Overtake(c.Car, 2); c.Mom(1); },
                OnNeutral = c => c.Overtake(c.Car, 1),
                OnFail = c => { c.Slow(c.Car, 0.8); c.Dmg(c.Car, 8); },
                OnCritFail = c => c.Wreck(c.Car, c.Ahead, "lunges and it all goes wrong on the last lap"),
            };
            yield return Signature("all_in", "All In", Risk, AllIn,
                "Signature. Stance for the rest of the race: High risk cards +12 and each one that lands gives +1 Momentum, but every other card -3.",
                "The driver who would rather wreck than run fifth.", 78);
            yield return new CardDef
            {
                Id = "banzai", Name = "Banzai Lap", Family = Risk, Rarity = Rarity.Uncommon, TireCost = 12, Kin = "push_limit", Zone = DamageZone.Side, Toss = TossKind.Cool,
                Text = "One lap over the limit: +7% speed for 8 s. Reads better in a sprint race.", Real = "Driving in deeper than the car wants to go, every corner of one lap.",
                Read = (c, R) =>
                {
                    R.B(46);
                    if (c.Tires > 70) R.A(10, "Fresh tires"); else if (c.Tires < 45) R.A(-18, "Worn tires");
                    if (Sprint(c)) R.A(10, "Sprint race");
                    if (c.Car.Damage > 20) R.A(-10, "Damaged car");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.08, 9); c.Mom(2); },
                OnSuccess = c => { c.Pace(c.Car, 1.07, 8); c.Mom(1); },
                OnNeutral = c => c.Pace(c.Car, 1.03, 5),
                OnFail = c => { c.Slow(c.Car, 0.6); c.Dmg(c.Car, 8); },
                OnCritFail = c => c.Wreck(c.Car, null, "overdrives the corner and hits the wall"),
            };
            yield return new CardDef
            {
                Id = "wild_line", Name = "Wild Line", Family = Risk, Rarity = Rarity.Common, TireCost = 8, Zone = DamageZone.Side, Toss = TossKind.Chain,
                Text = "A line nobody else is running. Pass the car ahead, or 2 on a critical.", Real = "Trying the lane that is either brilliant or a disaster.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 1.2 ? "Too far back" : null,
                Read = (c, R) =>
                {
                    R.B(46);
                    if (c.GapA < 0.5) R.A(8, "Close");
                    if (c.Seg.Turn) R.A(8, "Mid-corner");
                    if (c.Tires > 70) R.A(6, "Fresh tires");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 2); c.Mom(2); },
                OnSuccess = c => { c.Overtake(c.Car, 1); c.Mom(1); },
                OnNeutral = c => { },
                OnFail = c => { c.Slow(c.Car, 0.8); c.Dmg(c.Car, 5); },
                OnCritFail = c => c.Wreck(c.Car, null, "finds out why nobody runs that line"),
            };
            yield return new CardDef
            {
                Id = "apron_dive", Name = "Use the Apron", Family = Risk, Rarity = Rarity.Uncommon, TireCost = 8, Kin = "dive_bomb", Zone = DamageZone.Side, Toss = TossKind.Buff, TossFamily = Pass,
                Text = "Drop all four tires below the line and pass him. Critical: 2 cars.", Real = "Using every inch of the track, and some that isn't.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 1 ? "Too far back" : null,
                Read = (c, R) =>
                {
                    R.B(48);
                    if (c.Seg.Approach) R.A(12, "Corner entry"); else if (c.Seg.Straight) R.A(-10, "Too early");
                    if (c.GapA < 0.4) R.A(8, "Right on him");
                    if (c.Track.IsPath) R.A(-10, "No apron here");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 2); c.Mom(2); },
                OnSuccess = c => { c.Overtake(c.Car, 1); c.Mom(1); },
                OnNeutral = c => { },
                OnFail = c => { c.Slow(c.Car, 0.9); c.Dmg(c.Car, 6); },
                OnCritFail = c => c.Wreck(c.Car, c.Ahead, "loses it on the apron and slides up into him"),
            };
        }
    }
}
