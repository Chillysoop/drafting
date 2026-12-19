using System;
using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Step 45 race art (board Q167): track parts, car bodies, liveries and the TV broadcast layer.</summary>
    public class ArtTests
    {
        static void Valid(ArtMesh m, string what)
        {
            Assert.True(m.Count > 0, what + " is empty");
            Assert.Equal(m.Count, m.N.Count); Assert.Equal(m.Count, m.UV.Count); Assert.Equal(m.Count, m.C.Count);
            Assert.Equal(0, m.T.Count % 3);
            foreach (int t in m.T) Assert.InRange(t, 0, m.Count - 1);
            foreach (var v in m.V) Assert.False(float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z) || float.IsInfinity(v.X) || float.IsInfinity(v.Z), what + " has a bad vertex");
            foreach (var uv in m.UV) Assert.False(float.IsNaN(uv.u) || float.IsNaN(uv.v), what + " has a bad UV");
        }

        [Fact]
        public void Every_track_builds_its_art()
        {
            foreach (var t in Tracks.All)
                foreach (var look in Looks.All)
                {
                    var parts = TrackArt.Build(TrackLayout.Of(t), look);
                    foreach (var name in new[] { "Grounds", "Asphalt", "Apron", "Pit road", "Pit wall", "Pit carts", "Wall", "Catch fence", "Grandstand", "Flag stand", "Trees" })
                        Assert.Contains(parts, p => p.Name == name);
                    foreach (var p in parts) Valid(p.Mesh, $"{t.Id} {p.Name}");
                    Assert.Equal(!t.IsPath, parts.Any(p => p.Name == "Infield name"));
                    Assert.Equal(t.IsPath, parts.Any(p => p.Name == "Kerbs"));
                }
        }

        [Fact]
        public void Trees_and_light_towers_stay_off_the_track()
        {
            foreach (var t in Tracks.All)
            {
                var l = TrackLayout.Of(t);
                var ring = l.Ring(0, 400);
                foreach (var p in TrackArt.Build(l, Looks.Clean).Where(p => p.Name == "Trees" || p.Name == "Light towers"))
                    foreach (var v in p.Mesh.V)
                    {
                        if (v.Y > 3) continue;   // only the footprint matters (the light heads hang over the barrier)
                        var q = new Vec2(v.X / ArtMesh.S, v.Z / ArtMesh.S);
                        double best = ring.Min(r => (r - q).Length);
                        Assert.True(best > TrackLayout.TrackHW + 0.05, $"{t.Id} {p.Name} stands {best:F3} from the centre line");
                    }
            }
        }

        [Fact]
        public void The_art_is_the_same_every_time()
        {
            var t = Tracks.ById("ridge");
            var a = TrackArt.Build(TrackLayout.Of(t), Looks.Tv);
            var b = TrackArt.Build(TrackLayout.Of(t), Looks.Tv);
            Assert.Equal(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.Equal(a[i].Mesh.V.Select(v => (v.X, v.Y, v.Z)), b[i].Mesh.V.Select(v => (v.X, v.Y, v.Z)));
        }

        [Fact]
        public void Car_bodies_face_outward_and_fit_the_car()
        {
            foreach (CarKind k in Enum.GetValues(typeof(CarKind)))
            {
                var m = CarArt.Body(k);
                Valid(m, k + " body");
                Assert.True(m.V.Max(v => v.Z) <= CarArt.Len / 2 + 0.05f && m.V.Min(v => v.Z) >= -CarArt.Len / 2 - 0.3f, k + " is longer than the car");
                Assert.True(m.V.Max(v => Math.Abs(v.X)) <= CarArt.Wid / 2 + 0.05f, k + " is wider than the car");
                if (k == CarKind.Kart) continue;   // the kart is boxes stacked on each other
                // the lofted shell: most faces' normals point away from the middle of the car
                int out_ = 0, all = 0;
                var mid = new P3(0f, CarArt.Hgt * 0.4f, 0f);
                for (int t = 0; t < m.T.Count; t += 3)
                {
                    var c = (m.V[m.T[t]] + m.V[m.T[t + 1]] + m.V[m.T[t + 2]]) * (1 / 3f);
                    all++;
                    if (P3.Dot(m.N[m.T[t]], c - mid) > 0) out_++;
                }
                Assert.True(out_ > all * 0.9, $"{k}: only {out_} of {all} faces face out");
            }
        }

        [Fact]
        public void Every_team_has_its_own_livery_and_number()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int team = 0; team < 10; team++)
                foreach (var kind in new[] { CarKind.Stock, CarKind.Late, CarKind.Kart })
                {
                    var a = CarArt.Livery(team, 12, kind);
                    Assert.Equal(CarArt.SheetW, a.W); Assert.Equal(CarArt.SheetH, a.H);
                    Assert.True(seen.Add(Convert.ToBase64String(System.Security.Cryptography.SHA1.Create().ComputeHash(a.Px))), $"team {team} {kind} repeats another livery");
                }
            Assert.NotEqual(CarArt.Livery(3, 12, CarKind.Stock).Px, CarArt.Livery(3, 21, CarKind.Stock).Px);
            Assert.Same(CarArt.Livery(3, 12, CarKind.Stock), CarArt.Livery(3, 12, CarKind.Stock));
            Assert.Equal(10, CarArt.Designs.Select(d => d.Pattern).Distinct().Count());
            Assert.Equal(10, CarArt.Designs.Select(d => d.Sponsor).Distinct().Count());
        }

        [Fact]
        public void Broadcast_layer_is_on_by_default_and_draws_its_pieces()
        {
            Assert.True(Broadcast.DefaultOn);
            var scan = Broadcast.Scanlines();
            Assert.Equal(0, scan.Get(0, 0).A);
            Assert.Equal(Broadcast.ScanAlpha, scan.Get(0, 2).A, 2);
            var v = Broadcast.Vignette();
            Assert.Equal(0, v.Get(64, 64).A);
            Assert.True(v.Get(0, 0).A > 0.4f);
            var bug = Broadcast.LiveBug();
            Assert.True(bug.Get(40, 11).R > 0.5f);
            Assert.Equal(Broadcast.PanelLower.ToString(), Broadcast.Panel(0.5f).ToString());
        }

        [Fact]
        public void Car_poses_carry_the_car_number()
        {
            var d = new RaceDriver(new Race(RaceSetup.Quick(Tracks.ById("carver"), 61)));
            d.Advance(0.5);
            var nums = d.Poses.Where(p => !p.IsPace).Select(p => p.Number).ToList();
            Assert.Equal(20, nums.Count);
            Assert.All(nums, n => Assert.True(n > 0));
            Assert.Equal(20, nums.Distinct().Count());
        }
    }
}
