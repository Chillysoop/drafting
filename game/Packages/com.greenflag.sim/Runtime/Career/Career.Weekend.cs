using System;
using System.Collections.Generic;
using System.Linq;

namespace GreenFlag.Sim
{
    /// <summary>
    /// Board Q173: the fast race weekend. With Fast on, the career menus open each race on one weekend screen instead of the
    /// garage, and one Go racing does the prep a player who just wants to race would click through: it signs the best sponsor
    /// offer if the season has none, has the crew build the race deck for the track (or, with FastOwnDeck, keeps yours and only
    /// fixes a rule it breaks), sims a tidy average qualifying run and starts the race. The garage, deck builder, qualifying
    /// run, driver sheet, Crew HQ and rivals all stay one press away. Off-track events and a rival team's offer for your crew
    /// still wait for an answer: they are story choices, not prep.
    /// </summary>
    public sealed partial class Career
    {
        /// <summary>Fast race weekends are on for this career (off by default; the garage and the title screen switch it).</summary>
        public bool Fast;
        /// <summary>Fast weekends keep your race deck (fixed only when it breaks the track's rules) instead of the crew's.</summary>
        public bool FastOwnDeck;

        /// <summary>The sponsor offer a fast weekend signs: a renewal first, then the most per race (the menu bot's pick too).</summary>
        public SponsorDeal BestSponsor() =>
            SponsorOffers == null || SponsorOffers.Count == 0 ? null
            : SponsorOffers.OrderByDescending(d => d.Renew).ThenByDescending(d => d.Per).ThenBy(d => d.Id, StringComparer.Ordinal).First();

        /// <summary>Why a fast Go racing can't run now (an answer only you can give), or null. Prep it does itself isn't a reason.</summary>
        public string CantFastRace =>
            Over ? "The run is over" : Reward != null ? "Finish the reward screen first" : Offers != null ? "Sign a contract for next season first"
            : Event != null && !Event.Done ? $"Answer tonight's {Event.Def.Name.ToLowerInvariant()} first (or skip it)"
            : Poach != null && !Poach.Done ? $"Answer {Poach.TeamName}'s offer for your {CrewRules.Name(Poach.Role).ToLowerInvariant()} first"
            : Sponsor == null && BestSponsor() == null ? "No sponsor on offer" : null;

        /// <summary>What a fast Go racing will do, line by line, without doing it (the weekend screen lists it).</summary>
        public List<string> WeekendPlan()
        {
            var l = new List<string>();
            var t = NextTrack;
            if (Sponsor == null && BestSponsor() is SponsorDeal d) l.Add($"Sign {SeasonRules.Sponsor(d.Id).Name} for the season ({(d.Renew ? "renewal, " : "")}${d.Per.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} a race)");
            if (!FastOwnDeck) l.Add($"Crew builds the race deck for {DeckRules.ShortName(t)} (best cards for the track and your tune)");
            else if (!DeckOk(t)) l.Add($"Your deck breaks a rule for {DeckRules.ShortName(t)}: the crew fixes it");
            else l.Add("Race your own deck");
            l.Add(QualiDone ? $"Start P{Qual.Pos} (qualified)" : "Qualifying: the crew sims a tidy, average run");
            return l;
        }

        /// <summary>Qualifying without playing it: a tidy, average run (the menu bot's "avg" driver, seeded from the career).
        /// Fast weekends and the garage's "Skip qualifying" both use it (board Q173 + Q215), so skipping the mini-game is
        /// free. Giving up halfway through a run still grids you by car ratings.</summary>
        public QualiResult TidyQuali()
        {
            var run = StartQuali(null);
            new QualiBot("avg", Seed ^ (uint)(Season * 1000 + RaceIdx) ^ 0xFA57u).Play(run);
            return FinishQuali(run);
        }

        /// <summary>The fast weekend's prep: sponsor, deck, qualifying. Returns what it did (for a toast), or null when it can't
        /// (CantFastRace says why). qualify false leaves qualifying to you. The race itself starts from NextRace() as always.</summary>
        public List<string> FastPrep(bool qualify = true)
        {
            if (CantFastRace != null) return null;
            var done = new List<string>();
            if (Sponsor == null)
            {
                var d = BestSponsor();
                if (d == null || !SignSponsor(d.Id)) return null;
                done.Add("Signed " + SeasonRules.Sponsor(Sponsor.Id).Name);
            }
            var t = NextTrack;
            if (!FastOwnDeck)
            {
                var was = new List<string>(Deck);
                AutoDeck();
                if (!was.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(Deck.OrderBy(x => x, StringComparer.Ordinal), StringComparer.Ordinal)) done.Add("Crew built the deck");
            }
            if (!DeckOk(t)) { FixDeck(); done.Add("Crew fixed the deck"); }
            if (!DeckOk(t)) return null;
            if (qualify && !QualiDone)
            {
                // a tidy, average run (the menu bot's "avg" driver), not the old skip's grid by car ratings: fast weekends
                // shouldn't cost a few places a race just for not playing the qualifying mini-game
                TidyQuali();
                done.Add($"Qualified P{Qual.Pos}");
            }
            return done;
        }
    }
}
