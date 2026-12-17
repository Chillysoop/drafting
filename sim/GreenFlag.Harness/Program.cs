using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using GreenFlag.Sim;

namespace GreenFlag.Harness
{
    /// <summary>
    /// Headless races on the C# sim.
    ///   race   [track] [seed] [policy] [persona]     one race: grid, event log, finish order, fingerprint
    ///   batch  [n] [tracks] [policy] [persona]       n races per track: average finish, cautions, wrecks, DNFs, length (+ card stats)
    ///   check  [n]                                   every track, n seeds, each policy run twice: fails if any run differs (CI)
    ///   parity [baseline] [n] [styles]               the browser slice's averages vs C# per persona, track and play style (CI)
    ///   json   [n] [personas] [tracks] [styles] [out] [seed]   the browser harness's JSON, for comparing anything else
    ///   frames [track] [seed] [out.html] [n] [style] n top-down snapshots of the race view (step 29) and its pylon; style = a card bot
    ///   wrecks [track] [seed] [out.html] [style] [n] close-ups of the first n wrecks as the view plays them out (step 30)
    ///   career [races] [persona] [seed]              a career through the menus (step 34): MenuBot shops and picks rewards, the mouse bot races
    ///   menus  [persona] [seed] [out.html]           the career screens as HTML, laid out as MenuHud draws them (step 34)
    ///   saves  [races] [persona] [seed] [stakes] [late]  a career straight vs closing and reopening the game after every press
    ///                                                (step 35); late = a stock persona starts in late models (step 41)
    ///   savefixtures [dir]                           writes this build's sample saves for the old-saves-load test (step 35)
    ///   kartseason [n] [seasons] [seed] [on|off]     step 40: kart races per circuit, persona and style, then whole kart seasons
    ///                                                through the menus, checked against the kart targets (CI); off = the slice's field
    ///   lateseason [n] [seasons] [seed] [on|off]     step 41: late model races per track, persona and style, the tire strategy check,
    ///                                                then whole late model seasons through the menus (CI); off = the slice's field
    ///   stockseason [n] [seasons] [seed] [on|off]    step 42: premier stock races per track, persona and style, the best deck and setup
    ///   classarc [n] [seed] [maxSeasons] [grudgeSeasons]  step 43: careers from karts until a kart rival is your stock car teammate or rival, then Grudge
    ///                                                on each kind of track, then whole premier seasons through the menus (CI);
    ///                                                off = the slice's rules (no track rules)
    /// Policies without cards (the step 26 core): none (hands-off: never presses PIT, takes the crew chief's caution call)
    /// and pit (presses PIT on the plan lap and calls cautions by tires and damage, like the browser harness's bots).
    /// Policies with cards (a persona's starting deck, part, tune and driver; default drafter, its kart cousin on kart tracks):
    /// hands (holds a hand but never plays; the crew chief runs the stops) and the browser harness's play styles smart, spam,
    /// human, human2, bold and hspam (see Bots).
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string cmd = args.Length > 0 ? args[0] : "check";
            try
            {
                switch (cmd)
                {
                    case "race": return RaceCmd(Arg(args, 1, "carver"), uint.Parse(Arg(args, 2, "61")), Arg(args, 3, "none"), Arg(args, 4, "drafter"));
                    case "batch": return Batch(int.Parse(Arg(args, 1, "100")), Arg(args, 2, "all"), Arg(args, 3, "none"), Arg(args, 4, "drafter"));
                    case "check": return Check(int.Parse(Arg(args, 1, "5")));
                    case "parity": return Parity.Run(Arg(args, 1, "sim/parity/browser-baseline.json"), int.Parse(Arg(args, 2, "60")), Arg(args, 3, "all"));
                    case "frames": return ViewFrames.Run(Arg(args, 1, "carver"), uint.Parse(Arg(args, 2, "61")), Arg(args, 3, "frames.html"), int.Parse(Arg(args, 4, "6")), Arg(args, 5, "none"));
                    case "art": return ArtShots.Run(Arg(args, 1, "art"), int.Parse(Arg(args, 2, "1280")), int.Parse(Arg(args, 3, "720")));
                    case "wrecks": return ViewFrames.Wrecks(Arg(args, 1, "carver"), uint.Parse(Arg(args, 2, "61")), Arg(args, 3, "wrecks.html"), Arg(args, 4, "spam"), int.Parse(Arg(args, 5, "3")));
                    case "mouse": return HudShots.Mouse(Arg(args, 1, "all"), int.Parse(Arg(args, 2, "1")), Arg(args, 3, "drafter"), uint.Parse(Arg(args, 4, "61")));
                    case "pad": return HudShots.Pad(Arg(args, 1, "all"), int.Parse(Arg(args, 2, "1")), Arg(args, 3, "drafter"), uint.Parse(Arg(args, 4, "61")), Arg(args, 5, "xbox"));
                    case "career": return CareerCmd(int.Parse(Arg(args, 1, "10")), Arg(args, 2, "drafter"), uint.Parse(Arg(args, 3, "1")), Arg(args, 4, "avg"));
                    case "saves": return SaveCmds.Saves(int.Parse(Arg(args, 1, "6")), Arg(args, 2, "drafter"), uint.Parse(Arg(args, 3, "1")), Arg(args, 4, "standard"), Arg(args, 5, "auto"));
                    case "savefixtures": return SaveCmds.Fixtures(Arg(args, 1, "sim/GreenFlag.Sim.Tests/Saves"));
                    case "menus": return MenuShots.Run(Arg(args, 1, "drafter"), uint.Parse(Arg(args, 2, "1")), Arg(args, 3, "menus.html"));
                    case "hud": return HudShots.Run(Arg(args, 1, "carver"), uint.Parse(Arg(args, 2, "61")), Arg(args, 3, "hud.html"), int.Parse(Arg(args, 4, "6")));
                    case "kartseason": return KartSeason.Run(int.Parse(Arg(args, 1, "10")), int.Parse(Arg(args, 2, "2")), uint.Parse(Arg(args, 3, "61")), Arg(args, 4, "on") != "off");
                    case "stockseason": return StockSeason.Run(int.Parse(Arg(args, 1, "10")), int.Parse(Arg(args, 2, "2")), uint.Parse(Arg(args, 3, "61")), Arg(args, 4, "on") != "off");
                    case "classarc": return ClassArc.Run(int.Parse(Arg(args, 1, "2")), uint.Parse(Arg(args, 2, "61")), int.Parse(Arg(args, 3, "6")), int.Parse(Arg(args, 4, "2")));
                    case "lateseason": return LateSeason.Run(int.Parse(Arg(args, 1, "10")), int.Parse(Arg(args, 2, "2")), uint.Parse(Arg(args, 3, "61")), Arg(args, 4, "on") != "off");
                    case "events": return EventsCmd.Run(int.Parse(Arg(args, 1, "2")), int.Parse(Arg(args, 2, "40")), uint.Parse(Arg(args, 3, "61")));
                    case "playoffs": return PlayoffCmd.Run(int.Parse(Arg(args, 1, "4")), int.Parse(Arg(args, 2, "2")), uint.Parse(Arg(args, 3, "61")), Arg(args, 4, "normal,hard"), Arg(args, 5, "smart"));
                    case "ladder": return LadderCmd.Run(int.Parse(Arg(args, 1, "2")), int.Parse(Arg(args, 2, "40")), uint.Parse(Arg(args, 3, "61")), Arg(args, 4, "smart"), int.Parse(Arg(args, 5, "0")), int.Parse(Arg(args, 6, "-1")));
                    case "weekend": return WeekendCmd.Run(int.Parse(Arg(args, 1, "4")), uint.Parse(Arg(args, 2, "61")), int.Parse(Arg(args, 3, "10")));
                    case "pool": return Pool.Run(int.Parse(Arg(args, 1, "4")), uint.Parse(Arg(args, 2, "61")), Arg(args, 3, "all"));
                    case "json": return Json(int.Parse(Arg(args, 1, "40")), Arg(args, 2, "drafter"), Arg(args, 3, "0,1,2"), Arg(args, 4, "none,smart,spam"), Arg(args, 5, "parity.json"), uint.Parse(Arg(args, 6, "1000")));
                    default: Console.Error.WriteLine("usage: race [track] [seed] [policy] [persona] | batch [n] [tracks] [policy] [persona] | check [n] | parity [baseline] [n] [styles] | json [n] [personas] [tracks] [styles] [out] [seed] | frames [track] [seed] [out.html] [n] [style] | wrecks [track] [seed] [out.html] [style] [n] | mouse [tracks] [n] [persona] [seed] | pad [tracks] [n] [persona] [seed] [xbox|playstation|nintendo|keyboard] | hud [track] [seed] [out.html] [n] | career [races] [persona] [seed] | menus [persona] [seed] [out.html] | kartseason [n] [seasons] [seed] [on|off] | lateseason [n] [seasons] [seed] [on|off] | stockseason [n] [seasons] [seed] [on|off] | classarc [n] [seed] [maxSeasons] [grudgeSeasons] | pool [n] [seed] [htl,sprint,packs] | events [n] [races] [seed] | playoffs [n] [seasons] [seed] [normal,hard] [style]"); return 2;
                }
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        }

