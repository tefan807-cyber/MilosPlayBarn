using System;
using UnityEngine;

namespace PlayBarn
{
    public enum GameMode { Title, Playing, Paused, Caught, Dead, ShiftClear, ShiftEnded }

    [DefaultExecutionOrder(-150)]
    public sealed class BarnGame : MonoBehaviour
    {
        public const int LastNight = 1;
        public GameMode Mode { get; private set; }
        public bool IsPlaying => Mode == GameMode.Playing;
        public int Night { get; private set; } = 1;
        public SaveGame Save { get; private set; }
        public FirstPerson Player { get; private set; }
        public Building World { get; private set; }
        public BarnAudio Audio { get; private set; }
        public NoiseSystem Noise { get; private set; }
        public Throwables Tools { get; private set; }
        public ObjectiveTracker Objectives { get; private set; }
        public string Message => Time.unscaledTime < messageUntil ? message : string.Empty;
        public float ScareProgress => Mathf.Clamp01((Time.unscaledTime - scareStart) / 1.12f);
        public string ReportLine { get; private set; }
        public Mascot? LastMascot { get; private set; }
        public bool IsSmokeTest { get; private set; }

        private BarnArt art;
        private BarnUI ui;
        private AudioSource roomtone;
        private Transform scareRoot;
        private MascotRig scareRig;
        private string message;
        private float messageUntil;
        private float scareStart;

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
            art = new BarnArt();
            gameObject.AddComponent<BarnLook>().Install();
            Audio = new BarnAudio(transform, Save.settings);
            roomtone = Audio.NewSource("Air conditioning", false);
            Audio.Configure(roomtone, "roomtone", 0.25f, true, true);
            ui = gameObject.AddComponent<BarnUI>();
            ui.Install(this, art);
            ApplySettings();
            ReturnToTitle();
            if (IsSmokeTest)
                gameObject.AddComponent<ShiftVerification>().Install(this);
        }

