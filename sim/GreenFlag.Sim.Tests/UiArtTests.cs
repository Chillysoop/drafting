using System;
using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>UI art batch 2 (board Q189/Q218): the painted panels, plates, keys, card faces and HUD faces.</summary>
    public class UiArtTests
    {
        static readonly UiTheme[] Themes = { UiTheme.Clean, UiTheme.Broadcast };

        static void Valid(Slice9 s, string what)
        {
            Assert.NotNull(s.Tex);
            Assert.Equal(s.Tex.W * s.Tex.H * 4, s.Tex.Px.Length);
            Assert.True(s.L >= 0 && s.R >= 0 && s.T >= 0 && s.B >= 0, what + " has a negative slice");
            Assert.True(s.L + s.R <= s.Tex.W, what + " slices are wider than the texture");
            Assert.True(s.T + s.B <= s.Tex.H, what + " slices are taller than the texture");
            Assert.True(s.Density >= 1);
            Assert.True(Opaque(s.Tex) > 0, what + " is empty");
        }

        static int Opaque(ArtTex t)
        {
            int n = 0;
            for (int i = 3; i < t.Px.Length; i += 4) if (t.Px[i] > 128) n++;
            return n;
        }

        [Fact]
        public void Every_piece_paints_and_slices_inside_its_texture()
        {
            UiArt.ClearCache();
            foreach (var th in Themes)
            {
                Valid(UiArt.Panel(th), $"{th} panel");
                Valid(UiArt.Panel(th, Rgb.Hex("#ffcc00"), glow: true), $"{th} glow panel");
                Valid(UiArt.Panel(th, tall: true), $"{th} tall panel");
                Valid(UiArt.Plate(th), $"{th} plate");
                Valid(UiArt.Plate(th, Rgb.Hex("#d22"), 62), $"{th} banner plate");
                Valid(UiArt.Lcd(th), $"{th} lcd");
                foreach (UiButton k in Enum.GetValues(typeof(UiButton)))
                {
                    Valid(UiArt.Button(th, k), $"{th} {k}");
                    Valid(UiArt.Button(th, k, hover: true), $"{th} {k} hover");
                }
                foreach (var t in new[] { UiArt.Backdrop(th), UiArt.Dial(th), UiArt.GaugeFace(th), UiArt.Bar(th) })
                    Assert.True(Opaque(t) > 0, $"{th} {t.Name} is empty");
            }
            Assert.True(Opaque(UiArt.FlagMark()) > 0);
            Assert.True(Opaque(UiArt.CarTop(false)) > 0 && Opaque(UiArt.CarTop(true)) > 0);
            Assert.True(Opaque(UiArt.Checker(32, 16, 4)) > 0);
        }

        [Fact]
        public void Pieces_are_cached_and_themes_differ()
        {
            UiArt.ClearCache();
            var a = UiArt.Panel(UiTheme.Clean);
            Assert.Same(a, UiArt.Panel(UiTheme.Clean));
            var b = UiArt.Panel(UiTheme.Broadcast);
            Assert.NotSame(a, b);
            Assert.False(a.Tex.Px.SequenceEqual(b.Tex.Px), "TV panel should not match the Clean panel");
            Assert.True(UiArt.CacheCount >= 2);
            UiArt.ClearCache();
            Assert.Equal(0, UiArt.CacheCount);
        }

        [Fact]
        public void Card_faces_cover_every_card_family_and_rim()
        {
            UiArt.ClearCache();
            var cards = CardBook.All.Concat(KartCards.All()).Concat(KartPoolCards.All()).ToList();
            var rims = cards.Select(UiArt.RimOf).Distinct().ToList();
            Assert.Contains(UiArt.CardRim.Common, rims);
            Assert.Contains(UiArt.CardRim.Rare, rims);
            Assert.Contains(UiArt.CardRim.Signature, rims);
            Assert.All(cards.Where(c => c.Stance != null), c => Assert.Equal(UiArt.CardRim.Signature, UiArt.RimOf(c)));
            Assert.Equal(UiArt.CardRim.Common, UiArt.RimOf(null));
            foreach (UiArt.CardRim rim in Enum.GetValues(typeof(UiArt.CardRim)))
            {
                var s = UiArt.CardFace(Rgb.Hex("#3a7bd5"), rim);
                Valid(s, "card " + rim);
                Assert.Equal(UiArt.CardW * s.Density, s.Tex.W);
                Assert.Equal(UiArt.CardH * s.Density, s.Tex.H);
            }
            Assert.False(UiArt.CardFace(Rgb.Hex("#3a7bd5"), UiArt.CardRim.Common).Tex.Px
                .SequenceEqual(UiArt.CardFace(Rgb.Hex("#3a7bd5"), UiArt.CardRim.Rare).Tex.Px), "a rare rim should show");
        }
    }
}
