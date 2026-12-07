using System;
using UnityEngine;

namespace PlayBarn
{
    public enum GameMode { Title, Lore, Playing, Paused, Caught, Dead, ShiftClear, ShiftEnded }

    [DefaultExecutionOrder(-150)]
    public sealed class BarnGame : MonoBehaviour
    {
        public const int LastNight = 1;
        public GameMode Mode { get; private set; }
        public bool IsPlaying => Mode == GameMode.Playing;
        public bool IsBarnArcade { get; private set; }
        public int EvidenceSlot => IsBarnArcade ? 2 : Night;
        internal string ClipboardFooter => !IsBarnArcade && Objectives.Complete
            ? World.Deck.Reel.Ready ? "reel.arcade_label" : "reel.clipboard"
            : "clipboard.footer";
        private BarnArcadeLevel arcade;
        public int Night { get; private set; } = 1;
        public SaveGame Save { get; private set; }
        public FirstPerson Player { get; private set; }
        public Building World { get; private set; }
        public BarnAudio Audio { get; private set; }
        public NoiseSystem Noise { get; private set; }
        public Throwables Tools { get; private set; }
        public ObjectiveTracker Objectives { get; private set; }
        public string Message => Time.unscaledTime < messageUntil ? message : string.Empty;
        public float ScareProgress => pipScare != null ? pipScare.Progress : scare?.Progress ?? 0;
        public float ScareFade { get; internal set; }
        public string ReportLine { get; private set; }
        public Mascot? LastMascot { get; private set; }
        public bool IsSmokeTest { get; private set; }
        internal ControlBindings Controls { get; private set; }
        internal LoreCard Lore { get; private set; }

        private BarnArt art;
        private BarnUI ui;
        private AudioSource roomtone;
        internal ShiftAmbience Ambience { get; private set; }
        internal ListeningFocus Listening { get; private set; }
        private ScareSequence scare;
        private PipSpecialJumpscare pipScare;
        private TitleVista title;
        private string message;
        private float messageUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "PlayBarn")
                return;