        static string Arg(string[] a, int i, string d) => a.Length > i ? a[i] : d;

        static IEnumerable<TrackDef> TracksFor(string spec) => spec == "all" ? Tracks.All : spec.Split(',').Select(Tracks.ById);

        /// <summary>Step 34: race, rewards, shop and the next race, through the career menus' buttons, with every race played by
        /// the mouse bot on the HUD. Step 37 adds the season: the sponsor, qualifying (the bot's timing), objectives, points,
        /// the season wrap and the contract it signs. Fails if a race doesn't finish or the loop stalls.</summary>
        static int CareerCmd(int races, string persona, uint seed, string quali = "avg")
        {
            var m = new GreenFlag.View.CareerMenu { PickPersona = persona, NewSeed = seed };
            // CAREER_DIFF=hard (easy/normal/brutal) plays the career on that difficulty (board Q165 measured Hard this way)
            var diffEnv = Environment.GetEnvironmentVariable("CAREER_DIFF");
            if (!string.IsNullOrEmpty(diffEnv)) m.PickDiff = (DifficultyLevel)Enum.Parse(typeof(DifficultyLevel), diffEnv, true);
            var bot = new GreenFlag.View.MenuBot { QualiSkill = quali == "skip" ? null : quali };
            Console.WriteLine("race track    fin exp start tier          purse bonus total    bank  plays  obj  pts rank   then: card pick, part pick, cards owned");
            int bad = 0, shown = 0;
            var plays = new Dictionary<string, Dictionary<string, int>>();
            var racesIn = new Dictionary<string, int>();
            void Show()
            {
                var c = m.Career;
                for (; shown < c.Results.Count; shown++)
                {
                    var r = c.Results[shown];
                    Console.WriteLine($"{shown + 1,4} {r.TrackId,-7} {(r.Dnf ? "DNF" : "P" + r.Finish),4} {r.Expected,3} {r.Start,5} {CareerRules.TierName(r.Tier) + (r.TierFrom != null ? "*" : ""),-13} {r.Purse,5} {r.Bonus,5} {r.Total,5} {c.Money,7}  {r.Plays,5}  {r.ObjMet}/{r.Objectives.Count} {r.PtsTotal,4} P{r.Rank,-3}");
                }
            }
            int seasonsShown = 0;
            void Season()
            {
                var c = m.Career;
                if (c.Sponsor != null && c.Results.Count(r => r.Season == c.Season) == 0 && c.Sponsor.Since == c.Season && seasonsShown < c.Season)
                {
                    seasonsShown = c.Season;
                    var sp = SeasonRules.Sponsor(c.Sponsor.Id);
                    Console.WriteLine($"  season {c.Season} · {SeasonRules.SeriesName(c.Series)} · {c.TeamName} (rating {c.SeriesTeams[c.Team].Rating}, {c.Contract.Per:N0} a race) · sponsor {sp.Name} {c.Sponsor.Per:N0} a race, goal: {SeasonRules.Goal(sp.Goal).Name(c.SeasonLength)}");
                }
            }
            OffTrackEvent printed = null;
            int reviewShown = 0;
            void OffTrackLine()
            {
                var ev = m.Career?.Event;
                if (ev == null || !ev.Done || ev == printed) return;
                printed = ev;
                var d = m.Career.Driver;
                Console.WriteLine($"  off track after race {ev.After}: {ev.Def.Name} · " + (ev.Walked ? "skipped" : string.Join(" · ", ev.Hist.Select(h => h.Auto ? h.Name : $"{h.Name} {DriverRules.Name(h.Tier)} ({GreenFlag.View.CareerMenu.FxText(h.Fx, ev)})")))
                    + $" · driver L{d.Lvl} Hype {d.Hype} fans {d.Fans} respect {d.Respect}{(m.Career.Sponsor != null ? $" trust {m.Career.Sponsor.Trust}" : "")} salary {m.Career.Contract.Per:N0}");
            }
            for (int done = 0; done < races; done++)
            {
                for (int i = 0; i < 1000 && m.RaceWanted == null; i++)
                {
                    if (m.Screen == GreenFlag.View.CareerScreen.Season && m.Career.Review != null && reviewShown < m.Career.Review.Season)
                    {
                        reviewShown = m.Career.Review.Season;
                        var rv = m.Career.Review;
                        var ch = rv.Champion;
                        Console.WriteLine($"  season {rv.Season} over: P{rv.Rank} with {rv.Pts} pts (champion {ch.Name}, {ch.Pts}{(rv.Po != PlayoffStanding.None ? $", Championship 4 at {rv.TitleAt}; you: {PlayoffRules.Name(rv.Po)}{(rv.Purse > 0 ? ", purse " + rv.Purse.ToString("N0") : "")}" : "")}){(rv.Sponsor != null ? $"; sponsor goal {(rv.Met ? "met, bonus " + rv.Bonus.ToString("N0") : "missed")} ({rv.Prog})" : "")}; offers: {string.Join(", ", m.Career.Offers.Select(o => $"{o.Kind} {o.Name} r{o.Rating} {o.Per:N0}"))}");
                    }
                    int negs = bot.Negotiations;
                    if (!bot.Step(m)) break;
                    if (bot.Negotiations > negs) { var o = m.Career.Offers.First(x => x.Neg != null); Console.WriteLine($"  negotiated with {o.Name}: d20 {o.Neg.Kept} {DriverRules.Sgn(o.Neg.Mod)} = {o.Neg.Total} vs DC {o.Neg.Dc}, {o.Neg.Txt} Now {o.Per:N0} a race, {o.Sign:N0} to sign"); }
                    Season();
                    OffTrackLine();
                }
                if (m.RaceWanted == null) { Console.Error.WriteLine("the menus stalled on " + m.Screen); return 1; }
                var (desk, _) = GreenFlag.View.MousePlayer.Play(new Race(m.TakeRace()));
                if (!desk.Race.Done) bad++;
                {
                    // board Q169: card plays by series (the Hold the Line share, how much of the new pool gets played)
                    var sr = desk.Race.Track.Kart ? "karts" : desk.Race.Track.Late ? "late" : "stock";
                    if (!plays.TryGetValue(sr, out var pd)) plays[sr] = pd = new Dictionary<string, int>();
                    foreach (var kv in desk.Race.CardStats.ByCard) { pd.TryGetValue(kv.Key, out int v); pd[kv.Key] = v + kv.Value[5]; }
                    racesIn[sr] = (racesIn.TryGetValue(sr, out int rn) ? rn : 0) + 1;
                }
                var res = m.RaceFinished(desk.Race);
                var c = m.Career; var R = c.Reward;
                int bought = bot.Bought;
                for (int i = 0; i < 1000 && m.Screen == GreenFlag.View.CareerScreen.Reward && bot.Step(m); i++) { }
                Show();
                Console.WriteLine($"     {"",-62} {(R.Picked == "skip" ? "skip +$1,000" : CardBook.Get(R.Picked).Name),-21} {(R.PartPicked != null ? Parts.Get(R.PartPicked).Name : "-"),-17} {c.Collection.Count,3} cards owned");
            }
            var k = m.Career;
            foreach (var kv in plays)
            {
                int tot = kv.Value.Values.Sum(), n = racesIn[kv.Key];
                kv.Value.TryGetValue("hold_line", out int hl);
                int pool = kv.Value.Where(x => !CardBookSlice.Has(x.Key)).Sum(x => x.Value);
                Console.WriteLine($"card plays, {kv.Key}: {n} races, {(double)tot / Math.Max(1, n):F1} a race, Hold the Line {100.0 * hl / Math.Max(1, tot):F0}%, new pool cards {100.0 * pool / Math.Max(1, tot):F0}%, {kv.Value.Count} different; "
                    + string.Join(", ", kv.Value.OrderByDescending(x => x.Value).Take(10).Select(x => $"{x.Key} {100.0 * x.Value / Math.Max(1, tot):F0}%")));
            }
            Console.WriteLine($"ladder: {string.Join(" > ", k.Ladder.Select(SeasonRules.SeriesName))}; season {k.Season} race {k.RaceIdx + 1}; qualifying runs {bot.QualiRuns}, average start P{k.Results.Average(r => r.Start):F1}; contracts signed {bot.Contracts}");
            Console.WriteLine($"after {k.Results.Count} races: {k.Money:N0} in the bank, {k.Collection.Count} cards, parts {string.Join(", ", k.PartsOwned)}, upgrades bought {bot.Bought}, dealer parts {bot.PartsBought}, menu presses {bot.Presses}");
            Console.WriteLine($"car: power {k.Car.Power} handling {k.Car.Handling} aero {k.Car.Aero} durability {k.Car.Durability} racecraft {k.Car.Racecraft} defense {k.Car.Defense} consistency {k.Car.Consistency} tires {k.Car.TireMgmt}");
            Console.WriteLine($"average finish P{k.Results.Average(r => r.Finish):F1} vs expected P{k.Results.Average(r => r.Expected):F1}; tiers {string.Join(", ", k.Results.GroupBy(r => r.Tier).OrderBy(g => g.Key).Select(g => CareerRules.TierName(g.Key) + " " + g.Count()))}");
            var dv = k.Driver;
            Console.WriteLine($"driver: {dv.Background.Name} level {dv.Lvl} ({dv.Xp} XP), {string.Join(" ", Enum.GetValues(typeof(DAttr)).Cast<DAttr>().Select(x => DriverRules.AttrAbbr[(int)x] + " " + dv.Score(x)))}, image {(dv.Image != null ? DriverRules.Image(dv.Image).Name : "fresh face")} ({dv.ImgX},{dv.ImgY}), Hype {dv.Hype}, fans {dv.Fans}, respect {dv.Respect}; off-track checks {bot.Checks} (made {dv.Log.Count(l => l.Tier <= CheckTier.Success)} of the last {dv.Log.Count}), negotiations {bot.Negotiations}, points spent {bot.Points}");
            Console.WriteLine($"crew: {string.Join(", ", CrewRules.Roles.Select(r => { var cm = k.Staff[r]; return $"{CrewRules.Name(r).ToLowerInvariant()} {cm.Name} L{cm.Lvl}{(cm.Trait != null ? " " + cm.Trait : "")}{(cm.Wage > 0 ? $" ${cm.Wage}" : "")} perks {string.Concat(cm.Perks)}"; }))}; wages paid {k.Results.Sum(r => r.Wages):N0}; crew XP {k.Results.Sum(r => r.CrewXp.Values.Sum())}; perks picked {bot.Perks}; rival offers: talked {bot.Talked}, matched {bot.Matched}, let go {bot.LetGo}; pit deck {k.Base.PitDeck.Count(x => x.EndsWith("+"))} upgraded");
            return bad == 0 ? 0 : 1;
        }

