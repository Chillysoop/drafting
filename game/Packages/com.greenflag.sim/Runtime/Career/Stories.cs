using System;
using System.Collections.Generic;
using System.Linq;

namespace GreenFlag.Sim
{
    /// <summary>A multi-race story (board Q170): its name, its events in order, how many races apart they come, and who it
    /// is about (taken from the race that opened it).</summary>
    public sealed class StoryDef
    {
        public string Id, Name, Blurb;
        public string[] Parts;
        public int GapLo = 2, GapHi = 3;
        /// <summary>Who the story is about, set when it opens (a rival's name), or null.</summary>
        public Func<Career, CheckCtx, string> Who;
    }

    /// <summary>A story you've started: the next part, the career race count it's due at, each part's score, who it's about,
    /// and whether it ended (all parts done, or you walked away from one).</summary>
    public sealed class StoryState
    {
        public string Id, Who;
        public int Part, Due, Season;
        public bool Done, Walked;
        public List<int> Scores = new List<int>();
        public int Score => Scores.Sum();
        public StoryState Clone() { var s = (StoryState)MemberwiseClone(); s.Scores = new List<int>(Scores); return s; }
    }

    public static class StoryRules
    {
        /// <summary>A part's score is the sum of its checks: critical +2, success +1, mixed 0, failure −1, fumble −2.</summary>
        public static int Points(CheckTier t) => t == CheckTier.Crit ? 2 : t == CheckTier.Success ? 1 : t == CheckTier.Mixed ? 0 : t == CheckTier.Fail ? -1 : -2;

        /// <summary>The line a later part adds to every check: +1 when the story has gone your way so far, −1 when it hasn't,
        /// nothing when it's even.</summary>
        public static ModLine SoFar(StoryState st, StoryDef S)
        {
            int k = st.Score;
            if (k > 0) return new ModLine(1, $"{S.Name}: it's gone your way so far ({Sg(k)})");
            if (k < 0) return new ModLine(-1, $"{S.Name}: it's gone badly so far ({Sg(k)})");
            return null;
        }

        static string Sg(int k) => (k > 0 ? "+" : "−") + Math.Abs(k);

        /// <summary>One line for the driver sheet: where the story stands.</summary>
        public static string Status(StoryState st, StoryDef S, int racesRun)
        {
            string how = st.Score > 0 ? "going your way" : st.Score < 0 ? "going badly" : "even so far";
            if (st.Walked) return $"You walked away after part {st.Part + 1} of {S.Parts.Length}.";
            if (st.Done) return $"Finished, {S.Parts.Length} of {S.Parts.Length} parts, {how} (score {(st.Score >= 0 ? "+" : "−")}{Math.Abs(st.Score)}).";
            int n = Math.Max(0, st.Due - racesRun);
            return $"Part {st.Part + 1} of {S.Parts.Length} {(n == 0 ? "comes at the next off-track night" : $"comes in {n} race{(n > 1 ? "s" : "")} or more")}, {how}.";
        }
    }
}
