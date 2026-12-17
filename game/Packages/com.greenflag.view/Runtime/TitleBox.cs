using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;

namespace GreenFlag.View
{
    /// <summary>One line of the Championship 4 box: a title contender, where they are running and whether they hold the title now.</summary>
    public struct TitleRow
    {
        public int CarId, Pos, Number, Team;
        public string Name;
        public bool IsMe, Leads, Dnf;
    }

    /// <summary>
    /// Board Q171: the race HUD's title box in the season finale. The Championship 4 in running order; the best of them holds
    /// the title right now ("TITLE" on that row). Engine-free, so tests and the harness read the same rows the HUD draws.
    /// </summary>
    public static class TitleBox
    {
        public const string Header = "CHAMPIONSHIP 4";

        /// <summary>The contenders in running order (the finish order once the race is over). Empty when the race has no title fight.</summary>
        public static void Rows(Race r, List<TitleRow> into)
        {
            into.Clear();
            if (r.TitleIds == null || r.TitleIds.Count == 0) return;
            var order = r.Phase == RacePhase.Finished && r.FinalOrder != null ? r.FinalOrder : r.Order;
            bool first = true;
            for (int i = 0; i < order.Count; i++)
            {
                var c = order[i];
                if (!r.TitleIds.Contains(c.Id)) continue;
                into.Add(new TitleRow { CarId = c.Id, Pos = i + 1, Number = c.Ref.Number, Team = c.Team, Name = Pylon.ShortName(c), IsMe = c.IsMe, Dnf = c.Dnf, Leads = first });
                first = false;
            }
        }

        /// <summary>The car holding the title right now (the best placed of the four), or -1.</summary>
        public static int Holder(Race r)
        {
            if (r.TitleIds == null || r.TitleIds.Count == 0) return -1;
            var order = r.Phase == RacePhase.Finished && r.FinalOrder != null ? r.FinalOrder : r.Order;
            var c = order.FirstOrDefault(x => r.TitleIds.Contains(x.Id));
            return c?.Id ?? -1;
        }
    }
}