        /// <summary>The browser slice's 38 cards (everything else is the board Q169 pool).</summary>
        static class CardBookSlice
        {
            static readonly HashSet<string> ids = new HashSet<string>
            {
                "tuck_in", "bump_draft", "side_draft", "slingshot", "draft_train", "dive_bomb", "high_line", "bump_run", "crossover", "block", "clear_air",
                "save_tires", "push_limit", "hot_laps", "spotter_focus", "regroup", "restart_jump", "choose_lane", "fast_stop", "send_it", "stay_out",
                "evade", "hold_line", "reel_in", "tape_grille",
                "k_tow", "k_push", "k_pullout", "k_show", "k_switch", "k_outside", "k_owninside", "k_latebrake", "k_door", "k_cover", "k_smooth", "k_limit", "k_board",
            };
            public static bool Has(string id) => ids.Contains(id);
        }

        /// <summary>Card play styles: hands (holds a hand, never plays; the browser harness's "none") and the browser harness's bots (Bots.Styles).</summary>
        public static bool UsesCards(string policy) => policy == "hands" || (policy != "none" && Bots.IsStyle(policy));

        /// <summary>The persona for a track: stock personas move to their kart cousin on kart tracks (and back).</summary>
        public static string PersonaFor(TrackDef t, string persona)
        {
            var kart = new Dictionary<string, string> { ["drafter"] = "packrat", ["bully"] = "brawler", ["whisperer"] = "linepainter", ["restart"] = "latebraker", ["gambler"] = "latebraker" };
            var p = Personas.Get(persona);
            if (t.Kart && !p.Kart) return kart[persona];
            if (!t.Kart && p.Kart) return kart.First(kv => kv.Value == persona).Key;
            return persona;
        }

