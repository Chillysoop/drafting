using System;
using System.Collections.Generic;
using static GreenFlag.Sim.CardFamily;

namespace GreenFlag.Sim
{
    /// <summary>
    /// Board Q169: 13 more kart cards (26 with the slice's 13), three of them signature cards. Like the slice's kart cards they chain
    /// card to card (Next). Each one turns into a stock card when the career moves up (CardBook.KartToStock).
    /// </summary>
    public static class KartPoolCards
    {
        const string NoAhead = "No car ahead";

        public static readonly StanceDef TrainBoss = new StanceDef { Name = "Train Boss", Fams = new[] { Draft }, Bonus = 8, TowOnDraft = true };
        public static readonly StanceDef SmoothOperator = new StanceDef { Name = "Smooth Operator", Fams = new[] { Car }, Bonus = 8, TireMul = 0.5, Wear = 0.8, MomOn = new[] { Car } };

        public static IEnumerable<CardDef> All()
        {
            yield return new CardDef
            {
                Id = "k_pair", Name = "Pair Up", Family = Draft, Rarity = Rarity.Common, Kart = true, Toss = TossKind.Chain,
                Next = new[] { "k_pullout", "k_latebrake", "k_cutback" },
                Text = "Nose to tail with the kart ahead: you both get +3% speed for 10 s and you take a Tow pip.", Real = "Two karts working together to break away from the pack.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 0.8 ? "Get closer first" : null,
                Read = (c, R) =>
                {
                    R.B(58);
                    if (c.GapA < 0.3) R.A(10, "On his bumper");
                    if (c.Seg.Straight) R.A(8, "On the straight"); else if (c.Seg.Turn) R.A(-10, "Mid-corner");
                    if (c.Ahead != null && c.Ahead.Trait == Trait.Rookie) R.A(-6, "He won't work with you");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.035, 12); c.Pace(c.Ahead, 1.03, 10); c.R.AddTow(2); c.Mom(1); },
                OnSuccess = c => { c.Pace(c.Car, 1.03, 10); c.Pace(c.Ahead, 1.03, 10); c.R.AddTow(1); },
                OnNeutral = c => c.Pace(c.Car, 1.01, 6),
                OnFail = c => c.Slow(c.Car, 0.3),
            };
            yield return new CardDef
            {
                Id = "k_cutback", Name = "Cutback", Family = Pass, Rarity = Rarity.Common, Kart = true, TireCost = 3, Toss = TossKind.Chain,
                Next = new[] { "k_cover", "k_tow", "k_squeeze" },
                Text = "Run in deep behind him and cut back under on the exit. Pass the kart ahead.", Real = "Giving up the entry to win the exit.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 0.9 ? "Too far back" : null,
                Read = (c, R) =>
                {
                    R.B(50);
                    if (c.Seg.Turn) R.A(12, "Corner exit"); else if (c.Seg.Straight) R.A(-12, "No corner to cut back");
                    if (c.Seg.Kind == TurnKind.Hairpin) R.A(6, "Tight hairpin");
                    if (c.GapA < 0.4) R.A(6, "Right on him");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 1); c.Mom(2); },
                OnSuccess = c => { c.Overtake(c.Car, 1); c.Mom(1); },
                OnNeutral = c => { },
                OnFail = c => c.Slow(c.Car, 0.5),
            };
            yield return new CardDef
            {
                Id = "k_dummy", Name = "Dummy Move", Family = Pass, Rarity = Rarity.Uncommon, Kart = true, NoHeat = true, Toss = TossKind.Buff, TossFamily = Pass,
                Next = new[] { "k_outside", "k_switch", "k_cutback" },
                Text = "Two looks down the inside. He covers for 6 s and loses 0.4 s.", Real = "A double feint that leaves the kart ahead sitting on the inside.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 1 ? "Too far back" : null,
                Read = (c, R) =>
                {
                    R.B(54);
                    if (c.Seg.Approach) R.A(10, "Braking zone");
                    if (c.GapA < 0.4) R.A(6, "In his mirrors");
                    if (c.Ahead != null && c.Ahead.Trait == Trait.Veteran) R.A(-12, "He has seen it before");
                },
                OnCritSuccess = c => { c.Ahead.CoverUntil = c.R.T + 7; c.Slow(c.Ahead, 0.6); },
                OnSuccess = c => { c.Ahead.CoverUntil = c.R.T + 6; c.Slow(c.Ahead, 0.4); },
                OnNeutral = c => c.Ahead.CoverUntil = c.R.T + 3,
                OnFail = c => c.Slow(c.Car, 0.3),
            };
            yield return new CardDef
            {
                Id = "k_squeeze", Name = "Squeeze Him", Family = Defend, Rarity = Rarity.Common, Kart = true, Toss = TossKind.Cool,
                Next = new[] { "k_smooth", "k_tow", "k_kerb" },
                Text = "Leave him half a kart width. Karts behind barely get by you for 12 s and he loses 0.3 s.", Real = "Running the attacker toward the grass on the exit.",
                Can = c => c.Behind == null ? "No one behind" : c.GapB > 0.8 ? "No one close behind" : null,
                Read = (c, R) =>
                {
                    R.B(56);
                    if (c.GapB < 0.3) R.A(10, "Alongside");
                    if (c.Seg.Turn) R.A(6, "Corner exit");
                },
                OnCritSuccess = c => { c.BlockFor(c.Car, 16); c.Slow(c.Behind, 0.5); c.Mom(1); },
                OnSuccess = c => { c.BlockFor(c.Car, 12); c.Slow(c.Behind, 0.3); },
                OnNeutral = c => c.BlockFor(c.Car, 5),
                OnFail = c => { c.Slow(c.Car, 0.3); c.R.AddFairing(1); },
            };
            yield return new CardDef
            {
                Id = "k_door_shut", Name = "Close the Door", Family = Defend, Rarity = Rarity.Common, Kart = true, Toss = TossKind.Chain,
                Next = new[] { "k_smooth", "k_cutback" },
                Text = "Pick your line early into the braking zone. Karts behind barely get by you for 15 s. Never wrecks.", Real = "Defending before the move starts instead of after.",
                Can = c => c.Behind == null ? "No one behind" : c.GapB > 1.2 ? "No one close behind" : null,
                Read = (c, R) =>
                {
                    R.B(56);
                    if (c.Seg.Approach) R.A(10, "Braking zone");
                    if (c.GapB < 0.4) R.A(6, "He's on you"); else if (c.GapB > 0.9) R.A(-6, "Early");
                },
                OnCritSuccess = c => { c.BlockFor(c.Car, 20); c.Mom(1); },
                OnSuccess = c => c.BlockFor(c.Car, 15),
                OnNeutral = c => c.BlockFor(c.Car, 5),
                OnFail = c => c.Slow(c.Car, 0.3),
            };
            yield return new CardDef
            {
                Id = "k_tires_in", Name = "Bring the Tires In", Family = Car, Rarity = Rarity.Common, Kart = true, Kin = "save_tires", Toss = TossKind.Cool,
                Next = new[] { "k_limit", "k_tow", "k_kerb" },
                Text = "Easy for a lap so the tires come in: tire wear -40% for 20 s and +1% speed.", Real = "Not sliding the kart while the tires build heat.",
                Read = (c, R) =>
                {
                    R.B(62);
                    if (c.Tires > 70) R.A(8, "Early in the run");
                    if (c.Behind != null && c.GapB < 0.35) R.A(-10, "Pressure behind");
                },
                OnCritSuccess = c => { c.WearFx(c.Car, 0.5, 24); c.Pace(c.Car, 1.015, 20); c.Mom(1); },
                OnSuccess = c => { c.WearFx(c.Car, 0.6, 20); c.Pace(c.Car, 1.01, 20); },
                OnNeutral = c => c.WearFx(c.Car, 0.8, 10),
                OnFail = c => c.Pace(c.Car, 0.985, 6),
            };
            yield return new CardDef
            {
                Id = "k_kerb", Name = "Use the Kerb", Family = Car, Rarity = Rarity.Common, Kart = true, TireCost = 4, Kin = "push_limit", Toss = TossKind.Setup,
                Next = new[] { "k_owninside", "k_outside", "k_cutback" },
                Text = "Clip the kerbs to straighten the corner: +3.5% speed for 8 s.", Real = "Riding the rumble strips for a straighter line.",
                Read = (c, R) =>
                {
                    R.B(56);
                    if (c.Seg.Turn) R.A(10, "In the corner"); else if (c.Seg.Straight) R.A(-10, "No kerb here");
                    if (c.Seg.Kind == TurnKind.Esses) R.A(8, "Straight-line the esses");
                    if (c.Car.Damage > 20) R.A(-8, "Bent kart");
                },
                OnCritSuccess = c => { c.Pace(c.Car, 1.045, 9); c.Mom(1); },
                OnSuccess = c => c.Pace(c.Car, 1.035, 8),
                OnNeutral = c => c.Pace(c.Car, 1.015, 5),
                OnFail = c => { c.Slow(c.Car, 0.4); c.Dmg(c.Car, 4); },
                OnCritFail = c => c.Wreck(c.Car, null, "launches off the kerb and flips"),
            };
            yield return new CardDef
            {
                Id = "k_wrench", Name = "Dad's Wrench", Family = Crew, Rarity = Rarity.Uncommon, Kart = true, Toss = TossKind.Draw,
                Next = new[] { "k_tow", "k_board", "k_show" },
                Text = "The family crew fixes it at the fence: fixes 8 damage, pulls your fairing back one push, draw a card. Never fails.", Real = "A wrench and a zip tie at the end of pit lane.",
                Read = (c, R) => { R.B(68); if (c.Car.Damage > 10 || c.R.Fairing > 0) R.A(6, "Kart needs it"); },
                OnCritSuccess = c => { c.R.Repair(c.Car, 12, DamageZone.Nose); if (c.R.Fairing > 0 && !c.R.FairingOut) c.R.Fairing--; c.Draw(1); c.Mom(1); },
                OnSuccess = c => { c.R.Repair(c.Car, 8, DamageZone.Nose); if (c.R.Fairing > 0 && !c.R.FairingOut) c.R.Fairing--; c.Draw(1); },
                OnNeutral = c => c.R.Repair(c.Car, 4, DamageZone.Nose),
            };
            yield return new CardDef
            {
                Id = "k_breath", Name = "Deep Breath", Family = Crew, Rarity = Rarity.Common, Kart = true, Toss = TossKind.Focus, TossValue = 0.3,
                Next = new[] { "k_show", "k_cover", "k_latebrake", "k_dummy" },
                Text = "Reset under the helmet: +25% Focus and your next card gets +10. Never fails.", Real = "One slow breath down the back straight.",
                Read = (c, R) => { R.B(70); if (c.R.Heat >= 2) R.A(6, "Heat's up"); },
                OnCritSuccess = c => { c.R.FocusMeter = Math.Min(1, c.R.FocusMeter + 0.35); c.Buff(14, "Deep Breath"); c.Mom(1); },
                OnSuccess = c => { c.R.FocusMeter = Math.Min(1, c.R.FocusMeter + 0.25); c.Buff(10, "Deep Breath"); },
                OnNeutral = c => c.R.FocusMeter = Math.Min(1, c.R.FocusMeter + 0.1),
            };
            yield return new CardDef
            {
                Id = "k_kamikaze", Name = "Kamikaze Dive", Family = Risk, Rarity = Rarity.Uncommon, Kart = true, TireCost = 8, Kin = "dive_bomb", Toss = TossKind.Cool,
                Next = new[] { "k_cover", "k_door_shut" },
                Text = "From way back, all four wheels locked. Pass 1, or 2 on a critical.", Real = "The dive from three kart lengths back that only works once a season.",
                Can = c => c.Ahead == null ? NoAhead : c.GapA > 1.6 ? "Too far back even for this" : null,
                Read = (c, R) =>
                {
                    R.B(42);
                    if (c.Seg.Approach && c.Seg.Kind == TurnKind.Hairpin) R.A(14, "Hairpin braking zone"); else if (c.Seg.Approach) R.A(6, "Braking zone"); else R.A(-12, "Nowhere to brake");
                    if (c.R.Covering(c.Ahead)) R.A(-12, "He covered the inside");
                    if (c.Tires < 45) R.A(-10, "Worn tires");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 2); c.Mom(2); },
                OnSuccess = c => { c.Overtake(c.Car, 1); c.Mom(1); },
                OnNeutral = c => { },
                OnFail = c => { c.Slow(c.Car, 0.8); c.Dmg(c.Car, 6); c.R.AddFairing(1); },
                OnCritFail = c => c.Wreck(c.Car, c.Ahead, "locks up and collects him"),
            };
            {
                var tb = PoolCards.Signature("k_train_boss", "Train Boss", Draft, TrainBoss,
                    "Signature. Stance for the rest of the race: Drafting cards +8, and each landed Drafting card gives an extra Tow pip.",
                    "The kid every train forms behind.", 82, (c, R) => { if (c.R.KartTrain(c.Car) > 1) R.A(6, "In a train"); }, true);
                tb.Next = new[] { "k_tow", "k_pair", "k_pullout" };
                yield return tb;
            }
            {
                var so = PoolCards.Signature("k_smooth_op", "Smooth Operator", Car, SmoothOperator,
                    "Signature. Stance for the rest of the race: tire wear -20%, a missed card costs half the tires, Car cards +8, and each landed Car card gives +1 Momentum.",
                    "The driver whose tires look new at the end of the final.", 82, null, true);
                so.Next = new[] { "k_smooth", "k_tires_in", "k_outside" };
                yield return so;
            }
            yield return new CardDef
            {
                Id = "k_last_corner", Name = "Last Corner Lunge", Family = Risk, Rarity = Rarity.Rare, Narrow = true, Kart = true, TireCost = 5, Kin = "send_it", Toss = TossKind.Draw,
                Next = new[] { "k_cover", "k_door_shut" },
                Text = "The final lap only: lunge down the inside. Pass 1, or 2 on a critical, and it spends no Tow.", Real = "The move every kart race is decided by.",
                Can = c => c.Track.Laps - c.Car.Dist > 1 ? "The last lap only" : c.Ahead == null ? NoAhead : c.GapA > 1.2 ? "Too far back" : null,
                Read = (c, R) =>
                {
                    R.B(54);
                    if (c.Seg.Approach) R.A(12, "Braking zone");
                    if (c.GapA < 0.4) R.A(8, "Right on him");
                    R.A(4 * c.R.Tow, $"Tow ×{c.R.Tow}");
                },
                OnCritSuccess = c => { c.Overtake(c.Car, 2); c.Mom(2); },
                OnSuccess = c => { c.Overtake(c.Car, 1); c.Mom(1); },
                OnNeutral = c => { },
                OnFail = c => { c.Slow(c.Car, 0.6); c.Dmg(c.Car, 5); },
                OnCritFail = c => c.Wreck(c.Car, c.Ahead, "lunges and both karts end up in the grass"),
            };
        }
    }
}
