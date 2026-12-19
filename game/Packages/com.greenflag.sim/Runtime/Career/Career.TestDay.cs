using System.Linq;

namespace GreenFlag.Sim
{
    /// <summary>
    /// Board Q181: something to spend money on once the car, driver coaching and crew are all at 10. A maxed career banked about
    /// $13k a race with nothing left to buy (PR #39). A private test day at the next track costs 25 races' worth of the
    /// series' base pay ($10,000 in stock cars) and makes every card read +TestRead in that race. One a race, booked in the
    /// garage or on the race weekend screen; a retried race keeps it, the next race needs a new one.
    /// </summary>
    public sealed partial class Career
    {
        /// <summary>A test day is booked for the next race.</summary>
        public bool TestDay;

        /// <summary>Card read in the race after a test day.</summary>
        public static int TestRead = 4;
        /// <summary>What a test day costs: 25 x the series' base pay a rating point (karts $3,750, late models $6,250, stock cars $10,000).</summary>
        public static int TestDayCost(Series s) => SeasonRules.SeriesPay(s) * 25;
        public int TestDayPrice => TestDayCost(Series);

        /// <summary>Every shop upgrade (car and driver coaching) and every crew seat at 10.</summary>
        public bool AllMaxed =>
            CareerRules.Shop.All(st => StatLevel(st.Id) >= CareerRules.StatMax)
            && CrewRules.Roles.All(r => !Staff.TryGetValue(r, out var m) || m == null || m.Lvl >= CrewRules.Max);

        /// <summary>Why a test day can't be booked now, or null.</summary>
        public string CantTestDay =>
            !AllMaxed ? "Opens when your car, driver coaching and crew are all at 10"
            : TestDay ? "Booked for " + NextTrack.Name
            : Money < TestDayPrice ? "Not enough money" : null;

        public bool BookTestDay()
        {
            if (CantTestDay != null) return false;
            Money -= TestDayPrice;
            TestDay = true;
            return true;
        }
    }
}