        /// <summary>Run one race with a policy driving your car's pit calls (and cards).</summary>
        public static (Race race, RaceResult res) Run(TrackDef t, uint seed, string policy, bool log = false, string persona = "drafter")
        {
            if (UsesCards(policy))
            {
                var (cr, _) = Bots.Run(t, seed, policy == "hands" ? "none" : policy, persona, x => { if (log) x.Log = new List<RaceEvent>(); });
                return (cr, cr.Result());
            }
            var race = new Race(RaceSetup.Quick(t, seed));
            if (log) race.Log = new List<RaceEvent>();
            bool pit = policy == "pit";
            int cautionSet = -1;
            while (!race.Done)
            {
                race.Tick();
                if (!pit) continue;
                var me = race.Me;
                if (me.Dnf) continue;
                if (race.Phase == RacePhase.Green && me.Pit == null && race.PitRequest == null)
                {
                    var pl = race.MyPlan;
                    if (pl != null && race.LapOf(me) >= pl.Value.Lap) race.PressPit();
                }
                var k = race.Caution;
                if (race.Phase == RacePhase.Caution && k != null && !k.Done && cautionSet != k.Id)
                {
                    cautionSet = k.Id;
                    race.SetCautionCall(me.Tires >= 60 && me.Damage < 25 ? PitService.Stay : me.Tires >= 40 ? PitService.Two : PitService.Four);
                }
            }
            return (race, race.Result());
        }