            var runtime = new GameObject("Play Barn game");
            runtime.AddComponent<BarnGame>();
        }

        private void Awake()
        {
            IsSmokeTest = Array.IndexOf(Environment.GetCommandLineArgs(), "-barnSmokeTest") >= 0;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Save = IsSmokeTest ? new SaveGame() : SaveGame.Load();
            Controls = new ControlBindings(IsSmokeTest ? null : "playbarn.controls.");
            art = new BarnArt();
            gameObject.AddComponent<BarnLook>().Install();
            Audio = new BarnAudio(transform, Save.settings);
            roomtone = Audio.NewSource("Air conditioning", true);
            roomtone.minDistance = 6f;
            roomtone.maxDistance = 65f;
            Audio.Configure(roomtone, "roomtone", 0.25f, true, true);
            ui = gameObject.AddComponent<BarnUI>();
            ui.Install(this, art);
            Lore = new LoreCard(transform, !IsSmokeTest);
            ApplySettings();
            ReturnToTitle();
            if (IsSmokeTest)
                gameObject.AddComponent<ShiftVerification>().Install(this);
        }

        private void Update()
        {
            Lore.Tick(Time.unscaledTime);
            if (Lore.Visible)
                return;
            if (Mode == GameMode.Title)
                title.Frame(Time.unscaledTime);

            if (Mode == GameMode.Caught)
            {
                if (scare != null && scare.Tick(Time.unscaledTime))
                    FinishCapture();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsPlaying)
                    Pause();
                else if (ui.GoBack())
                    Store();
                else if (Mode == GameMode.Paused)
                    Resume();
                return;
            }

            if (IsPlaying)
            {
                Listening.Tick(Time.time);
                Ambience.Tick(Time.time);
                // The window system can release the lock without a game mode change.
                if (!IsSmokeTest && Application.isFocused && Cursor.lockState != CursorLockMode.Locked)
                    UpdateCursor();
                if (Controls.Pressed(WatchAction.Clipboard))
                    ui.ToggleClipboard();
            }

            if (ui.SubpageOpen || !Input.GetKeyDown(KeyCode.Return))
                return;
            if (Mode == GameMode.Title)
                PlayFromTitle(false);
            else if (Mode == GameMode.Dead || Mode == GameMode.ShiftEnded)
                Retry();
            else if (Mode == GameMode.ShiftClear)
                ReturnToTitle();
        }

        internal void PlayFromTitle(bool barnArcade)
        {
            if (Mode != GameMode.Title || barnArcade && !Save.ArcadeReelUnlocked)
                return;
            SetMode(GameMode.Lore);
            Lore.Show(Time.unscaledTime, () => StartShift(Save.unlockedNight, barnArcade));
        }

        public void StartNight(int night) => StartShift(night, false);

        public void StartBarnArcade() => StartShift(1, true);

        public void Retry() => StartShift(Night, IsBarnArcade);

        private void StartShift(int night, bool barnArcade)
        {
            IsBarnArcade = barnArcade;
            Night = Mathf.Clamp(night, 1, Mathf.Min(LastNight, Save.unlockedNight));
            SetMode(GameMode.Playing);
            CreateShift();
            foreach (MascotPatrol route in arcade != null ? arcade.Patrols() : MascotPatrol.Arcade())
            {
                Transform node = BarnArt.Node(route.Id.ToString(), World.Root, route.Stops[0]);
                var animatronic = node.gameObject.AddComponent<Animatronic>();
                if (animatronic.Install(World, route, 1))
                    animatronic.EnableTorch(true);
            }
            Ambience = new ShiftAmbience(this, roomtone, barnArcade);
            foreach (PowerCircuit circuit in World.Power)
                circuit.StartSpeakers();
            Say(IsBarnArcade ? "arcade.intro" : "shift.intro", 6.8f);
        }

        public void ReturnToTitle()
        {
            Night = 1;
            IsBarnArcade = false;
            SetMode(GameMode.Title);
            CreateShift();
            title = new TitleVista(World, Player.View);
        }

        private void CreateShift()
        {
            var shiftTimer = System.Diagnostics.Stopwatch.StartNew();
            if (World != null)
                World.Dispose();
            scare?.Dispose();
            scare = null;
            pipScare = null;
            title = null;
            ScareFade = 0;
            Audio.StopEffects();
            Ambience = null;
            Listening = new ListeningFocus(this);
            roomtone.Stop();
            roomtone.transform.position = IsBarnArcade ? new Vector3(0, 2.9f, -14) : new Vector3(7, 2.6f, 7);
            BarnAudio.PlayConfigured(roomtone);
            LastMascot = null;
            ReportLine = string.Empty;
            messageUntil = 0;

            Noise = new NoiseSystem();
            Objectives = new ObjectiveTracker();
            Objectives.Collected += OnEvidence;
            World = new Building(this, art);
            var geometryTimer = System.Diagnostics.Stopwatch.StartNew();
            arcade = IsBarnArcade ? new BarnArcadeLevel(World) : null;
            if (arcade == null)
            {
                new ArcadeFloor(World).Construct();
                new BarnWings(World).Construct();
            }
            Debug.Log($"GEOMETRY_MS {geometryTimer.ElapsedMilliseconds}");
            World.Finish(EvidenceSlot);

            Vector3 spawn = arcade?.Spawn ?? ArcadeFloor.Start;
            Transform node = BarnArt.Node("Watchman", World.Root, spawn);
            Player = node.gameObject.AddComponent<FirstPerson>();
            Player.Install(this, spawn, arcade?.SpawnYaw ?? 0);
            Tools = new Throwables(this, art, World.Root, 3, 3);
            ApplySettings();
            Debug.Log($"SHIFT_BUILD_MS {shiftTimer.ElapsedMilliseconds}");
        }

        private void OnEvidence(Evidence found)
        {
            string beat = "beat." + EvidenceSlot + "." + found;
            Save.FileEvidence(EvidenceSlot, found);
            if (found == Evidence.Tape)
                Save.UnlockTape(EvidenceSlot);

            if (!Objectives.Complete)
                Say(beat, 4.8f);
            else if (IsBarnArcade)
            {
                ReportLine = Words.Get(beat);
                Save.ClearNight(EvidenceSlot, LastNight);
                FinishShift(true);
            }
            else
            {
                ui.SetClipboard(true);
                Say(beat, 4.8f);
            }

            Store();
        }

        public void EndFromExit()
        {
            if (!IsPlaying)
                return;
            if (!IsBarnArcade && Objectives.Complete)
                Say(World.Deck.Reel.Ready ? "reel.breaker_hint" : "reel.return_office", 4f);
            else
                FinishShift(Objectives.Complete);
        }

        internal void BeginReelReview() => ui.SetClipboard(false);

        internal void ReelFiled()
        {
            World.ArcadeAccess.SetReelReady();
            ui.SetClipboard(true);
            Say("reel.breaker_hint", 6f);
        }

        internal bool TryEnterArcade(BreakerBox source)
        {
            if (!IsPlaying || IsBarnArcade || source != World.ArcadeAccess || !Objectives.Complete || !World.Deck.Reel.Ready)
                return false;

            Save.ClearNight(Night, LastNight);
            Store();
            StartBarnArcade();
            Audio.Play("switch", Player.Eyes, 0.65f);
            return true;
        }

        private void FinishShift(bool complete)
        {
            Player.Torch.Extinguish();
            Player.Video.Stop();
            Listening.Stop();
            SetMode(complete ? GameMode.ShiftClear : GameMode.ShiftEnded);
        }

        public void Caught(Animatronic mascot)
        {
            if (!IsPlaying)
                return;

            LastMascot = mascot.Id;
            Player.Torch.Extinguish();
            Player.Video.Stop();
            Listening.Stop();
            SetMode(GameMode.Caught);
            foreach (Animatronic actor in World.Root.GetComponentsInChildren<Animatronic>(true))
                if (actor != mascot || mascot.Id == Mascot.Pip)
                    actor.Voice?.Silence();

            if (mascot.Id == Mascot.Pip)
            {
                Audio.StopEffects();
                pipScare = PipCapture.Begin(this, mascot);
            }
            else
                scare = ScareSequence.Begin(this, mascot);
        }

        internal void FinishCapture() => SetMode(GameMode.Dead);

        public void Pause()
        {
            if (IsPlaying)
                SetMode(GameMode.Paused);
        }

        public void Resume()
        {
            if (Mode == GameMode.Paused)
                SetMode(GameMode.Playing);
        }

        public void Say(string key, float seconds)
        {
            message = Words.Get(key);
            messageUntil = Time.unscaledTime + seconds;
        }

        public void ApplySettings()
        {
            var preferred = Save.settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (!Application.isEditor && Screen.fullScreenMode != preferred)
                Screen.fullScreenMode = preferred;
            Audio.Refresh();
            RefreshMusic();
            if (World != null)
                World.Deck.Refresh();
        }

        internal void RefreshMusic()
        {
            Audio.MusicScale = Listening?.MusicGain ?? 1f;
            roomtone.volume = Save.settings.music * 0.25f * Audio.MusicScale;
            if (World == null)
                return;
            foreach (PowerCircuit circuit in World.Power)
                circuit.Refresh();
        }

        public void Store()
        {
            if (!IsSmokeTest)
                Save.Write();
        }

        public void Quit()
        {
            Store();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetMode(GameMode mode)
        {
            Mode = mode;
            Time.timeScale = mode == GameMode.Lore || mode == GameMode.Paused || mode == GameMode.Dead ||
                mode == GameMode.ShiftClear || mode == GameMode.ShiftEnded ? 0 : 1;
            AudioListener.pause = Time.timeScale == 0;
            UpdateCursor();
            ui.ResetPages();
        }

        private void UpdateCursor()
        {
            bool capture = !IsSmokeTest && Application.isFocused && (IsPlaying || Mode == GameMode.Caught);
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && IsPlaying && !IsSmokeTest)
                Pause();
            else
                UpdateCursor();
        }

        private void OnApplicationQuit() => Store();

        private void OnDestroy()
        {
            if (World != null)
                World.Dispose();
            scare?.Dispose();
            Lore?.Dispose();
            art?.Dispose();
            Time.timeScale = 1;
            AudioListener.pause = false;
        }
    }
}
