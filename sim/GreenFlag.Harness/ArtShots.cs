using System;
using System.Collections.Generic;
using System.IO;
using GreenFlag.Sim;
using GreenFlag.View;

namespace GreenFlag.Harness
{
    /// <summary>
    /// `art [outDir] [width] [height]`: renders the step 45 art with the software renderer, so the art can be approved without
    /// the Unity editor: a livery line-up of all ten teams (stock car, late model and kart), and race shots on six tracks from
    /// the follow and wide cameras with the TV broadcast layer, plus the same shots in Clean for comparison. The cars stand
    /// where the race view puts them, mid-race, in a hands-off race. The HUD (IMGUI in the engine) is not drawn.
    /// </summary>
    public static class ArtShots
    {
        public static int Run(string outDir, int w, int h)
        {
            Directory.CreateDirectory(outDir);
            Lineup(Path.Combine(outDir, "liveries.png"), w, h);
            Closeup(Path.Combine(outDir, "closeup.png"), w, h);
            foreach (var kind in new[] { CarKind.Stock, CarKind.Late, CarKind.Kart })
                Png.Write(Path.Combine(outDir, $"livery-sheet-{kind.ToString().ToLowerInvariant()}.png"), CarArt.Livery(0, 14, kind));
            var shots = new (string track, double at)[] { ("carver", 0.35), ("mill", 0.5), ("ridge", 0.3), ("hollow", 0.4), ("cedar", 0.45), ("cross", 0.3),
                // board Q168: the track variants
                ("carvern", 0.35), ("talonn", 0.4), ("milln", 0.5), ("ridgew", 0.3), ("copperr", 0.3), ("harborl", 0.4) };
            foreach (var (track, at) in shots)
            {
                foreach (var look in new[] { Looks.Tv, Looks.Clean })
                {
                    if (look == Looks.Clean && track != "carver" && track != "ridge") continue;
                    foreach (var mode in new[] { CameraMode.Follow, CameraMode.Wide })
                    {
                        string file = Path.Combine(outDir, $"{track}-{mode.ToString().ToLowerInvariant()}-{look.Key}.png");
                        Shot(track, at, look, mode, w, h, file);
                        Console.WriteLine($"wrote {file}");
                    }
                }
            }
            return 0;
        }

        static void Shot(string trackId, double at, LookDef look, CameraMode mode, int w, int h, string file)
        {
            var t = Tracks.ById(trackId);
            var d = new RaceDriver(new Race(RaceSetup.Quick(t, 61)));
            double until = t.Laps * t.LapTime * at;
            while (d.Race.T < until && !d.Race.Done) d.Advance(1 / 30.0);
            var sky = TrackSky.For(t, look);
            var r = new Raster(w, h, sky.Sky);
            r.Light(sky);
            var rig = new CameraRig { Mode = mode };
            CarPose me = default;
            foreach (var p in d.Poses) if (p.IsMe) me = p;
            rig.Update(d.Layout, me, d.Race.Phase, (double)w / h, 0);
            r.Camera(new P3(rig.Eye.X * ArtMesh.S, rig.Eye.Y * ArtMesh.S, rig.Eye.Z * ArtMesh.S), new P3(rig.LookAt.X * ArtMesh.S, rig.LookAt.Y * ArtMesh.S, rig.LookAt.Z * ArtMesh.S), rig.FovY);
            foreach (var part in TrackArt.Build(d.Layout, look)) r.Draw(part);
            var kind = CarArt.KindFor(t);
            foreach (var p in d.Poses) DrawCar(r, p, p.IsPace ? CarKind.Pace : kind);
            if (sky.Wet) r.Overlay(RainLayer.Streaks(), 0, 0, r.W, r.H, true);
            if (look.Broadcast) Layer(r);
            r.SavePng(file);
        }

        /// <summary>The broadcast layer as the engine draws it: scanlines 1:1, the vignette stretched, the LIVE bug at the top.</summary>
        public static void Layer(Raster r)
        {
            r.Overlay(Broadcast.Scanlines(), 0, 0, r.W, r.H, true);
            r.Overlay(Broadcast.Vignette(), 0, 0, r.W, r.H);
            var bug = Broadcast.LiveBug();
            int s = Math.Max(1, r.H / 480);
            r.Overlay(bug, r.W / 2 - bug.W * s / 2, 14 * s, bug.W * s, bug.H * s);
        }