        static int RaceCmd(string track, uint seed, string policy, string persona)
        {
            var t = Tracks.ById(track);
            var (race, res) = Run(t, seed, policy, true, persona);
            Console.WriteLine($"{t.Name} ({t.Id}), {t.Laps} laps, seed {seed}, policy {policy}{(race.CardsOn ? ", persona " + PersonaFor(t, persona) : "")}");
            Console.WriteLine("Grid: " + string.Join(" ", race.Cars.Select(c => (c.IsMe ? "*" : "") + c.Ref.Number)));
            foreach (var e in race.Log) if (e.Kind != RaceEventKind.Pass || e.Car == race.Me.Id || e.Other == race.Me.Id) Console.WriteLine(e);
            if (race.CardsOn)
            {
                var s = race.CardStats;
                Console.WriteLine($"\nCards: {s.Plays} played, {s.Succ} landed, {s.Crits} wrecks, best combo ×{s.BestChain}, {s.Combos} combo links, {s.Tossed} tossed, {s.Expired} expired, board {s.BoardFires}, beats {race.Beats}, reels {s.Reels}");
                if (s.PitStops > 0) Console.WriteLine($"Pit stall: {s.PitStops} stops ({string.Join(", ", s.StopTimes.Select(x => x.ToString("F1")))} s), {s.Perfect} perfect, {s.Setups} setups, {s.Packages} packages");
            }
            Console.WriteLine();
            foreach (var r in res.Order)
            {
                var c = race.Cars.First(x => x.Id == r.Id);
                Console.WriteLine($"P{r.Finish,-3} #{c.Ref.Number,-3}{(r.IsMe ? "*" : " ")}{c.Ref.Name,-18} start P{r.Start,-3} passes {r.Passes,-3} stops {r.PitStops} tires {r.Tires,5:F1} dmg {r.Damage,5:F1}{(r.Dnf ? "  DNF" : "")}");
            }
            Console.WriteLine($"\nYou: start P{res.MyStart}, finish P{res.MyFinish}, expected P{res.MyExpected}{(res.MyDnf ? ", DNF" : "")}. Cautions {res.Cautions}, wrecks {res.Wrecks}, {res.Duration:F1} s.");
            Console.WriteLine("Fingerprint " + race.Fingerprint());
            return 0;
        }

