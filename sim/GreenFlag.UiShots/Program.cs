using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GreenFlag.Harness;
using GreenFlag.Presentation;
using GreenFlag.Sim;
using GreenFlag.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace GreenFlag.UiShots
{
    /// <summary>
    /// Looks at the Unity screens without Unity. The game's own screen code (Skin, PaintSurface, RaceHud, HandHud, CoachHud,
    /// MenuView) is compiled here against a small stand-in for UnityEngine and UI Toolkit (Shim/), driven by a headless race or
    /// career, and each frame is written as an HTML page: the element tree as divs (the browser's flexbox lays them out, as
    /// Yoga does in UI Toolkit), every painted mesh rasterised to a PNG, every label as text in the game's fonts, over the race
    /// art from the software renderer. `node sim/GreenFlag.UiShots/shoot.js dir` turns the pages into PNGs.
    /// <para>`hud [track] [seed] [outDir] [look]` race HUD moments; `menus [persona] [seed] [outDir]` the career screens.</para>
    /// </summary>
    public static class Program
    {
        const int W = 1920, H = 1080;

        public static int Main(string[] args)
        {
            string A(int i, string d) => args.Length > i ? args[i] : d;
            Resources.Root = Path.GetFullPath(Path.Combine(Repo(), "game/Assets/GreenFlag/Resources"));
            Screen.width = W; Screen.height = H;
            switch (A(0, "hud"))
            {
                case "hud": return Hud(A(1, "carver"), uint.Parse(A(2, "61")), A(3, "ui-shots"), A(4, "tv"));
                case "menus": return Menus(A(1, "drafter"), uint.Parse(A(2, "1")), A(3, "ui-shots"));
                default: Console.Error.WriteLine("usage: hud [track] [seed] [outDir] [tv|clean] | menus [persona] [seed] [outDir]"); return 2;
            }
        }

        static string Repo()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "game/Assets/GreenFlag"))) d = d.Parent;
            return d?.FullName ?? Directory.GetCurrentDirectory();
        }

        // ------------------------------------------------------------------ the race HUD

        static int Hud(string trackId, uint seed, string outDir, string look)
        {
            Directory.CreateDirectory(outDir);
            var t = Tracks.ById(trackId);
            var view = new RaceView { Look = look == "clean" ? Looks.Clean : Looks.Tv };
            view.Driver = new RaceDriver(PlayDesk.NewRace(t, seed, "drafter")) { SpeedIndex = 1 };
            view.Desk = new PlayDesk(view.Driver);
            view.HudInput = new HudInput(view.Desk, view.Layout);
            view.Pad = new PadInput(view.Desk, view.Layout, view.HudInput);
            var bot = new MousePlayer(view.Desk, view.Layout, view.Readouts, view.HudInput);
            var desk = view.Desk; var ro = view.Readouts;
            var want = new List<(string name, Func<bool> when)>
            {
                ("draw-beat", () => desk.BeatPaused && desk.Race.Hand.Count >= 5),
                ("card-picked", () => desk.Slowing && desk.Aim == null && desk.Drag == null && desk.Race.FocusMeter < 0.9),
                ("drag-play", () => desk.Drag != null && desk.Drag.On && desk.Drag.OverPlay),
                ("combo-live", () => desk.Race.Attempt != null && desk.Race.ComboLeft > 0),
                ("pit-stall", () => ro.Pit.Stop == PitGamePhase.Work && ro.Pit.Elapsed > ro.Pit.Total * 0.4),
                ("radio-call", () => ro.Radio.Risky),
                ("caution", () => ro.Pit.Caution && !ro.Pit.CallLocked),
                ("finish", () => desk.Race.Done),
            };
            var hud = new RaceHud(view);
            var hand = new HandHud(view);
            var got = new HashSet<string>();
            int shots = 0;
            for (int f = 0; f < 400000 && got.Count < want.Count; f++)
            {
                if (!desk.Race.Done)
                {
                    desk.Frame(1 / 30.0);
                    ro.Update(desk);
                    view.Layout.Update(W, H, desk, ro);
                    bot.Frame();
                    view.Layout.Update(W, H, desk, ro);
                }
                Time.time += 1 / 30f; Time.unscaledTime += 1 / 30f;
                foreach (var (name, when) in want)
                {
                    if (got.Contains(name) || !when()) continue;
                    got.Add(name);
                    Shot(view, hud, hand, Path.Combine(outDir, $"hud-{trackId}-{look}-{name}"));
                    shots++;
                    break;
                }
                if (desk.Race.Done) break;
            }
            Console.WriteLine($"wrote {shots} HUD pages to {outDir} ({string.Join(", ", got)})");
            return 0;
        }

        static void Shot(RaceView view, RaceHud hud, HandHud hand, string path)
        {
            var d = view.Driver;
            // the race art behind the HUD, from the race camera, as the engine draws it (software renderer)
            var sky = TrackSky.For(d.Race.Track, view.Look);
            var r = new Raster(W, H, sky.Sky);
            r.Light(sky);
            CarPose me = default;
            foreach (var p in d.Poses) if (p.IsMe) me = p;
            view.Rig.Cut();
            view.Rig.Update(d.Layout, me, d.Race.Phase, (double)W / H, 0);
            var eye = new P3(view.Rig.Eye.X * ArtMesh.S, view.Rig.Eye.Y * ArtMesh.S, view.Rig.Eye.Z * ArtMesh.S);
            var at = new P3(view.Rig.LookAt.X * ArtMesh.S, view.Rig.LookAt.Y * ArtMesh.S, view.Rig.LookAt.Z * ArtMesh.S);
            r.Camera(eye, at, view.Rig.FovY);
            foreach (var part in TrackArt.Build(d.Layout, view.Look)) r.Draw(part);
            var kind = CarArt.KindFor(d.Race.Track);
            foreach (var p in d.Poses) ArtShots.DrawCar(r, p, p.IsPace ? CarKind.Pace : kind);
            r.SavePng(path + "-bg.png");
            view.Cam = new Camera { Eye = new Vector3(eye.X, eye.Y, eye.Z), At = new Vector3(at.X, at.Y, at.Z), fieldOfView = (float)view.Rig.FovY, aspect = (float)W / H };

            var root = UiRoot.Document(null, "Race HUD", 10);
            var surface = new PaintSurface(root, true);
            surface.Begin();
            try { hud.Draw(); hand.Draw(); }
            finally { surface.End(); }
            var page = new Html(W, H).Page(Path.GetFileName(path), root, Path.GetFileName(path) + "-bg.png");
            File.WriteAllText(path + ".html", page);
        }

        // ------------------------------------------------------------------ the career menus

        static int Menus(string persona, uint seed, string outDir)
        {
            Directory.CreateDirectory(outDir);
            var slots = new SaveSlots(new MemorySaveStore()) { Now = () => new DateTime(2026, 10, 28, 12, 0, 0, DateTimeKind.Utc), Build = "shots" };
            MenuBot.Run(new CareerMenu(slots) { PickPersona = "brawler", NewSeed = seed + 1, PickSlot = 2 }, 2);
            slots.Now = () => new DateTime(2026, 10, 28, 13, 5, 0, DateTimeKind.Utc);
            var m = new CareerMenu(slots) { PickPersona = persona, NewSeed = seed };
            var flow = new CareerFlow { Menu = m };
            int n = 0;
            void Shot(string name)
            {
                var root = UiRoot.Document(null, "Menus", 0);
                var mv = new MenuView(flow, root);
                mv.Frame();
                File.WriteAllText(Path.Combine(outDir, $"menu-{++n:00}-{name}.html"), new Html(W, H).Page(name, root));
            }
            Shot("title");
            m.Press("title.start");
            Shot("garage-sponsor");
            m.Press("sponsor:" + m.Career.SponsorOffers[0].Id);
            Shot("garage");
            m.Press("deck");
            m.Career.Collection.AddRange(new[] { "slingshot", "bump_run", "high_line" });
            Shot("deck-builder");
            m.Press("deck.done");
            m.Press("go");
            Shot("quali-pick");
            m.Press("quali.skip");
            Shot("quali-results");
            m.Press("quali.race");
            var take = m.TakeRace();
            if (take != null)
            {
                var (desk, _) = MousePlayer.Play(new Race(take));
                m.RaceFinished(desk.Race);
                Shot("reward");
                var R = m.Career.Reward;
                m.Press("reward.card:" + R.Cards[0]);
                m.Press("reward.go");
            }
            Shot("garage-2");
            if (m.Career.Event != null) { m.Press("ev.open"); Shot("event"); var opt = m.Career.EventRound().Opts.First(o => !o.Auto); m.Press("ev.opt:" + opt.Id); Shot("event-roll"); m.Press("ev.next"); }
            m.Press("crew");
            Shot("crew-hq");
            m.Press("crew.back");
            m.Press("drv");
            Shot("driver-sheet");
            m.Press("drv.back");
            m.Press("quit");
            m.BroadcastOn = false;
            Shot("title-clean");
            m.BroadcastOn = true;
            Console.WriteLine($"wrote {n} menu pages to {outDir}");
            return 0;
        }
    }
}