        private void Update()
        {
            if (Mode == GameMode.Caught)
            {
                AdvanceScare();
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

            if (IsPlaying && Input.GetKeyDown(KeyCode.Tab))
                ui.ToggleClipboard();

            if (ui.SubpageOpen || !Input.GetKeyDown(KeyCode.Return))
                return;
            if (Mode == GameMode.Title)
                StartNight(Mathf.Min(Save.unlockedNight, LastNight));
            else if (Mode == GameMode.Dead || Mode == GameMode.ShiftEnded)
                StartNight(Night);
            else if (Mode == GameMode.ShiftClear)
                ReturnToTitle();
        }

        public void StartNight(int night)
        {
            Night = Mathf.Clamp(night, 1, Mathf.Min(LastNight, Save.unlockedNight));
            SetMode(GameMode.Playing);
            CreateShift();
            foreach (MascotPatrol route in MascotPatrol.Arcade())
            {
                Transform node = BarnArt.Node(route.Id.ToString(), World.Root, route.Stops[0]);
                var animatronic = node.gameObject.AddComponent<Animatronic>();
                if (animatronic.Install(World, route, 1))
                    animatronic.EnableTorch(true);
            }
            foreach (PowerCircuit circuit in World.Power)
                circuit.StartSpeakers();
            Say("shift.intro", 6.8f);
        }

        public void ReturnToTitle()
        {
            Night = 1;
            SetMode(GameMode.Title);
            CreateShift();
            Transform titleModel = BarnArt.Node("Title display", World.Root, new Vector3(7.07f, 0.19f, 19.73f), 185f);
            var rig = new MascotRig(art, titleModel, Mascot.Barnaby);
            rig.Motion(0, 12, false, 0.1f);
            Transform camera = Player.View.transform;
            camera.SetPositionAndRotation(ArcadeFloor.TitleCamera,
                Quaternion.LookRotation(ArcadeFloor.TitleFocus - ArcadeFloor.TitleCamera));
            CameraPractical(camera, World.Root, BarnArt.Color(0xeab07b), 10, 2.1f, 52);
        }

        private void CreateShift()
        {
            var shiftTimer = System.Diagnostics.Stopwatch.StartNew();
            if (World != null)
                World.Dispose();
            if (scareRoot != null)
                Destroy(scareRoot.gameObject);
            scareRoot = null;
            scareRig = null;
            Audio.StopEffects();
            if (!roomtone.isPlaying)
                roomtone.Play();
            LastMascot = null;
            ReportLine = string.Empty;
            messageUntil = 0;

            Noise = new NoiseSystem();
            Objectives = new ObjectiveTracker();
            Objectives.Collected += OnEvidence;
            World = new Building(this, art);
            new ArcadeFloor(World).Construct();
            World.Finish(Night);

            Transform node = BarnArt.Node("Watchman", World.Root, ArcadeFloor.Start);
            Player = node.gameObject.AddComponent<FirstPerson>();
            Player.Install(this, ArcadeFloor.Start, 0);
            Tools = new Throwables(this, art, World.Root, 3, 1);
            ApplySettings();
            Debug.Log($"SHIFT_BUILD_MS {shiftTimer.ElapsedMilliseconds}");
        }

        private void OnEvidence(Evidence found)
        {
            string beat = "beat." + Night + "." + found;
            if (found == Evidence.Tape)
            {
                Save.UnlockTape(Night);
                Store();
            }

            if (Objectives.Complete)
            {
                ReportLine = Words.Get(beat);
                Save.ClearNight(Night, LastNight);
                Store();
                FinishShift(true);
            }
            else
                Say(beat, 4.8f);
        }

        public void EndFromExit()
        {
            if (IsPlaying)
                FinishShift(Objectives.Complete);
        }

        private void FinishShift(bool complete)
        {
            Player.Torch.Extinguish();
            SetMode(complete ? GameMode.ShiftClear : GameMode.ShiftEnded);
        }

        public void Caught(Animatronic mascot)
        {
            if (!IsPlaying)
                return;

            LastMascot = mascot.Id;
            Player.Torch.Extinguish();
            SetMode(GameMode.Caught);
            scareStart = Time.unscaledTime;
            scareRoot = BarnArt.Node("Scare insert", transform, new Vector3(76, 12, -22));
            Transform camera = Player.View.transform;
            camera.SetPositionAndRotation(scareRoot.position + Vector3.up * 2.12f, Quaternion.identity);
            Transform figure = BarnArt.Node("Close view", scareRoot, Vector3.forward * 2.8f, 180);
            scareRig = new MascotRig(art, figure, mascot.Id);
            CameraPractical(camera, scareRoot, BarnArt.Color(0xeccab6), 5, 6.25f, 66);
            Audio.StopEffects();
            Audio.Play("stinger", camera.position, 0.86f, 1, false);
        }

        private void AdvanceScare()
        {
            float at = ScareProgress;
            float reach = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.10f, 0.57f, at));
            scareRig.Root.localPosition = new Vector3(Mathf.Sin(at * 41) * 0.027f, 0, Mathf.Lerp(2.82f, 0.97f, reach));
            scareRig.Lunge(reach);
            if (at >= 1)
                SetMode(GameMode.Dead);
        }

        private static void CameraPractical(Transform camera, Transform parent, Color color,
            float range, float intensity, float angle)
        {
            Transform source = BarnArt.Node("Camera practical", parent, parent.InverseTransformPoint(camera.position));
            source.rotation = camera.rotation;
            Light light = source.gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.55f;
            light.shadows = LightShadows.None;
        }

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
            roomtone.volume = Save.settings.music * 0.25f;
            if (World == null)
                return;
            foreach (PowerCircuit circuit in World.Power)
                circuit.Refresh();
            World.Deck.Refresh();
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
            bool capture = mode == GameMode.Playing || mode == GameMode.Caught;
            Time.timeScale = mode == GameMode.Paused || mode == GameMode.Dead ||
                mode == GameMode.ShiftClear || mode == GameMode.ShiftEnded ? 0 : 1;
            AudioListener.pause = Time.timeScale == 0;
            Cursor.lockState = capture && !IsSmokeTest ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture || IsSmokeTest;
            ui.ResetPages();
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && IsPlaying && !IsSmokeTest)
                Pause();
        }

        private void OnApplicationQuit() => Store();

        private void OnDestroy()
        {
            if (World != null)
                World.Dispose();
            art?.Dispose();
            Time.timeScale = 1;
            AudioListener.pause = false;
        }
    }
}