        static int Batch(int n, string tracks, string policy, string persona)
        {
            bool cards = UsesCards(policy);
            Console.WriteLine($"{n} races per track, policy {policy}{(cards ? ", persona " + persona : "")}, Normal");
            Console.WriteLine("track    avg fin  vs exp  start  cautions  wrecks  field DNF  my DNF  length s" + (cards ? "  plays  landed  crits  combos  best  perfect" : ""));
            foreach (var t in TracksFor(tracks))
            {
                double fin = 0, exp = 0, st = 0, cau = 0, wr = 0, dnf = 0, my = 0, dur = 0, pl = 0, su = 0, cr = 0, co = 0, be = 0, pf = 0, stops = 0;
                for (int i = 0; i < n; i++)
                {
                    var (race, r) = Run(t, (uint)(1000 + i), policy, false, persona);
                    fin += r.MyFinish; exp += r.MyExpected; st += r.MyStart; cau += r.Cautions; wr += r.Wrecks; dnf += r.Dnfs; my += r.MyDnf ? 1 : 0; dur += r.Duration;
                    if (cards) { var s = race.CardStats; pl += s.Plays; su += s.Succ; cr += s.Crits; co += s.Combos; be += s.BestChain; pf += s.Perfect; stops += s.PitStops; }
                }
                Console.WriteLine($"{t.Id,-8} {fin / n,7:F1} {(exp - fin) / n,7:F1} {st / n,6:F1} {cau / n,9:F2} {wr / n,7:F2} {dnf / n,10:F2} {my / n * 100,6:F0}% {dur / n,9:F0}"
                    + (cards ? $"  {pl / n,5:F1}  {(pl > 0 ? su / pl * 100 : 0),5:F0}%  {cr / n,5:F2}  {co / n,6:F1}  {be / n,4:F1}  {(stops > 0 ? pf / stops * 100 : 0),6:F0}%" : ""));
            }
            return 0;
        }

