using System;
using System.Collections.Generic;
using System.Globalization;

namespace GreenFlag.View
{
    /// <summary>A colour as 0-1 floats, so the engine can turn it into its own colour type without parsing.</summary>
    public readonly struct Rgb
    {
        public readonly float R, G, B, A;
        public Rgb(float r, float g, float b, float a = 1) { R = r; G = g; B = b; A = a; }

        /// <summary>"#rrggbb", with an optional alpha.</summary>
        public static Rgb Hex(string hex, float a = 1)
        {
            int n = int.Parse(hex.TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Rgb(((n >> 16) & 255) / 255f, ((n >> 8) & 255) / 255f, (n & 255) / 255f, a);
        }

        /// <summary>Every channel but alpha times k (a light's colour times its intensity).</summary>
        public Rgb Scale(float k) => new Rgb(R * k, G * k, B * k, A);

        /// <summary>The slice's shade(): f below 0 darkens toward black, above 0 lightens toward white.</summary>
        public Rgb Shade(float f)
        {
            float m = f < 0 ? 0 : 1, k = Math.Abs(f);
            return new Rgb(R + (m - R) * k, G + (m - G) * k, B + (m - B) * k, A);
        }

        public Rgb WithAlpha(float a) => new Rgb(R, G, B, a);
        public override string ToString() => $"#{(int)Math.Round(R * 255):x2}{(int)Math.Round(G * 255):x2}{(int)Math.Round(B * 255):x2}";
    }

    /// <summary>A team's paint: body and stripe (the slice's TEAMS c and c2).</summary>
    public readonly struct Livery
    {
        public readonly Rgb Body, Stripe;
        public Livery(Rgb body, Rgb stripe) { Body = body; Stripe = stripe; }
    }

    /// <summary>
    /// One look for the race view: the palette plus how the frame is drawn. Board Q37 (Oct 27) turned down 16-bit pixel and
    /// asked for a lasting switch between Clean and the 90s TV broadcast; Q38 said yes to the broadcast as a layer over the
    /// look. So since step 45 there are two: Clean, and Clean with the broadcast layer (punchier colour, scanlines, the LIVE
    /// bug and glossy blue graphics, see Broadcast). The pixel and low-poly tests are gone.
    /// </summary>
    public sealed class LookDef
    {
        public string Key, Name, Blurb;
        public Rgb Sky, Grounds, Stand, Asphalt, Apron, Infield, Pit, LaneLine, Wall, Kerb;
        /// <summary>Render at 1/PixelSize of the screen and scale up with no filtering. 1 = full resolution (both looks today).</summary>
        public int PixelSize = 1;
        /// <summary>True for looks that are fully built (both, since step 45).</summary>
        public bool Finished;
        /// <summary>Draw the broadcast layer (scanlines, vignette, LIVE bug, glossy graphics) over this look.</summary>
        public bool Broadcast;
    }

    public static class Looks
    {
        // PAL0 in the slice is the Clean look
        public static readonly LookDef Clean = new LookDef
        {
            Key = "clean", Name = "Clean", Blurb = "Smooth 2.5D, flat colours, the 90s dash.", Finished = true,
            Sky = Rgb.Hex("#15202b"), Grounds = Rgb.Hex("#1f3326"), Stand = Rgb.Hex("#2a3245"), Asphalt = Rgb.Hex("#3a4150"), Apron = Rgb.Hex("#4a5160"),
            Infield = Rgb.Hex("#2d5a3a"), Pit = Rgb.Hex("#3d4454"), LaneLine = new Rgb(1, 1, 1, 0.18f), Wall = Rgb.Hex("#d9dde6"), Kerb = Rgb.Hex("#e5484d"),
        };

        /// <summary>Clean as a 90s network feed: the slice's TV palette plus the broadcast layer.</summary>
        public static readonly LookDef Tv = new LookDef
        {
            Key = "tv", Name = "TV broadcast", Blurb = "The same track as a 90s network feed: punchy colour, scanlines, glossy graphics.", Finished = true, Broadcast = true,
            Sky = Rgb.Hex("#1c2f52"), Grounds = Rgb.Hex("#1d5a2a"), Stand = Rgb.Hex("#2a3a6a"), Asphalt = Rgb.Hex("#3c4256"), Apron = Rgb.Hex("#545b70"),
            Infield = Rgb.Hex("#2f8a3e"), Pit = Rgb.Hex("#454c62"), LaneLine = new Rgb(1, 1, 1, 0.18f), Wall = Rgb.Hex("#f4f6fa"), Kerb = Rgb.Hex("#e5484d"),
        };

        public static readonly IReadOnlyList<LookDef> All = new[] { Clean, Tv };

        /// <summary>The look the build starts in when the player has not chosen: the broadcast layer is on by default (board Q38).</summary>
        public static LookDef Default => Broadcast.DefaultOn ? Tv : Clean;

        /// <summary>Clean or TV broadcast from the saved setting.</summary>
        public static LookDef For(bool broadcast) => broadcast ? Tv : Clean;

        public static LookDef ByKey(string key)
        {
            foreach (var l in All) if (l.Key == key) return l;
            return Default;
        }

        public static LookDef Next(LookDef l)
        {
            for (int i = 0; i < All.Count; i++) if (All[i] == l) return All[(i + 1) % All.Count];
            return Default;
        }

        /// <summary>The ten team liveries in team order (the same colours in every series, as in the slice).</summary>
        public static readonly IReadOnlyList<Livery> Teams = new[]
        {
            L("#e0453a", "#ffffff"), L("#2f6fe0", "#f2c94c"), L("#f08a24", "#111827"), L("#2fb36a", "#ffffff"), L("#b87333", "#1b1b1b"),
            L("#29b6d6", "#0b2540"), L("#8b5cf6", "#f4f5f8"), L("#8b95a7", "#e5484d"), L("#c9a227", "#3a2a10"), L("#f4f5f8", "#14b8a6"),
        };

        public static readonly Livery PaceCar = L("#eef1f6", "#e9b52f");
        public static readonly Rgb Wrecked = Rgb.Hex("#555c6b");
        public static readonly Rgb You = Rgb.Hex("#e9b52f");

        public static Livery Team(int team) => Teams[((team % Teams.Count) + Teams.Count) % Teams.Count];

        static Livery L(string a, string b) => new Livery(Rgb.Hex(a), Rgb.Hex(b));
    }
}
