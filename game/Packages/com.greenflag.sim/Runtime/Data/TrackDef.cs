using System.Collections.Generic;

namespace GreenFlag.Sim
{
    public enum Series { Kart, Late, Stock }

    /// <summary>Step 42: the four kinds of premier stock car track, each with its own rules (Race.Rules.cs). None off the stock series.</summary>
    public enum TrackKind { None, ShortTrack, Intermediate, Superspeedway, RoadCourse }

    /// <summary>Board Q168: the conditions a race runs in. Night races run on a cool track under the lights; Rain is a wet road
    /// course on rain tires (ovals don't race in the rain).</summary>
    public enum TrackCond { Day, Night, Rain }

    /// <summary>One piece of a non-oval layout: a straight of length S, or a turn of A degrees (positive = left) at radius R.</summary>
    public readonly struct PathPiece
    {
        public readonly double S, A, R;
        public readonly string Name;
        public bool IsStraight => R == 0;

        PathPiece(double s, double a, double r, string name) { S = s; A = a; R = r; Name = name; }
        public static PathPiece Straight(double s) => new PathPiece(s, 0, 0, null);
        public static PathPiece Turn(double a, double r, string name = null) => new PathPiece(0, a, r, name);
    }

    /// <summary>A track as the sim needs it: the slice's TRACKS entry (plus its PIT.fuelRange), without blurbs or art.</summary>
    public sealed class TrackDef
    {
        public string Id, Name, Type;
        public int Laps;
        public double LapTime;
        /// <summary>Oval straight length and turn radius. Path tracks get S from their geometry.</summary>
        public double S, R;
        public double Draft, DraftRange, Wear, Contact, PassDiff, HandlingW;
        /// <summary>Per-track AI wreck scale (BAL.trackWreck); null = 1.</summary>
        public double? AiWreckK;
        public bool Kart, Late, Fig8;
        /// <summary>How much the draft matters here (-1 none to 1 superspeedway). Cards read it.</summary>
        public double DraftBias;
        /// <summary>Draw beats: how many per lap on an oval (1 = back straight, 2 = both), and cards drawn at each.</summary>
        public int BeatPoints = 1, BeatDraw = 2;
        /// <summary>Path tracks: the path pieces whose braking zones are draw beats.</summary>
        public int[] BeatAt;
        public int FuelRange;
        /// <summary>Null for an oval.</summary>
        public PathPiece[] Path;
        /// <summary>Board Q168, track variants: the venue this is a variant of (null for an original track), its conditions, whether
        /// it runs the layout backwards, and the short label the calendar shows ("Night", "Wet", "Reverse", "Long", "Sprint").</summary>
        public string Of;
        public TrackCond Cond;
        public bool Reverse;
        public string Tag;
        /// <summary>One line on what the variant changes, for the garage and the calendar. Null for an original track.</summary>
        public string VariantText;

        public string Venue => Of ?? Id;
        public bool IsVariant => Of != null;

        public bool IsPath => Path != null;
        public Series Series => Kart ? Series.Kart : Late ? Series.Late : Series.Stock;

        /// <summary>Step 42: which stock car rules this track runs. Any non-oval is a road course; an oval with a big draft is a
        /// superspeedway, a tight one with lots of contact a short track, and the rest are intermediates.</summary>
        public TrackKind Kind =>
            Series != Series.Stock ? TrackKind.None
            : IsPath ? TrackKind.RoadCourse
            : DraftBias >= 0.8 ? TrackKind.Superspeedway
            : Contact >= 1.2 ? TrackKind.ShortTrack
            : TrackKind.Intermediate;

        public static string KindName(TrackKind k) =>
            k == TrackKind.ShortTrack ? "Short track" : k == TrackKind.Intermediate ? "Intermediate" : k == TrackKind.Superspeedway ? "Superspeedway" : k == TrackKind.RoadCourse ? "Road course" : "";

        public static string CondName(TrackCond c) => c == TrackCond.Night ? "Night" : c == TrackCond.Rain ? "Rain" : "Day";

