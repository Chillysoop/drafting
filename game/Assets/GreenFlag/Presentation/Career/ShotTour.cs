using System.Collections;
using System.Collections.Generic;
using System.IO;
using GreenFlag.View;
using UnityEngine;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// A screenshot tour for checking the look without a person at the keyboard: start the player with
    /// <c>-gfshots &lt;folder&gt;</c> (and e.g. <c>-screen-width 1920 -screen-height 1080 -screen-fullscreen 0</c>) and it
    /// plays a fresh career with MenuBot, saving a PNG of each menu screen the first time it shows, of qualifying, of a draw
    /// beat with a card's tooltip and the controller focus, of the race at speed and of the flag, then of the screens after
    /// the race, and quits. Saves go to a throwaway folder so a real career is never touched.
    /// </summary>
    public sealed class ShotTour : MonoBehaviour
    {
        string dir;
        CareerFlow flow;
        readonly HashSet<CareerScreen> seen = new HashSet<CareerScreen>();
        int n;

        /// <summary>The folder after -gfshots on the command line, or null.</summary>
        public static string Folder()
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-gfshots") return a[i + 1];
            return null;
        }

        public void Begin(CareerFlow f, string folder)
        {
            flow = f;
            dir = folder;
            Directory.CreateDirectory(dir);
            StartCoroutine(Tour());
        }

        IEnumerator Shot(string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(dir, $"{++n:00}-{name}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[GreenFlag] shot " + path);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        IEnumerator Tour()
        {
            var bot = new MenuBot();
            yield return new WaitForSecondsRealtime(1.5f);
            int races = 0;
            float started = Time.realtimeSinceStartup;
            while (races < 1 || seen.Count < 8)
            {
                if (Time.realtimeSinceStartup - started > 600) break;
                var m = flow.Menu;
                var race = flow.RaceInProgress;
                if (race != null)
                {
                    yield return RaceShots(race);
                    races++;
                    yield return new WaitForSecondsRealtime(1f);
                    continue;
                }
                if (!seen.Contains(m.Screen))
                {
                    seen.Add(m.Screen);
                    // qualifying runs on its own for a moment (no brake) so the needle and the map are mid-run
                    yield return new WaitForSecondsRealtime(m.Screen == CareerScreen.QualiRun ? 2.5f : 0.4f);
                    yield return Shot(m.Screen.ToString().ToLowerInvariant());
                    if (m.Screen == CareerScreen.Garage) { flow.PadActive = true; flow.Focus.Id = null; flow.Focus.Current(m.Page()); yield return Shot("garage-focus"); flow.PadActive = false; }
                }
                if (races >= 1 && m.Screen == CareerScreen.Garage) break;
                if (!bot.Step(m)) { yield return null; continue; }
                yield return new WaitForSecondsRealtime(0.15f);
            }
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log("[GreenFlag] shot tour done: " + n + " shots in " + dir);
            Application.Quit();
        }

        IEnumerator RaceShots(RaceView v)
        {
            while (v.Desk == null) yield return null;
            var d = v.Driver;
            v.Autoplay = true;
            d.SpeedIndex = 2;
            float t0 = Time.realtimeSinceStartup;
            // a draw beat a little way in: stop the bot, show a card's tooltip and the controller focus ring
            while (!(v.Desk.BeatPaused && d.Race.T > 25) && Time.realtimeSinceStartup - t0 < 120) yield return null;
            v.Autoplay = false;
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("race-beat");
            if (v.Desk.Cards.Count > 1)
            {
                if (v.Pad != null) v.Pad.Active = true;
                v.Desk.Hover = v.Desk.Cards[1].Uid;
                yield return Shot("race-tooltip");
                if (v.Pad != null) v.Pad.Active = false;
                v.Desk.Hover = null;
            }
            v.Autoplay = true;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15) yield return null;
            yield return Shot("race-green");
            d.Finish();
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("race-flag");
            v.FinishOrRestart();
            while (flow.RaceInProgress != null) yield return null;
        }
    }
}
