using System;
using System.Linq;
using GreenFlag.Sim;

namespace GreenFlag.View
{
    /// <summary>
    /// Plays the career screens through their buttons only, like a player who knows what they want: starts a career, buys the
    /// cheapest upgrade while it keeps a cushion of cash, buys the dealer's part when it can spare $7,000, auto-builds the race
    /// deck for each track, goes racing, then takes the best card on offer (rarest, then best for the next track) and the
    /// first part. Tests and the harness use it to prove race, rewards, shop and the next race loop (roadmap step 34).
    /// Step 37: it signs the sponsor paying most per race (a renewal first), qualifies with QualiBot at QualiSkill (null =
    /// skip qualifying), and at the season end signs the best step-up offer, else a better team, else stays.
    /// Step 39: in Crew HQ it picks every perk that opens (the first option), and answers a rival's offer: it talks when
    /// that's at least even money, then matches when it can keep three races of the new wage in the bank, else lets them go.
    /// Step 43: it answers every rival's message, with the reply most likely to land among those that cool the Grudge (any
    /// reply when none does).
    /// </summary>
    public sealed class MenuBot
    {
        /// <summary>Money it keeps in the bank after a purchase.</summary>
        public int Reserve = 3000;
        public int Presses, Bought, PartsBought, Rerolls, Skips, QualiRuns, Contracts, Checks, Negotiations, Points, Perks, Matched, Talked, LetGo, Replies;
        /// <summary>Leave rivals' messages unanswered.</summary>
        public bool SkipRivals;
        /// <summary>Board Q181: book a test day before each race once everything is at 10 and it keeps Reserve (on by default).</summary>
        public bool TestDays = true;
        /// <summary>Skip every off-track event instead of answering (tests that only care about racing).</summary>
        public bool SkipEvents;
        /// <summary>How well it qualifies: poor, avg, good, great; null skips qualifying.</summary>
        public string QualiSkill = "avg";
        public uint QualiSeed = 1;
        /// <summary>False stops it on the season-end screen instead of signing an offer (for screenshots of that screen).</summary>
        public bool SignContracts = true;
        /// <summary>Fast weekends (board Q173): run its own qualifying (QualiSkill) instead of the simmed lap Go racing takes.</summary>
        public bool FastQuali;
        int builtFor = -1;

        /// <summary>Presses one button. Returns false when it has nothing to press (a race is waiting to be run).</summary>
        public bool Step(CareerMenu m)
        {
            if (m.RaceWanted != null) return false;
            if (m.Screen == CareerScreen.QualiRun)
            {
                // the run, at 60 frames a second, through the same tick the engine calls
                var qb = new QualiBot(QualiSkill ?? "avg", QualiSeed + (uint)(m.Career.Season * 100 + m.Career.RaceIdx));
                for (int i = 0; i < 200000 && m.QualiTick(1 / 60.0, qb.Held(m.Quali)); i++) { }
                QualiRuns++; Presses++;
                return true;
            }
            var p = m.Page();
            string id = Choose(m, p);
            if (id == null) return false;
            if (!m.Press(id)) throw new InvalidOperationException($"MenuBot pressed {id} on the {m.Screen} screen and nothing happened");
            Presses++;
            if (id.StartsWith("buy:", StringComparison.Ordinal)) Bought++;
            if (id == "part.buy") PartsBought++;
            if (id == "reward.skip") Skips++;
            if (id.StartsWith("offer:", StringComparison.Ordinal)) Contracts++;
            if (id.StartsWith("ev.opt:", StringComparison.Ordinal)) Checks++;
            if (id.StartsWith("neg:", StringComparison.Ordinal)) Negotiations++;
            if (id.StartsWith("drv.up:", StringComparison.Ordinal)) Points++;
            if (id.StartsWith("crew.perk:", StringComparison.Ordinal) && m.Toast != null && !m.Toast.StartsWith("Press", StringComparison.Ordinal)) Perks++;
            if (id == "crew.match") Matched++;
            if (id == "crew.talk") Talked++;
            if (id == "crew.let" && m.Career.Poach != null && m.Career.Poach.Done) LetGo++;
            if (id.StartsWith("rv.reply:", StringComparison.Ordinal)) Replies++;
            return true;
        }