        /// <summary>A path layout driven the other way round: the front straight stays first, the rest of the pieces come in reverse
        /// order and every turn bends the other way. The pieces still close the lap, so the layout needs no new solve.</summary>
        public static PathPiece[] Reversed(PathPiece[] p)
        {
            var r = new PathPiece[p.Length];
            r[0] = p[0];
            for (int k = 1; k < p.Length; k++)
            {
                var q = p[p.Length - k];
                r[k] = q.IsStraight ? q : PathPiece.Turn(-q.A, q.R, q.Name);
            }
            return r;
        }

        public TrackDef With(string id, System.Action<TrackDef> change)
        {
            var t = (TrackDef)MemberwiseClone();
            t.Id = id;
            change(t);
            return t;
        }
    }

    /// <summary>Every track in slice v47 (three stock ovals, two stock non-ovals, two kart circuits and three late model tracks), plus
    /// the two kart circuits from step 40, the two late model tracks from step 41 and the two ovals and the road course from step 42. New tracks go on the end so the browser harness's track indexes still match.</summary>
    public static class Tracks
    {
        static PathPiece St(double s) => PathPiece.Straight(s);
        static PathPiece Tn(double a, double r, string n = null) => PathPiece.Turn(a, r, n);

        public static readonly TrackDef Millbrook = new TrackDef { Id = "mill", DraftBias = -0.5, Name = "Millbrook Speedway", Type = "Short track", Laps = 24, LapTime = 18, S = 1.15, R = 0.85, Draft = 0.006, DraftRange = 0.35, Wear = 1.1, Contact = 1.35, PassDiff = 1.12, HandlingW = 1.6, FuelRange = 14 };
        public static readonly TrackDef Carver = new TrackDef { Id = "carver", DraftBias = 0.3, BeatPoints = 2, Name = "Carver Motor Speedway", Type = "Intermediate", Laps = 16, LapTime = 26, S = 1.9, R = 1.0, Draft = 0.012, DraftRange = 0.6, Wear = 1.0, Contact = 1.0, PassDiff = 1.0, HandlingW = 1.0, FuelRange = 10 };
        public static readonly TrackDef Talon = new TrackDef { Id = "talon", DraftBias = 1, BeatPoints = 2, BeatDraw = 3, Name = "Talon Ridge Superspeedway", Type = "Superspeedway", Laps = 10, LapTime = 42, S = 2.8, R = 1.15, Draft = 0.03, DraftRange = 1.1, Wear = 0.6, Contact = 1.25, PassDiff = 0.85, HandlingW = 0.5, FuelRange = 6 };

        public static readonly TrackDef Pinewood = new TrackDef
        {
            Id = "pine", DraftBias = -1, BeatPoints = 2, BeatAt = new[] { 8, 17 }, Name = "Pinewood Kart Park", Type = "Kart circuit", Laps = 15, LapTime = 28, R = 0.5, Draft = 0.002, DraftRange = 0.3, Wear = 1.2, Contact = 1.4, PassDiff = 1.12, HandlingW = 1.8, AiWreckK = 0.7, FuelRange = 10,
            Path = new[] { St(1.9982), Tn(90, 0.5), St(1.0482), Tn(-35, 0.4), Tn(35, 0.4), St(0.35), Tn(90, 0.45), St(0.4), Tn(90, 0.4), St(1), Tn(-180, 0.4, "Bottom Hairpin"), St(1), Tn(180, 0.4, "Top Hairpin"), St(0.9), Tn(-45, 0.5), Tn(45, 0.5), St(0.3), Tn(90, 0.5) },
        };

        public static readonly TrackDef Ridgeback = new TrackDef
        {
            Id = "ridge", DraftBias = 0.2, BeatPoints = 3, BeatAt = new[] { 6, 10, 19 }, Name = "Ridgeback Road Course", Type = "Road course", Laps = 10, LapTime = 42, R = 0.5, Draft = 0.014, DraftRange = 0.65, Wear = 1.1, Contact = 1.1, PassDiff = 1.06, HandlingW = 1.5, FuelRange = 6,
            Path = new[] { St(1.9126), Tn(90, 0.6), St(0.7813), Tn(-50, 1.1, "Ridge Sweeper"), Tn(50, 1.1, "Ridge Sweeper"), St(0.5), Tn(90, 0.5), St(4.2), Tn(180, 0.42), St(1), Tn(-35, 0.35), Tn(35, 0.35), St(0.6), Tn(-90, 0.5), St(0.4), Tn(-90, 0.5), St(0.6), Tn(90, 0.7), St(0.3), Tn(90, 0.7) },
        };

