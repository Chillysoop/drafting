using System.IO;
using GreenFlag.Sim;
using GreenFlag.View;
using UnityEngine;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// The career scene's one script (roadmap step 34): the menus between races and the race itself, in a loop. It draws the
    /// engine-free CareerMenu pages (title, garage with the shop, parts and tune, the race deck builder, the reward screen) with
    /// MenuView (UI Toolkit, board Q174). Go racing builds a RaceView for the career's next race; at the flag Enter or A brings the race back here for
    /// the payout and the reward screen, and the race view is torn down. Mouse, keyboard (arrows, Enter, Esc) and controller
    /// (d-pad or stick, A, B) all work in the menus.
    /// Saves (step 35): three slots under persistentDataPath/saves. The menu writes a checkpoint when you go racing, at the
    /// results, on every reward-screen press and when you leave the deck builder; anything else is flushed when the game is
    /// paused, loses focus or quits. Quitting mid-race resumes in the garage before that race.
    /// The race weekend (step 37): Go racing opens qualifying; during the timed run this ticks the run every frame with brake
    /// held from Space or Enter, the controller's A or the BRAKE button (QualiHud draws it), and its grid screen starts the race.
    /// </summary>
    /// <summary>First-time tips seen, tips off and tutorial done (board Q162), kept in PlayerPrefs like the slice's localStorage.</summary>
    public sealed class PrefsTipStore : TextTipStore
    {
        const string Key = "gfd-tips-seen";
        public PrefsTipStore() : base(PlayerPrefs.GetString(Key, "")) { }
        protected override void Changed() { PlayerPrefs.SetString(Key, Text); PlayerPrefs.Save(); }
    }

    public sealed class CareerFlow : MonoBehaviour
    {
        [Tooltip("0 = a new random career seed each run.")]
        public int seed;

        public CareerMenu Menu { get; private set; }
        public MenuFocus Focus { get; } = new MenuFocus();
        /// <summary>The controller or the arrow keys moved last (draw the focus ring); the mouse hides it again.</summary>
        public bool PadActive;
        public PadStyle PadStyle = PadStyle.Xbox;

        RaceView view;
        /// <summary>The tips store: a screenshot tour (-gfshots) keeps its own in memory so it never marks the player's tips.</summary>
        ITipStore tips;
        MenuView menus;
        QualiHud quali;
        PaintSurface qualiSurface;
        System.Action<UiEvent> onQualiUi;
        bool padBrake;
        readonly PadReader padReader = new PadReader();
        System.Action<PadStyle, PadButton, bool> onPad;
        Camera cam;

        void Awake()
        {
            var store = SaveStore();
            Menu = store != null ? new CareerMenu(new SaveSlots(store) { Build = Application.version }) : new CareerMenu();
            tips = ShotTour.Folder() != null ? new TextTipStore("_off") : (ITipStore)new PrefsTipStore();
            Menu.Tips = tips;
            Menu.BroadcastOn = RaceView.BroadcastSetting;
            Menu.BroadcastChanged = on => RaceView.BroadcastSetting = on;
        }

        /// <summary>Where saves live on this platform, or null to play without saving.</summary>
        static ISaveStore SaveStore()
        {
#if UNITY_SWITCH && !UNITY_EDITOR
            // The Switch needs the NintendoSDK save-data mount and a commit after each write; that store comes with the
            // Switch developer account (roadmap step 14). Until then a Switch build plays without saving.
            Debug.LogWarning("Green Flag Deck: no Switch save store yet, playing without saves");
            return null;
#else
            // a screenshot tour (-gfshots) keeps its saves in its own folder, away from real careers
            string shots = ShotTour.Folder();
            return new FileSaveStore(Path.Combine(shots ?? Application.persistentDataPath, "saves"));
#endif
        }

        void OnApplicationPause(bool paused) { if (paused) Menu?.Flush(); }
        void OnApplicationFocus(bool focused) { if (!focused) Menu?.Flush(); }
        void OnApplicationQuit() => Menu?.Flush();

        void Start()
        {
            Menu.NewSeed = seed != 0 ? (uint)seed : (uint)Random.Range(1, int.MaxValue);
            // board Q174: the menus and the qualifying run are UI Toolkit (one document; the race brings its own)
            var ui = UiRoot.Document(transform, "Menus", 0);
            menus = new MenuView(this, ui);
            quali = new QualiHud(this);
            qualiSurface = new PaintSurface(ui, true) { Visible = false };
            onQualiUi = e => quali.Input(e);
            onPad = OnPad;
            cam = Camera.main;
            if (cam == null) cam = new GameObject("Main Camera", typeof(Camera)) { tag = "MainCamera" }.GetComponent<Camera>();
            MenuCamera();
            string shots = ShotTour.Folder();
            if (shots != null) gameObject.AddComponent<ShotTour>().Begin(this, shots);
        }

        /// <summary>The race view while a career race runs, else null.</summary>
        public RaceView RaceInProgress => view;

        void MenuCamera()
        {
            cam.targetTexture = null;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.05f, 0.094f);
        }

        void Update()
        {
            if (view != null) { menus.Visible = false; qualiSurface.Visible = false; return; } // the race view runs the race and reads the pad itself
            var setup = Menu.TakeRace();
            if (setup != null) { StartRace(setup); return; }
            if (Menu.TakeTutorial()) { StartTutorial(); return; }
            padReader.Read(onPad, Time.unscaledDeltaTime);
            if (Menu.Screen == CareerScreen.QualiRun) Menu.QualiTick(Time.unscaledDeltaTime, quali.MouseHeld || quali.KeyHeld || padBrake);
            else { padBrake = false; quali.MouseHeld = quali.KeyHeld = false; }
        }

        void StartRace(RaceSetup setup)
        {
            var race = new Race(setup);
            var go = new GameObject("RaceView");
            view = go.AddComponent<RaceView>();
            view.persona = Menu.Career.Persona;
            view.RaceSource = () => race;
            view.Coach = new FirstTips(tips);
            view.Finished = OnFinished;
        }

        /// <summary>The first-lap tutorial (boards Q154/Q155 in Unity): a kart practice race at Pinewood with the coach over it.
        /// It never touches a career or a save; leaving it (or Enter at the flag) comes back to the title.</summary>
        void StartTutorial()
        {
            var race = KartTutorial.NewRace((uint)Random.Range(1, 100000));
            var go = new GameObject("RaceView");
            view = go.AddComponent<RaceView>();
            view.persona = KartTutorial.Persona;
            view.trackId = KartTutorial.Track;
            view.RaceSource = () => race;
            view.Coach = new KartTutorial(tips);
            view.Finished = OnFinished;
        }

        void OnFinished(Race race)
        {
            if (view == null) return;
            if (view.Tutorial) Menu.Toast = tips.TutorialDone ? "Tutorial done. Pick a persona and start your career." : "Left the tutorial. You can replay it from here any time.";
            else Menu.RaceFinished(race);
            Destroy(view.gameObject);
            view = null;
            Focus.Id = null;
            MenuCamera();
        }

        /// <summary>A controller button or a menu key.</summary>
        public void OnPad(PadStyle style, PadButton b, bool down)
        {
            if (view != null) return;
            // qualifying: A is the brake, held and let go; B gives up
            if (Menu.Screen == CareerScreen.QualiRun)
            {
                PadStyle = style;
                if (b == PadButton.Confirm) { padBrake = down; PadActive = true; }
                else if (b == PadButton.Back && down) Click("quali.giveup");
                return;
            }
            if (!down) return;
            PadStyle = style;
            PadActive = true;
            var page = Menu.Page();
            switch (b)
            {
                case PadButton.Up: case PadButton.Left: Focus.Move(page, -1); break;
                case PadButton.Down: case PadButton.Right: Focus.Move(page, 1); break;
                case PadButton.Confirm: Focus.Confirm(Menu); break;
                case PadButton.Back: Focus.Back(Menu); break;
            }
        }

        public void Click(string id)
        {
            PadActive = false;
            Focus.Id = id;
            Menu.Press(id);
        }

        /// <summary>The menus' frame (board Q174: this was OnGUI): the qualifying run paints itself, the menu page updates its
        /// elements in place.</summary>
        void LateUpdate()
        {
            if (menus == null || view != null) return;
            bool run = Menu.Screen == CareerScreen.QualiRun;
            menus.Visible = !run;
            qualiSurface.Visible = run;
            if (run)
            {
                qualiSurface.Dispatch(onQualiUi);
                qualiSurface.Begin();
                try { quali.Draw(); }
                finally { qualiSurface.End(); }
            }
            else menus.Frame();
        }
    }
}