        string Choose(CareerMenu m, MenuPage p)
        {
            var c = m.Career;
            switch (m.Screen)
            {
                case CareerScreen.Title: return "title.start";
                case CareerScreen.Over: return null;
                case CareerScreen.Quali: return QualiSkill == null ? "quali.skip" : "quali.start";
                case CareerScreen.QualiDone: return "quali.race";
                case CareerScreen.Season:
                {
                    if (!SignContracts) return null;
                    var o = c.Offers;
                    int i = o.FindIndex(x => x.Kind == OfferKind.Promote);
                    if (i < 0) i = o.FindIndex(x => x.Kind == OfferKind.Move);
                    i = Math.Max(0, i);
                    // negotiate when better terms are at least as likely as worse ones
                    if (o[i].Neg == null) { var b = c.NegBuild(o[i]); if (b.Pass >= b.Odds[(int)CheckTier.Fail] + b.Odds[(int)CheckTier.Fumble]) return "neg:" + i; }
                    return "offer:" + i;
                }
                case CareerScreen.Event:
                {
                    var ev = c.Event;
                    if (ev.Cur != null) return "ev.next";
                    if (SkipEvents) return "ev.walk";
                    // the answer most likely to pass (ties: the first)
                    var r = c.EventRound();
                    var best = r.Opts.Where(x => !x.Auto).Select(x => (x.Id, pass: c.CheckFor(x).Pass)).OrderByDescending(x => x.pass).FirstOrDefault();
                    return "ev.opt:" + (best.Id ?? r.Opts[0].Id);
                }
                case CareerScreen.Driver:
                {
                    var d = c.Driver;
                    if (d.Pts == 0) return "drv.back";
                    // Savvy for contracts, then Grit for race day, then Composure
                    foreach (var a in new[] { DAttr.Savvy, DAttr.Grit, DAttr.Composure, DAttr.Wits, DAttr.Presence, DAttr.Rapport })
                        if (d.Score(a) < (a == DAttr.Savvy || a == DAttr.Grit ? 16 : DriverRules.AttrMax)) return "drv.up:" + a;
                    return "drv.back";
                }
                case CareerScreen.Crew:
                {
                    var o = c.Poach;
                    if (o != null && !o.Done)
                    {
                        if (o.Talk == null && c.TalkBuild().Pass >= 0.5) return "crew.talk";
                        return c.Money >= Reserve + 3 * o.MatchAt ? "crew.match" : "crew.let";
                    }
                    var perk = p.Pressables().FirstOrDefault(i => i.Id.StartsWith("crew.perk:", StringComparison.Ordinal) && i.Id.EndsWith(":1", StringComparison.Ordinal));
                    return perk?.Id ?? "crew.back";
                }
                case CareerScreen.Rivals:
                {
                    var msg = c.Inbox.LastOrDefault(x => x.Reply == null);
                    if (SkipRivals || msg == null) return "rv.back";
                    var opts = RivalBook.RepliesFor(msg.Kind).Select(o => (o, pass: c.ReplyCheck(msg, o).Pass)).ToList();
                    var cool = opts.Where(x => x.o.GWin < 0).ToList();
                    var best = (cool.Count > 0 ? cool : opts).OrderByDescending(x => x.pass).First();
                    return $"rv.reply:{msg.Id}:{best.o.Id}";
                }
                case CareerScreen.DeckBuilder:
                    if (builtFor != Key(c)) { builtFor = Key(c); return "deck.auto"; }
                    return "deck.done";
                case CareerScreen.Garage:
                {
                    if (c.Event != null && !c.Event.Done) return "ev.open";
                    if (c.Driver.Pts > 0) return "drv";
                    if ((c.Poach != null && !c.Poach.Done) || c.PerksWaiting > 0) return "crew";
                    if (!SkipRivals && c.Unanswered > 0) return "rivals";
                    if (c.Sponsor == null && c.SponsorOffers != null && c.SponsorOffers.Count > 0)
                        return "sponsor:" + c.SponsorOffers.OrderByDescending(d => d.Renew).ThenByDescending(d => d.Per).ThenBy(d => d.Id, StringComparer.Ordinal).First().Id;
                    var buy = p.Pressables().Where(i => i.Id.StartsWith("buy:", StringComparison.Ordinal))
                        .Select(i => (i.Id, cost: c.StatCost(i.Id.Substring(4)))).Where(x => c.Money - x.cost >= Reserve).OrderBy(x => x.cost).ThenBy(x => x.Id, StringComparer.Ordinal).FirstOrDefault();
                    if (buy.Id != null) return buy.Id;
                    if (p.CanPress("part.buy") && c.Money - CareerRules.PartPrice >= Reserve) return "part.buy";
                    if (TestDays && p.CanPress("test.day") && c.Money - c.TestDayPrice >= Reserve) return "test.day";
                    if (c.Fast) return "weekend";   // board Q173: done shopping, back to the one-screen weekend
                    if (builtFor != Key(c)) return "deck";
                    return p.CanPress("go") ? "go" : "deck";
                }
                // board Q173: the fast weekend. Answers what waits like the garage does, opens the garage only to shop,
                // then one Go racing (the crew's deck, an average lap or QualiSkill's own run).
                case CareerScreen.Weekend:
                {
                    if (c.Event != null && !c.Event.Done) return "ev.open";
                    if (c.Driver.Pts > 0) return "drv";
                    if ((c.Poach != null && !c.Poach.Done) || c.PerksWaiting > 0) return "crew";
                    if (!SkipRivals && c.Unanswered > 0) return "rivals";
                    bool shop = CareerRules.Shop.Any(st => c.CantBuyStat(st.Id) == null && c.Money - c.StatCost(st.Id) >= Reserve)
                                || (c.ShopPart != null && c.Money >= CareerRules.PartPrice && c.Money - CareerRules.PartPrice >= Reserve);
                    if (TestDays && p.CanPress("test.day") && c.Money - c.TestDayPrice >= Reserve) return "test.day";
                    if (shop) return "garage";
                    if (FastQuali && QualiSkill != null && p.CanPress("fast.quali")) return "fast.quali";
                    return "fast.go";
                }
                case CareerScreen.Reward:
                {
                    var R = c.Reward;
                    if (R.Res.Penalty == "dead") return "reward.go"; // Permadeath: no rewards, the run is over
                    if (R.Picked == null)
                    {
                        if (R.Cards.Count == 0) return "reward.skip";
                        var t = c.NextTrack;
                        var best = R.Cards.OrderByDescending(id => CardBook.Get(id).Narrow ? 0 : (int)CardBook.Get(id).Rarity).ThenByDescending(id => DeckRules.Score(c, id, t)).ThenBy(id => id, StringComparer.Ordinal).First();
                        return "reward.card:" + best;
                    }
                    if (R.Parts != null && R.PartPicked == null) return "reward.part:" + R.Parts[0];
                    return "reward.go";
                }
            }
            return null;
        }