        public static readonly TrackDef PinewoodKart = Pinewood.With("pinek", t => { t.Kart = true; t.Laps = 13; t.Draft = 0.008; t.DraftRange = 0.45; t.Wear = 0.6; t.FuelRange = 99; t.DraftBias = -0.6; });

        public static readonly TrackDef HollowCreek = new TrackDef
        {
            Id = "hollow", DraftBias = 0.2, BeatPoints = 2, BeatAt = new[] { 1, 9 }, Name = "Hollow Creek Kartway", Type = "Kart circuit", Kart = true, Laps = 14, LapTime = 25, R = 0.5, Draft = 0.014, DraftRange = 0.55, Wear = 0.6, Contact = 1.3, PassDiff = 1.05, HandlingW = 1.6, AiWreckK = 0.7, FuelRange = 99,
            Path = new[] { St(1.8), Tn(90, 0.5), St(0.7588), Tn(-90, 0.45), St(0.5), Tn(90, 0.45), St(0.6), Tn(90, 0.5), St(6.3698), Tn(180, 0.38, "Creek Hairpin"), St(0.6), Tn(-50, 0.4), Tn(50, 0.4), St(0.5), Tn(-100, 0.55), St(0.4), Tn(100, 1, "Hollow Sweeper") },
        };

        /// <summary>Step 40: a tight, twisty kart club. Two hairpins, a chicane and esses, short straights and almost no tow.</summary>
        public static readonly TrackDef BrambleHill = new TrackDef
        {
            Id = "bramble", DraftBias = -0.8, BeatPoints = 2, BeatAt = new[] { 6, 13 }, Name = "Bramble Hill Kart Club", Type = "Kart circuit", Kart = true, Laps = 15, LapTime = 23, R = 0.5, Draft = 0.004, DraftRange = 0.35, Wear = 0.6, Contact = 1.45, PassDiff = 1.15, HandlingW = 1.9, AiWreckK = 0.7, FuelRange = 99,
            Path = new[] { St(1.636396), Tn(90, 0.45), St(0.6), Tn(60, 0.4), Tn(-60, 0.4), St(0.5), Tn(180, 0.4, "Bramble Hairpin"), St(0.856424), Tn(-90, 0.45), St(0.9), Tn(-45, 0.45), Tn(45, 0.45), St(0.5), Tn(180, 0.6, "Thicket Hairpin"), St(1.6) },
        };

        /// <summary>Step 40: a fast lakeside kartway. Long straights, big sweepers and one hairpin at the end of the back straight: tow trains.</summary>
        public static readonly TrackDef Lakeshore = new TrackDef
        {
            Id = "lake", DraftBias = 0.6, BeatPoints = 2, BeatAt = new[] { 1, 6 }, Name = "Lakeshore Kartway", Type = "Kart circuit", Kart = true, Laps = 12, LapTime = 29, R = 0.5, Draft = 0.02, DraftRange = 0.7, Wear = 0.6, Contact = 1.2, PassDiff = 1.0, HandlingW = 1.3, AiWreckK = 0.7, FuelRange = 99,
            Path = new[] { St(3), Tn(60, 1.2, "Lakeshore Sweeper"), Tn(30, 1), St(0.1), Tn(90, 0.9), St(6.405256), Tn(180, 0.55, "Boathouse Hairpin"), St(0.8), Tn(-60, 1, "Dune Kink"), Tn(60, 1, "Dune Kink"), St(0.6) },
        };

        public static readonly TrackDef CedarBowl = new TrackDef { Id = "cedar", DraftBias = -0.9, Name = "Cedar Bowl", Type = "Bullring", Late = true, Laps = 24, LapTime = 16, S = 0.6, R = 0.72, Draft = 0.003, DraftRange = 0.3, Wear = 1.25, Contact = 1.5, PassDiff = 1.15, HandlingW = 1.7, FuelRange = 14 };
        public static readonly TrackDef MillbrookLate = Millbrook.With("milll", t => { t.Late = true; t.Laps = 22; t.FuelRange = 13; });