        /// <summary>The browser harness's JSON: {"persona|trackIndex|style": [RaceRow, ...]}, n races each, seeds seedBase + i.</summary>
        static int Json(int n, string personas, string tracks, string styles, string outPath, uint seedBase)
        {
            var all = new Dictionary<string, List<RaceRow>>();
            foreach (var a in personas.Split(','))
                foreach (var ti in tracks.Split(','))
                    foreach (var st in styles.Split(','))
                    {
                        var rows = new List<RaceRow>();
                        for (int i = 0; i < n; i++) rows.Add(Bots.Run(Tracks.All[int.Parse(ti)], seedBase + (uint)i, st, a, x => x.Bal.StockRules = false).row);
                        all[$"{a}|{ti}|{st}"] = rows;
                    }
            System.IO.File.WriteAllText(outPath, System.Text.Json.JsonSerializer.Serialize(all, new System.Text.Json.JsonSerializerOptions { IncludeFields = true }));
            Console.WriteLine($"wrote {outPath}: {all.Count} cells x {n} races");
            return 0;
        }

        static int Check(int n)
        {
            int bad = 0;
            var sb = new StringBuilder();
            foreach (var t in Tracks.All)
                foreach (var policy in new[] { "none", "pit", "hands", "smart" })
                    for (int i = 0; i < n; i++)
                    {
                        uint seed = (uint)(61 + i * 7919);
                        var (a, ra) = Run(t, seed, policy);
                        var (b, rb) = Run(t, seed, policy);
                        string fa = a.Fingerprint(), fb = b.Fingerprint();
                        bool same = fa == fb && ra.Order.Select(x => x.Id).SequenceEqual(rb.Order.Select(x => x.Id));
                        if (!same) { bad++; Console.WriteLine($"MISMATCH {t.Id} seed {seed} {policy}: {fa} vs {fb}"); }
                        sb.Append($"{t.Id,-7} seed {seed,-6} {policy,-5} P{ra.MyFinish,-3} cautions {ra.Cautions} wrecks {ra.Wrecks} {fa}\n");
                    }
            Console.Write(sb);
            Console.WriteLine(bad == 0 ? $"OK: {Tracks.All.Count * 4 * n} races, each run twice, identical." : $"FAILED: {bad} races differed between runs.");
            return bad == 0 ? 0 : 1;
        }
    }
}