        /// <summary>Draws one car the way CarRig builds it: wheels on the ground, the body on a pivot that rolls and pitches.</summary>
        public static void DrawCar(Raster r, CarPose p, CarKind kind)
        {
            var root = new P3(p.P.X * ArtMesh.S, p.Lift * ArtMesh.S, p.P.Z * ArtMesh.S);
            float cy = (float)Math.Cos(p.Yaw), sy = (float)Math.Sin(p.Yaw);
            P3 Yaw(P3 v) => new P3(v.X * cy + v.Z * sy, v.Y, -v.X * sy + v.Z * cy);
            float roll = (float)-p.Roll, pitch = (float)p.Pitch, cr = (float)Math.Cos(roll), sr = (float)Math.Sin(roll), cp = (float)Math.Cos(pitch), sp = (float)Math.Sin(pitch);
            P3 Sprung(P3 v)
            {
                // Unity Euler(pitch, 0, roll): roll about z first, then pitch about x
                var a = new P3(v.X * cr - v.Y * sr, v.X * sr + v.Y * cr, v.Z);
                return new P3(a.X, a.Y * cp - a.Z * sp, a.Y * sp + a.Z * cp);
            }
            float piv = CarArt.Pivot;
            var tint = p.Dnf ? new Rgb(0.45f, 0.47f, 0.52f) : (Rgb?)null;
            var body = new ArtPart("Body", CarArt.Body(kind), CarArt.Livery(p.Team, p.Number, kind, null, kind == CarKind.Pace));
            r.Draw(body, v => root + Yaw(Sprung(v - new P3(0f, piv, 0f)) + new P3(0f, piv, 0f)), n => Yaw(Sprung(n)), tint);
            foreach (var (at, rad, wid) in CarArt.Wheels(kind))
            {
                var wheel = new ArtPart("Wheel", CarArt.Wheel(rad, wid), CarArt.WheelTex);
                r.Draw(wheel, v => root + Yaw(v + at), Yaw);
            }
            if (kind == CarKind.Pace)
            {
                var bar = new ArtMesh();
                bar.Box(new P3(-CarArt.Wid * 0.2f, CarArt.RoofY(kind) + 0.12f, -CarArt.Len * 0.06f), new P3(CarArt.Wid * 0.35f, 0.22f, 0.4f), Rgb.Hex("#ffb000"));
                bar.Box(new P3(CarArt.Wid * 0.2f, CarArt.RoofY(kind) + 0.12f, -CarArt.Len * 0.06f), new P3(CarArt.Wid * 0.35f, 0.22f, 0.4f), Rgb.Hex("#ff6a00"));
                r.Draw(new ArtPart("Bar", bar, null, true), v => root + Yaw(Sprung(v - new P3(0f, piv, 0f)) + new P3(0f, piv, 0f)), n => Yaw(Sprung(n)));
            }
        }

        /// <summary>Three cars side by side from the right rear quarter, close enough to read the numbers and sponsors.</summary>
        static void Closeup(string file, int w, int h)
        {
            var r = new Raster(w, h, Rgb.Hex("#1c2f52"));
            var floor = new ArtMesh();
            floor.Quad(new P3(-60f, 0f, -40f), new P3(-60f, 0f, 40f), new P3(60f, 0f, 40f), new P3(60f, 0f, -40f), (0, 0), (0, 1), (1, 1), (1, 0), Rgb.Hex("#3c4256"));
            r.Camera(new P3(10f, 4.2f, -15f), new P3(0f, 0.6f, 0f), 42);
            r.Draw(new ArtPart("Floor", floor));
            var kinds = new[] { CarKind.Stock, CarKind.Late, CarKind.Kart };
            for (int i = 0; i < 3; i++)
                DrawCar(r, new CarPose { Team = new[] { 0, 6, 3 }[i], Number = new[] { 14, 19, 3 }[i], P = new Vec2((i - 1) * 6.5 / ArtMesh.S, (i - 1) * 2.0 / ArtMesh.S), Yaw = -0.35 }, kinds[i]);
            Layer(r);
            r.SavePng(file);
            Console.WriteLine($"wrote {file}");
        }

        static void Lineup(string file, int w, int h)
        {
            var look = Looks.Tv;
            var r = new Raster(w, h, Rgb.Hex("#1a2433"));
            var floor = new ArtMesh();
            var g = Rgb.Hex("#5a6070");
            floor.Quad(new P3(-60f, 0f, -40f), new P3(-60f, 0f, 40f), new P3(60f, 0f, 40f), new P3(60f, 0f, -40f), (0, 0), (0, 1), (1, 1), (1, 0), g);
            r.Camera(new P3(0f, 13f, -30f), new P3(0f, 0f, 2f), 34);
            r.Draw(new ArtPart("Floor", floor));
            // back row: ten stock cars angled toward the camera; middle row: ten late models; front row: ten karts
            var rows = new (CarKind kind, float z, float gap)[] { (CarKind.Stock, 9f, 6.2f), (CarKind.Late, 1f, 5.4f), (CarKind.Kart, -7f, 4.6f) };
            foreach (var (kind, z, gap) in rows)
                for (int i = 0; i < 10; i++)
                {
                    var p = new CarPose { Team = i, Number = new[] { 14, 8, 22, 3, 41, 7, 19, 55, 31, 99 }[i], P = new Vec2((i - 4.5) * gap / ArtMesh.S, z / ArtMesh.S), Yaw = Math.PI * 0.82 };
                    DrawCar(r, p, kind);
                }
            var pace = new CarPose { P = new Vec2(33 / ArtMesh.S, 9 / ArtMesh.S), Yaw = Math.PI * 0.82, IsPace = true };
            DrawCar(r, pace, CarKind.Pace);
            Layer(r);
            r.SavePng(file);
            Console.WriteLine($"wrote {file}");
        }
    }
}