        public static readonly TrackDef Crossroads = new TrackDef
        {
            Id = "cross", DraftBias = -0.5, BeatAt = new[] { 1 }, Name = "Crossroads Figure-8", Type = "Figure-8", Late = true, Fig8 = true, Laps = 21, LapTime = 18, R = 0.5, Draft = 0.005, DraftRange = 0.35, Wear = 1.1, Contact = 1.4, PassDiff = 1.1, HandlingW = 1.5, AiWreckK = 0.8, FuelRange = 12,
            Path = new[] { St(1.2), Tn(135, 0.5), St(2.697056), Tn(-135, 0.5), St(1.2), Tn(-135, 0.5), St(2.697056), Tn(135, 0.5) },
        };

        /// <summary>Step 41: a high-banked half-mile that eats tires. Two stops on fuel, and a long green run turns the race into a
        /// tire race: four fresh tires late are worth a lot, staying out is worth track position.</summary>
        public static readonly TrackDef GraniteFalls = new TrackDef { Id = "gran", DraftBias = -0.2, Name = "Granite Falls Speedway", Type = "Half-mile", Late = true, Laps = 26, LapTime = 17, S = 0.9, R = 0.8, Draft = 0.008, DraftRange = 0.45, Wear = 1.45, Contact = 1.25, PassDiff = 1.05, HandlingW = 1.4, FuelRange = 12 };

        /// <summary>Step 41: Ridgeback at late model length, so the late model calendar has a road course too (board Q35).</summary>
        public static readonly TrackDef RidgebackLate = Ridgeback.With("ridgel", t => { t.Late = true; t.Laps = 9; t.FuelRange = 6; });

        /// <summary>Step 42: a worn 1.5-mile intermediate. Abrasive asphalt, so tires fall off over a run and the long-run deck
        /// shines; less draft than Carver.</summary>
        public static readonly TrackDef HarborPoint = new TrackDef { Id = "harbor", DraftBias = 0.2, BeatPoints = 2, Name = "Harbor Point Speedway", Type = "Intermediate", Laps = 16, LapTime = 27, S = 2.0, R = 1.05, Draft = 0.01, DraftRange = 0.55, Wear = 1.3, Contact = 1.0, PassDiff = 1.0, HandlingW = 1.1, FuelRange = 10 };

        /// <summary>Step 42: a flat paperclip half-mile. Long straights into tight, flat corners: hard braking, no draft, lots of
        /// beating and banging.</summary>
        public static readonly TrackDef Ironside = new TrackDef { Id = "iron", DraftBias = -0.7, Name = "Ironside Speedway", Type = "Short track", Laps = 26, LapTime = 17, S = 1.3, R = 0.55, Draft = 0.004, DraftRange = 0.3, Wear = 1.15, Contact = 1.45, PassDiff = 1.08, HandlingW = 1.6, FuelRange = 14 };

        /// <summary>Step 42: the premier series' second road course. A long back straight into the Copper Hairpin, a chicane and
        /// a fast sweeper: three heavy braking zones a lap, and the tow only on the back straight.</summary>
        public static readonly TrackDef CopperCanyon = new TrackDef
        {
            Id = "copper", DraftBias = 0.1, BeatPoints = 3, BeatAt = new[] { 1, 5, 8 }, Name = "Copper Canyon Raceway", Type = "Road course", Laps = 10, LapTime = 44, R = 0.5, Draft = 0.012, DraftRange = 0.6, Wear = 1.15, Contact = 1.1, PassDiff = 1.05, HandlingW = 1.5, FuelRange = 6,
            Path = new[] { St(2.019239), Tn(90, 0.5), St(0.8), Tn(45, 1.2, "Mesa Sweeper"), St(0.6), Tn(-45, 0.4), Tn(45, 0.4), St(4.034315), Tn(180, 0.45, "Copper Hairpin"), St(1.4), Tn(-90, 0.55), St(1.5), Tn(90, 0.6), St(2), Tn(45, 0.9, "Canyon Kink") },
        };

        // ---------------------------------------------------------------- board Q168: track variants
        // Six variants of the premier tracks bring the stock series to 13 venues, so a season no longer laps the same 7. Each one is
        // the base track's geometry and art with different conditions or length, and each changes what wins there.