        static int Key(Career c) => c.Season * 1000 + c.RaceIdx;

        /// <summary>Runs a career for n races through the menus, playing each race with play (the mouse bot by default).</summary>
        public static CareerMenu Run(CareerMenu m, int races, Func<RaceSetup, Race> play = null, MenuBot bot = null, int maxPresses = 100000)
        {
            bot = bot ?? new MenuBot();
            play = play ?? (s => MousePlayer.Play(new Race(s)).desk.Race);
            int done = 0;
            for (int i = 0; i < maxPresses && done < races; i++)
            {
                if (m.RaceWanted != null)
                {
                    var race = play(m.TakeRace());
                    m.RaceFinished(race);
                    done++;
                    continue;
                }
                if (!bot.Step(m)) break;
            }
            // leave the last reward screen (and a season's contract offers) so the loop ends back in the garage
            for (int i = 0; i < 20 && (m.Screen == CareerScreen.Reward || m.Screen == CareerScreen.Season) && bot.Step(m); i++) { }
            return m;
        }

        /// <summary>
        /// Run, but after every press and every race the game is closed and opened again: the menu flushes its save (as the
        /// engine does when the game quits) and a fresh menu loads the slot back (step 35). Presses on the deck builder and in
        /// qualifying (its card pick, the run and its result) aren't reloaded in between, since they reopen in the garage (a mid-run quit is tested on its
        /// own: it gives the run up). Reload says how often it did it.
        /// </summary>
        public static CareerMenu RunReloading(CareerMenu m, int races, Func<RaceSetup, Race> play = null, MenuBot bot = null, Action<CareerMenu> reloaded = null, int maxPresses = 100000)
        {
            if (m.Saves == null) throw new ArgumentException("RunReloading needs a menu with save slots");
            bot = bot ?? new MenuBot();
            play = play ?? (s => MousePlayer.Play(new Race(s)).desk.Race);
            int done = 0;
            CareerMenu Reload(CareerMenu x)
            {
                if (x.Career == null || x.Screen == CareerScreen.DeckBuilder || x.Screen == CareerScreen.Driver || x.Screen == CareerScreen.Crew || x.Screen == CareerScreen.Rivals || x.Screen == CareerScreen.Quali || x.Screen == CareerScreen.QualiRun || x.Screen == CareerScreen.QualiDone) return x;
                x.Flush();
                var n = new CareerMenu(x.Saves) { NewSeed = x.NewSeed, PickPersona = x.PickPersona, PickDiff = x.PickDiff, PickStakes = x.PickStakes, PickSlot = x.PickSlot };
                if (!n.Load(x.Slot)) throw new InvalidOperationException("Reload failed: " + n.Toast);
                reloaded?.Invoke(n);
                return n;
            }
            for (int i = 0; i < maxPresses && done < races; i++)
            {
                if (m.RaceWanted != null)
                {
                    var race = play(m.TakeRace());
                    m.RaceFinished(race);
                    done++;
                    m = Reload(m);
                    continue;
                }
                if (!bot.Step(m)) break;
                if (m.RaceWanted == null) m = Reload(m);
            }
            for (int i = 0; i < 20 && (m.Screen == CareerScreen.Reward || m.Screen == CareerScreen.Season) && bot.Step(m); i++) m = Reload(m);
            return m;
        }
    }
}
