using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlayBarn
{
    public enum GameMode { Title, Lore, Playing, Paused, Caught, Dead, ShiftClear, ShiftEnded, OpeningAdvert }

    [DefaultExecutionOrder(-150)]
    public sealed partial class BarnGame : MonoBehaviour
    {
        public const int LastNight = 1;
        public GameMode Mode { get; private set; }
        public bool IsPlaying => Mode == GameMode.Playing && !TestPanelOpen;
        public bool IsBarnArcade => IsArcadeWing(Player != null ? Player.transform.position : Vector3.zero);
        public int EvidenceSlot => IsBarnArcade ? 2 : Night;
        internal bool IsAnnex => IsBarnArcade && World.Annex != null;
        internal bool IsArcadeWing(Vector3 position) => standaloneArcade || World?.Annex?.Contains(position) == true;
        internal string ClipboardFooter => !IsBarnArcade && Objectives.Complete
            ? World.Deck.Reel.Ready || World.Annex?.Open == true ? "reel.arcade_label" : "reel.clipboard"
            : "clipboard.footer";
        private BarnArcadeLevel arcade;
        private bool standaloneArcade;
        public int Night { get; private set; } = 1;
        public SaveGame Save { get; private set; }
        public FirstPerson Player { get; private set; }
        public Building World { get; private set; }
        public BarnAudio Audio { get; private set; }
        internal ArcadeVoiceDirector ArcadeVoices { get; private set; }
        private int officeTeaching;
        public NoiseSystem Noise { get; private set; }
        public Throwables Tools { get; private set; }
        public ObjectiveTracker Objectives { get; private set; }
        public string Message => Time.time < storyUntil ? story :
            Time.unscaledTime < messageUntil ? message : string.Empty;
        public float ScareProgress => pipScare != null ? pipScare.Progress : arcadeScare?.Progress ?? scare?.Progress ?? 0;
        public float ScareFade { get; internal set; }
        public string ReportLine { get; private set; }
        public Mascot? LastMascot { get; private set; }
        internal WingDoor LastBraceDoor { get; private set; }
        internal ArcadeStatueKind? LastStatue { get; private set; }
        public bool IsSmokeTest { get; private set; }
        internal ControlBindings Controls { get; private set; }
        internal LoreCard Lore { get; private set; }
        internal OpeningAdvert Advert { get; private set; }
        internal OfficeShift Office { get; private set; }
        private bool practiceEnabled;
        internal bool TestMode => practiceEnabled || checkpointProtection;
        internal bool ContinueToOffice { get; private set; }
        private readonly PracticeCode practiceCode = new PracticeCode();

        private BarnArt art;
        private BarnUI ui;
        private BarnLook look;
        private AudioSource roomtone;
        internal ShiftAmbience Ambience { get; private set; }
        internal ListeningFocus Listening { get; private set; }
        private ScareSequence scare;
        private PipSpecialJumpscare pipScare;
        private ArcadeStatueScare arcadeScare;
        private TitleVista title;
        private string message;
        private float messageUntil;
        private readonly Queue<string> storyQueue = new Queue<string>();
        private string story;
        private float storyUntil;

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
            look = gameObject.AddComponent<BarnLook>();
            look.Install();
            Audio = new BarnAudio(transform, Save.settings);
            ArcadeVoices = new ArcadeVoiceDirector(this);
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
            ArcadeVoices.Tick();
            if (Advert != null)
            {
                if (Advert.Tick())
                {
                    CloseAdvert();
                    BeginOpeningLore(false);
                }
                return;
            }
            if (UpdateTestPanel())
                return;
            ReadPracticeKeys();
            Lore.Tick(Time.unscaledTime);
            if (Lore.Visible)
                return;
            if (Mode == GameMode.Title)
                title.Frame(Time.unscaledTime);

            if (Mode == GameMode.Caught)
            {
                if (scare != null && scare.Tick(Time.unscaledTime) ||
                    arcadeScare != null && arcadeScare.Tick(Time.unscaledTime))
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
                if (Office != null)
                {
                    AdvanceStoryCaption();
                    Office.Tick();
                    if (IsPlaying)
                        Office.ReadControls();
                    return;
                }
                if (World.Annex?.CrossedExit(Player.transform.position) == true)
                {
                    EndFromExit();
                    return;
                }
                AdvanceStoryCaption();
                bool arcadeStyle = standaloneArcade || World.Annex?.InStyledArea(Player.transform.position) == true;
                look.SetArcadeStyle(arcadeStyle);
                Player.View.fieldOfView = arcadeStyle ? 62f : FirstPerson.DefaultFieldOfView;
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
                ContinueFromClear();
        }

        private void ReadPracticeKeys()
        {
            SelectOfficeNumber(practiceCode.Expire(Time.unscaledTime));
            bool gotDigit = false;
            foreach (char key in Input.inputString)
                if (key >= '0' && key <= '9')
                {
                    gotDigit = true;
                    PracticeDigit(key);
                }
            if (gotDigit)
                return;
            for (int digit = 0; digit <= OfficeCameras.Count; digit++)
                if (Input.GetKeyDown(KeyCode.Alpha0 + digit) || Input.GetKeyDown(KeyCode.Keypad0 + digit))
                    PracticeDigit((char)('0' + digit));
        }

        internal void PracticeDigit(char key)
        {
            if (!Debug.isDebugBuild)
            {
                if (key >= '1' && key <= '0' + OfficeCameras.Count)
                    SelectOfficeNumber(key - '0');
                return;
            }
            int next = practiceCode.Accept(key, Time.unscaledTime, out bool toggle);
            if (toggle)
            {
                EnterTestSession();
                TogglePractice();
            }
            SelectOfficeNumber(next);
        }

        internal void TogglePracticeForSmoke()
        {
            if (IsSmokeTest)
                TogglePractice();
        }

        private void TogglePractice()
        {
            practiceEnabled = !practiceEnabled;
            ClearPracticeThreats();
        }

        private void ClearPracticeThreats()
        {
            if (!TestMode || World == null || Mode == GameMode.Caught)
                return;
            Office?.Patrols.ClearThreats();
            Office?.ClearArcadeThreats();
            foreach (Animatronic mascot in World.Root.GetComponentsInChildren<Animatronic>())
                mascot.CancelPlayerTracking();
            if (World.Annex?.Statues is ArcadeStatue[] statues)
                foreach (ArcadeStatue statue in statues)
                    statue.CancelPlayerTracking();
        }

        private void SelectOfficeNumber(int number)
        {
            if (number > 0 && IsPlaying)
                Office?.Select(number - 1);
        }

        internal void PlayFromTitle(bool barnArcade)
        {
            if (Mode != GameMode.Title || barnArcade && !Save.ArcadeReelUnlocked)
                return;
            if (!barnArcade && !InTestSession && !IsSmokeTest && Save.CanShowOpeningAdvert)
            {
                Advert = new OpeningAdvert(this, art);
                Save.openingAdvertSeen = true;
                SetMode(GameMode.OpeningAdvert);
                Store();
                return;
            }
            BeginOpeningLore(barnArcade);
        }

        private void BeginOpeningLore(bool barnArcade)
        {
            SetMode(GameMode.Lore);
            Lore.Show(Time.unscaledTime, () => StartShift(Save.unlockedNight, false, barnArcade),
                persist: !InTestSession);
        }

        public void StartNight(int night) => StartShift(night, false);

        public void StartBarnArcade() => StartShift(1, true);

        public void Retry()
        {
            if (Office != null)
                StartOffice();
            else
                StartShift(Night, standaloneArcade);
        }

        internal void ContinueFromClear()
        {
            if (ContinueToOffice)
                StartOffice();
            else
                ReturnToTitle();
        }

        internal void StartOffice(int? testChannel = null)
        {
            if (!Save.ArcadeTestimoniesFiled)
                return;
            if (Office != null)
                ArcadeVoices.ResetNight();
            officeTeaching = 0;
            standaloneArcade = false;
            Night = 1;
            SetMode(GameMode.Playing);
            CreateShift(finalOffice: true);
            Office = new OfficeShift(this, World.SecurityDoor, World.LoftLocker,
                testChannel ?? UnityEngine.Random.Range(0, OfficeCameras.HauntFeedCount));
            roomtone.transform.position = Player.Eyes - Vector3.right * 3f;
            foreach (PowerCircuit circuit in World.Power)
                circuit.StartSpeakers();
            World.Phone.PrepareCall(seated: true, ring: false);
            UpdateCursor();
            Office.ResetClock();
        }

        internal void FinishOfficeShift(bool recorded)
        {
            ReportLine = Words.Get(recorded ? "office.ending.filed" : "office.ending.incomplete");
            FinishShift(recorded);
        }

        private void StartShift(int night, bool standalone, bool startInAnnex = false)
        {
            ArcadeVoices.ResetNight();
            standaloneArcade = standalone;
            Night = Mathf.Clamp(night, 1, Mathf.Min(LastNight, Save.unlockedNight));
            SetMode(GameMode.Playing);
            CreateShift(startInAnnex);
            foreach (MascotPatrol route in arcade != null ? arcade.Patrols() : MascotPatrol.Arcade())
            {
                Transform node = BarnArt.Node(route.Id.ToString(), World.Root, route.Stops[0]);
                var animatronic = node.gameObject.AddComponent<Animatronic>();
                if (animatronic.Install(World, route, 1))
                    animatronic.EnableTorch(true);
            }
            World.Annex?.SpawnStatues();
            Ambience = new ShiftAmbience(this, roomtone, standalone);
            foreach (PowerCircuit circuit in World.Power)
                circuit.StartSpeakers();
            World.Phone?.PrepareCall(seated: false, ring: !startInAnnex);
            Say(IsBarnArcade ? "arcade.intro" : "shift.intro", 6.8f);
        }

        public void ReturnToTitle()
        {
            CloseAdvert();
            Night = 1;
            standaloneArcade = false;
            SetMode(GameMode.Title);
            CreateShift();
            title = new TitleVista(World, Player.View);
        }

        private void CreateShift(bool startInAnnex = false, bool finalOffice = false)
        {
            CloseAdvert();
            var shiftTimer = System.Diagnostics.Stopwatch.StartNew();
            Office?.Dispose();
            Office = null;
            ContinueToOffice = false;
            look.SetArcadeStyle(false);
            if (World != null)
                World.Dispose();
            scare?.Dispose();
            scare = null;
            arcadeScare?.Dispose();
            arcadeScare = null;
            pipScare = null;
            title = null;
            ScareFade = 0;
            Audio.StopEffects();
            Ambience = null;
            Listening = new ListeningFocus(this);
            roomtone.Stop();
            roomtone.transform.position = standaloneArcade ? new Vector3(0, 2.9f, -14) : new Vector3(7, 2.6f, 7);
            BarnAudio.PlayConfigured(roomtone);
            LastMascot = null;
            LastBraceDoor = null;
            LastStatue = null;
            ReportLine = string.Empty;
            messageUntil = 0;
            storyUntil = 0;
            storyQueue.Clear();

            Noise = new NoiseSystem();
            Objectives = new ObjectiveTracker();
            World = new Building(this, art, !standaloneArcade && Mode == GameMode.Playing);
            var geometryTimer = System.Diagnostics.Stopwatch.StartNew();
            arcade = standaloneArcade ? new BarnArcadeLevel(World) : null;
            if (arcade == null)
            {
                new ArcadeFloor(World).Construct();
                new BarnWings(World).Construct();
                if (World.LinkArcade)
                    World.Annex = new ArcadeAnnex(World);
            }
            if (finalOffice)
            {
                World.SecurityDoor = World.Door(World.Root, new Vector3(4.48f, 0, -0.14f), 0, 2.34f, true);
                new BarnProps(World).Locker(World.Root, World.Annex.Point(new Vector3(-5.9f, 3.5f, 10.88f)), 180);
                World.LoftLocker = World.Hides[World.Hides.Count - 1];
            }
            if (startInAnnex)
            {
                foreach (EvidencePickup item in World.Evidence)
                {
                    Objectives.Take(item.Kind);
                    item.gameObject.SetActive(false);
                }
                World.ArcadeAccess.SetReelReady();
                World.Annex.OpenPassage(true);
                ui.ShowArcadeCard();
            }
            Objectives.Collected += OnEvidence;
            Debug.Log($"GEOMETRY_MS {geometryTimer.ElapsedMilliseconds}");
            World.Finish(standaloneArcade ? 2 : 1);

            Vector3 spawn = startInAnnex ? World.Annex.Spawn : arcade?.Spawn ?? ArcadeFloor.Start;
            Transform node = BarnArt.Node("Watchman", World.Root, spawn);
            Player = node.gameObject.AddComponent<FirstPerson>();
            Player.Install(this, spawn, startInAnnex ? World.Annex.SpawnYaw : arcade?.SpawnYaw ?? 0);
            Tools = new Throwables(this, art, World.Root, 3, 3);
            ApplySettings();
            Debug.Log($"SHIFT_BUILD_MS {shiftTimer.ElapsedMilliseconds}");
        }

        private void OnEvidence(Evidence found)
        {
            int slot = standaloneArcade ? 2 : Night;
            string beat = "beat." + slot + "." + found;
            Save.FileEvidence(slot, found);
            if (found == Evidence.Tape)
                Save.UnlockTape(slot);

            if (slot == 1)
                QueueStoryCaption("story.pickup." + found);

            if (!Objectives.Complete && slot != 1)
                Say(beat, 4.8f);
            else if (Objectives.Complete && standaloneArcade)
            {
                ReportLine = Words.Get(beat);
                Save.ClearNight(slot, LastNight);
                FinishShift(true);
            }
            else if (Objectives.Complete)
                ui.SetClipboard(true);

            Store();
        }

        public void EndFromExit()
        {
            if (!IsPlaying)
                return;
            if (World.Annex is ArcadeAnnex annex)
            {
                if (IsAnnex && !annex.ExitOpen)
                    Say("arcade.exit_locked", 4f);
                else if (!IsAnnex && Objectives.Complete && !annex.Open)
                    Say(World.Deck.Reel.Ready ? "reel.breaker_hint" : "reel.return_office", 4f);
                else
                    FinishEvidenceShift(annex.Recorded == 3);
            }
            else if (!IsBarnArcade && Objectives.Complete)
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

        internal bool TryOpenArcadePassage(BreakerBox source)
        {
            if (!IsPlaying || source != World.ArcadeAccess || World.Annex == null ||
                !Objectives.Complete || !(World.Deck.Reel.Ready || World.Annex.Open))
                return false;

            if (!World.Annex.Open)
            {
                World.Annex.OpenPassage();
                ui.SetClipboard(false);
                ui.ShowArcadeCard();
                Audio.Play("switch", source.transform.position, 0.65f);
                Say("arcade.passage_open", 6f);
            }
            return true;
        }

        internal int RecordedFootage => IsAnnex ? World.Annex.Recorded : Save.RecordingCount(EvidenceSlot);

        internal bool HasCurrentRecording(int index) => IsAnnex
            ? World.Annex.HasRecording(index)
            : Save.HasRecording(EvidenceSlot, index);

        internal void RecordFootage(int index)
        {
            Save.RecordClue(EvidenceSlot, index);
            if (IsAnnex && World.Annex.Record(index))
            {
                World.Annex.OpenExit();
                Say("arcade.exit_open", 5f);
            }
            else
                Say("video.saved", 3f);
            Store();
        }

        private void FinishEvidenceShift(bool complete)
        {
            ReportLine = Words.Get(complete ? "report.clear.note" : "report.ended.note");
            if (complete)
            {
                Save.ClearNight(Night, LastNight);
                Save.FileArcadeTestimonies();
                ContinueToOffice = true;
            }
            Store();
            FinishShift(complete);
        }

        private void FinishShift(bool complete)
        {
            Player.Torch.Extinguish();
            Player.Video.Stop();
            Listening.Stop();
            SetMode(complete ? GameMode.ShiftClear : GameMode.ShiftEnded);
        }

        internal void FileMascotEncounter(Mascot mascot, bool caught, bool forced = false)
        {
            if (IsPlaying && (!TestMode || forced) && Office == null && !IsArcadeWing(Player.transform.position) &&
                Save.FileMascotEncounter(mascot, caught))
                Store();
        }

        public void Caught(Animatronic mascot) => CatchMascot(mascot, false);

        private void CatchMascot(Animatronic mascot, bool forced)
        {
            if (!IsPlaying || TestMode && !forced)
                return;

            FileMascotEncounter(mascot.Id, true, forced);
            LastMascot = mascot.Id;
            LastBraceDoor = Office != null ? World.SecurityDoor : World.NearestWingDoor(mascot.transform.position);
            BeginCapture();
            foreach (Animatronic actor in World.Root.GetComponentsInChildren<Animatronic>(true))
                if (actor != mascot || mascot.Id == Mascot.Pip)
                    actor.Voice?.Silence();
            foreach (ArcadeStatue statue in World.Root.GetComponentsInChildren<ArcadeStatue>(true))
                statue.Silence();

            if (mascot.Id == Mascot.Pip)
            {
                Audio.StopEffects();
                pipScare = PipCapture.Begin(this, mascot);
            }
            else
                scare = ScareSequence.Begin(this, mascot);
        }

        internal void Caught(ArcadeStatue attacker) => CatchStatue(attacker, false);

        private void CatchStatue(ArcadeStatue attacker, bool forced)
        {
            if (!IsPlaying || TestMode && !forced)
                return;

            LastStatue = attacker.Kind;
            BeginCapture();
            foreach (Animatronic actor in World.Root.GetComponentsInChildren<Animatronic>(true))
                actor.Voice?.Silence();
            foreach (ArcadeStatue statue in World.Root.GetComponentsInChildren<ArcadeStatue>(true))
                statue.Silence();
            ArcadeVoices.Catch(attacker.Kind);
            arcadeScare = new ArcadeStatueScare(this, attacker);
        }

        internal bool TeachOfficeMascot(ArcadeStatueKind kind)
        {
            int bit = 1 << (int)kind;
            if ((officeTeaching & bit) != 0)
                return false;
            officeTeaching |= bit;
            QueueStoryCaption(kind == ArcadeStatueKind.Claw ? "office.teach.claw" : "office.teach.switch");
            if (officeTeaching == 3)
            {
                QueueStoryCaption("office.first_two.power");
                QueueStoryCaption("office.first_two.repair");
                QueueStoryCaption("office.first_two.testimony");
            }
            return true;
        }

        private void BeginCapture()
        {
            Player.Torch.Extinguish();
            Player.Video.Stop();
            Listening.Stop();
            SetMode(GameMode.Caught);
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

        internal void QueueStoryCaption(string key)
        {
            storyQueue.Enqueue(Words.Get(key));
            AdvanceStoryCaption();
        }

        private void AdvanceStoryCaption()
        {
            if (Time.time >= storyUntil && storyQueue.Count > 0)
            {
                story = storyQueue.Dequeue();
                storyUntil = Time.time + 4f;
            }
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
            World.Annex?.Circuit.Refresh();
        }

        public void Store()
        {
            if (!IsSmokeTest && !InTestSession && !TestPanelOpen)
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
            RefreshSimulation();
            ui.ResetPages();
        }

        private void RefreshSimulation()
        {
            Office?.SetLive(IsPlaying);
            Time.timeScale = TestPanelOpen || Mode == GameMode.Lore || Mode == GameMode.OpeningAdvert ||
                Mode == GameMode.Paused ||
                Mode == GameMode.Dead || Mode == GameMode.ShiftClear || Mode == GameMode.ShiftEnded ? 0 : 1;
            AudioListener.pause = Time.timeScale == 0;
            UpdateCursor();
        }

        private void UpdateCursor()
        {
            bool capture = !IsSmokeTest && !TestPanelOpen && Application.isFocused && ((IsPlaying && Office == null) || Mode == GameMode.Caught);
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

        private void CloseAdvert()
        {
            Advert?.Dispose();
            Advert = null;
        }

        private void OnDestroy()
        {
            CloseAdvert();
            Office?.Dispose();
            if (World != null)
                World.Dispose();
            scare?.Dispose();
            arcadeScare?.Dispose();
            Lore?.Dispose();
            art?.Dispose();
            Time.timeScale = 1;
            AudioListener.pause = false;
        }
    }
}