        /// <summary>Talon Ridge at night: a cool track keeps the tires (wear 0.6 -> 0.45) and the cool, dense air pulls the draft harder.</summary>
        public static readonly TrackDef TalonNight = Talon.With("talonn", t =>
        {
            t.Of = "talon"; t.Cond = TrackCond.Night; t.Tag = "Night"; t.Name = "Talon Ridge Twilight 400";
            t.Wear = 0.45; t.Draft = 0.033;
            t.VariantText = "Night race: the cool track keeps its grip, tires last longer and the draft pulls harder.";
        });

        /// <summary>Carver under the lights: tires fall off less (wear 1.0 -> 0.8), so a long run is less of an edge than in the day.</summary>
        public static readonly TrackDef CarverNight = Carver.With("carvern", t =>
        {
            t.Of = "carver"; t.Cond = TrackCond.Night; t.Tag = "Night"; t.Name = "Carver Under the Lights";
            t.Wear = 0.8;
            t.VariantText = "Night race: the cool track grips, tires fall off less and passing reads better.";
        });

        /// <summary>Millbrook's Saturday night sprint: 18 laps on one tank, no pit stop, a cool track and lots of contact. Draw beats
        /// on both straights (Millbrook has one), so the shorter race still deals as many cards.</summary>
        public static readonly TrackDef MillbrookNight = Millbrook.With("milln", t =>
        {
            t.Of = "mill"; t.Cond = TrackCond.Night; t.Tag = "Sprint"; t.Name = "Millbrook Saturday Night";
            t.Laps = 18; t.FuelRange = 18; t.Wear = 0.95; t.Contact = 1.45; t.BeatPoints = 2;
            t.VariantText = "Saturday night sprint: 18 laps on one tank with no pit stop, draws on both straights, a cool track and short tempers.";
        });

        /// <summary>Harbor Point's long race: 20 laps on a short fuel window, so two stops and a tire race at the end.</summary>
        public static readonly TrackDef HarborLong = HarborPoint.With("harborl", t =>
        {
            t.Of = "harbor"; t.Tag = "Long"; t.Name = "Harbor Point 400";
            t.Laps = 20; t.FuelRange = 8;
            t.VariantText = "The long one: 20 laps and two pit stops on worn asphalt. Tires decide it.";
        });

        /// <summary>Ridgeback in the wet: rain tires barely wear, everyone is slower, the spray kills the tow and the cars slide.</summary>
        public static readonly TrackDef RidgebackWet = Ridgeback.With("ridgew", t =>
        {
            t.Of = "ridge"; t.Cond = TrackCond.Rain; t.Tag = "Wet"; t.Name = "Ridgeback in the Wet";
            t.Laps = 9; t.LapTime = 48; t.FuelRange = 7; t.Wear = 0.5; t.HandlingW = 2.0; t.Contact = 1.25; t.PassDiff = 1.12;
            t.Draft = 0.006; t.DraftRange = 0.45; t.DraftBias = -0.3; t.AiWreckK = 1.3;
            t.VariantText = "Rain race: wet tires, no tow in the spray, risky moves slide off. Handling counts double.";
        });

        /// <summary>Copper Canyon run backwards: the long straight now ends in the chicane, and the hairpin comes off a short straight.</summary>
        public static readonly TrackDef CopperReverse = CopperCanyon.With("copperr", t =>
        {
            t.Of = "copper"; t.Reverse = true; t.Tag = "Reverse"; t.Name = "Copper Canyon Reverse";
            t.Path = TrackDef.Reversed(CopperCanyon.Path);
            t.BeatAt = new[] { 3, 7, 9 };
            t.VariantText = "Run backwards: the long straight ends in the chicane, and the hairpin comes off a short straight.";
        });

        public static readonly IReadOnlyList<TrackDef> All = new[] { Millbrook, Carver, Talon, Pinewood, Ridgeback, PinewoodKart, HollowCreek, CedarBowl, MillbrookLate, Crossroads, BrambleHill, Lakeshore, GraniteFalls, RidgebackLate, HarborPoint, Ironside, CopperCanyon, TalonNight, CarverNight, MillbrookNight, HarborLong, RidgebackWet, CopperReverse };

        public static TrackDef ById(string id)
        {
            foreach (var t in All) if (t.Id == id) return t;
            throw new KeyNotFoundException("No track with id " + id);
        }
    }
}
