using System;
using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    internal enum NightCheckpoint
    {
        Lore, ShortcutLore, ShortcutArcade, CollectEvidence, InsertReel, PlayReel, ReelFrame, ArcadeBreaker,
        ArcadePassage, ArcadeRecordings, ArcadeBlackout, ArcadeExit, ArcadeReport,
        OfficeHour, FifthFigure, OfficeRecording, OfficeEvidence, OfficeBlackout,
        OfficeFiledReport, OfficeIncompleteReport, EarlyExitReport, Paused, Caught, Dead,
        StandaloneArcade
    }

    internal enum NightTestAction { GiveItems, OpenDoors, Catch, Restart }

    public sealed partial class BarnGame
    {
        internal bool TestPanelOpen { get; private set; }
        internal bool InTestSession { get; private set; }
        private bool checkpointProtection;
        private float officeThreatsResumeAt;
        internal bool HoldOfficeThreats => practiceEnabled || checkpointProtection && Time.time < officeThreatsResumeAt;
        private const float CheckpointClearance = 8f;
        private Action pendingTestAction;
        private bool refreshTestCursor;

        private bool UpdateTestPanel()
        {
            if (!Debug.isDebugBuild)
                return false;

            if (refreshTestCursor)
            {
                refreshTestCursor = false;
                UpdateCursor();
            }

            Action action = pendingTestAction;
            if (action != null)
            {
                pendingTestAction = null;
                EnterTestSession();
                SetTestPanel(false);
                checkpointProtection = true;
                ClearPracticeThreats();
                officeThreatsResumeAt = Time.time + 8f;
                action();
                if (IsPlaying && Office == null)
                {
                    Vector3 arrival = Player.transform.position;
                    foreach (Animatronic actor in World.Root.GetComponentsInChildren<Animatronic>())
                        actor.ClearTestArrival(arrival, CheckpointClearance);
                    if (World.Annex?.Statues is ArcadeStatue[] statues)
                        foreach (ArcadeStatue actor in statues)
                            actor.ClearTestArrival(arrival, CheckpointClearance);
                }
                refreshTestCursor = true;
                return true;
            }

            if (Input.GetKeyDown(KeyCode.F9))
            {
                ToggleTestPanel();
                return true;
            }

            return TestPanelOpen;
        }

        internal void ToggleTestPanel()
        {
            if (Debug.isDebugBuild)
                SetTestPanel(!TestPanelOpen);
        }

        private void SetTestPanel(bool visible)
        {
            TestPanelOpen = visible;
            Lore.CoverWithTestPanel(visible);
            RefreshSimulation();
        }

        private void EnterTestSession()
        {
            if (InTestSession)
                return;
            InTestSession = true;
            var settings = Save.settings;
            Save = JsonUtility.FromJson<SaveGame>(JsonUtility.ToJson(Save));
            Save.settings = settings;
            Controls.StopPersisting();
        }

        internal void QueueTestCheckpoint(NightCheckpoint checkpoint, int step = 0)
        {
            if (Debug.isDebugBuild && TestPanelOpen)
                pendingTestAction = () =>
                {
                    RestoreTestCheckpoint(checkpoint, step);
                    // Replayed pickups and reel pins should not queue historical captions.
                    storyQueue.Clear();
                    storyUntil = 0;
                };
        }

        internal void QueueTestAction(NightTestAction action)
        {
            if (Debug.isDebugBuild && TestPanelOpen)
                pendingTestAction = () => RunTestAction(action);
        }

        private void RestoreTestCheckpoint(NightCheckpoint checkpoint, int step)
        {
            // Existing audio systems retain the settings reference for live volume changes.
            Save = new SaveGame { settings = Save.settings };
            Lore.Cancel();

            if (checkpoint == NightCheckpoint.Lore || checkpoint == NightCheckpoint.ShortcutLore)
            {
                bool shortcut = checkpoint == NightCheckpoint.ShortcutLore;
                if (shortcut)
                    FileTestReelArchive();
                ReturnToTitle();
                PlayFromTitle(shortcut);
                return;
            }

            if (checkpoint == NightCheckpoint.ShortcutArcade)
            {
                FileTestReelArchive();
                StartShift(1, false, startInAnnex: true);
                return;
            }

            if (checkpoint >= NightCheckpoint.OfficeHour && checkpoint <= NightCheckpoint.OfficeIncompleteReport)
            {
                RestoreOfficeCheckpoint(checkpoint, step);
                return;
            }

            bool standalone = checkpoint == NightCheckpoint.StandaloneArcade;
            StartShift(1, standalone);
            switch (checkpoint)
            {
                case NightCheckpoint.CollectEvidence:
                case NightCheckpoint.StandaloneArcade:
                    CollectTestItems(step);
                    return;
                case NightCheckpoint.Paused:
                    Pause();
                    return;
                case NightCheckpoint.Caught:
                case NightCheckpoint.Dead:
                    ForceTestCatch();
                    if (checkpoint == NightCheckpoint.Dead && Mode == GameMode.Caught)
                        FinishCapture();
                    return;
                case NightCheckpoint.EarlyExitReport:
                    EndFromExit();
                    return;
            }

            CollectTestItems(ObjectiveTracker.Total);
            if (checkpoint == NightCheckpoint.InsertReel)
            {
                FaceTestTarget(World.Deck.transform.position - World.Deck.transform.forward * 1.25f,
                    World.Deck.ScreenCenter);
                return;
            }

            VhsDeck deck = World.Deck;
            FaceTestTarget(deck.ScreenCenter - deck.transform.forward * 1.25f, deck.ScreenCenter);
            deck.Use(Player);
            if (checkpoint == NightCheckpoint.PlayReel)
                return;

            OfficeReel reel = deck.Reel;
            int pins = checkpoint == NightCheckpoint.ReelFrame ? step : ReelAnomalies.Count;
            for (int cue = 0; cue < pins; cue++)
            {
                SeekTestReel(reel, cue);
                reel.Pin();
            }
            if (checkpoint == NightCheckpoint.ReelFrame)
                SeekTestReel(reel, step);
            deck.UpdateReel(0);
            if (checkpoint == NightCheckpoint.ReelFrame)
                return;

            BreakerBox breaker = World.ArcadeAccess;
            FaceTestTarget(breaker.transform.position - breaker.transform.forward * 1.3f,
                breaker.transform.position);
            if (checkpoint == NightCheckpoint.ArcadeBreaker)
                return;

            breaker.Use(Player);
            ArcadeAnnex annex = World.Annex;
            annex.OpenPassage(immediate: true);
            if (checkpoint == NightCheckpoint.ArcadePassage)
                return;

            Player.Unhide(annex.Spawn, annex.SpawnYaw);
            int recordings = checkpoint == NightCheckpoint.ArcadeRecordings ? step :
                checkpoint == NightCheckpoint.ArcadeBlackout ? 0 : ArcadeAnnex.SiteCount;
            for (int site = 0; site < recordings; site++)
                RecordFootage(site);

            if (checkpoint == NightCheckpoint.ArcadeBlackout)
            {
                annex.FlipPower();
                return;
            }
            if (checkpoint == NightCheckpoint.ArcadeRecordings)
            {
                Player.Video.Toggle();
                return;
            }

            annex.OpenExit(immediate: true);
            FaceTestTarget(annex.Point(new Vector3(27, 0.03f, 28.2f)), annex.ExitPoint);
            if (checkpoint == NightCheckpoint.ArcadeReport)
                EndFromExit();
        }

        private void RestoreOfficeCheckpoint(NightCheckpoint checkpoint, int hour)
        {
            FileTestReelArchive();
            for (int i = 0; i < ArcadeAnnex.SiteCount; i++)
                Save.RecordClue(2, i);
            Save.ClearNight(1, LastNight);
            Save.FileArcadeTestimonies();
            StartOffice(testChannel: 0);

            if (checkpoint == NightCheckpoint.OfficeHour)
            {
                Office.RestoreTestClock(hour * OfficeShift.SecondsPerHour);
                return;
            }

            Office.RestoreTestClock(OfficeShift.HauntStart, checkpoint == NightCheckpoint.OfficeBlackout);
            if (checkpoint == NightCheckpoint.OfficeRecording || checkpoint == NightCheckpoint.OfficeEvidence ||
                checkpoint == NightCheckpoint.OfficeFiledReport)
            {
                Office.ToggleCamcorder();
                Office.RestoreTestClock(checkpoint == NightCheckpoint.OfficeRecording ? 1f : Camcorder.MonitorRecordTime);
            }
            if (checkpoint == NightCheckpoint.OfficeFiledReport || checkpoint == NightCheckpoint.OfficeIncompleteReport)
                Office.RestoreTestClock(OfficeShift.Duration - Office.Elapsed);
        }

        private void FileTestReelArchive()
        {
            for (int i = 0; i < ObjectiveTracker.Total; i++)
                Save.FileEvidence(1, (Evidence)i);
            for (int i = 0; i < ReelAnomalies.Count; i++)
                Save.PinReelFrame(i);
            Save.WatchTape(1);
        }

        private void RunTestAction(NightTestAction action)
        {
            if (action == NightTestAction.Restart)
            {
                RestoreTestCheckpoint(NightCheckpoint.CollectEvidence, 0);
                return;
            }
            if (Mode == GameMode.Paused)
                Resume();
            if (!IsPlaying)
                return;
            switch (action)
            {
                case NightTestAction.GiveItems:
                    CollectTestItems(ObjectiveTracker.Total);
                    break;
                case NightTestAction.OpenDoors:
                    foreach (WingDoor door in World.Doors)
                        door.OpenForTest();
                    foreach (BarnArcadeDoor door in World.SlideDoors)
                        door.OpenForTest();
                    World.Annex?.OpenPassage(immediate: true);
                    World.Annex?.OpenExit(immediate: true);
                    Physics.SyncTransforms();
                    break;
                case NightTestAction.Catch:
                    ForceTestCatch();
                    break;
            }
        }

        private void CollectTestItems(int count)
        {
            for (int i = 0; i < count; i++)
                Objectives.Take((Evidence)i);
            foreach (EvidencePickup item in World.Evidence)
                if (Objectives.Has(item.Kind))
                    item.gameObject.SetActive(false);
        }

        private static void SeekTestReel(OfficeReel reel, int cue)
        {
            float delta = ReelAnomalies.Timecode(cue) - reel.Position;
            reel.Scrub(Mathf.Sign(delta), Mathf.Abs(delta) / OfficeReel.ScrubSpeed);
        }

        private void FaceTestTarget(Vector3 approximate, Vector3 target)
        {
            approximate.y = 0;
            if (NavMesh.SamplePosition(approximate, out NavMeshHit floor, 1.9f, NavMesh.AllAreas))
                approximate = floor.position;
            Player.Unhide(approximate, 0);
            Player.AimForTest(target);
            Physics.SyncTransforms();
        }

        private void ForceTestCatch()
        {
            if (IsAnnex && World.Annex.Statues is ArcadeStatue[] statues)
            {
                CatchStatue(statues[0], true);
                return;
            }

            Animatronic closest = null;
            float best = float.PositiveInfinity;
            foreach (Animatronic mascot in World.Root.GetComponentsInChildren<Animatronic>())
            {
                if (!mascot.isActiveAndEnabled)
                    continue;
                float distance = (mascot.transform.position - Player.transform.position).sqrMagnitude;
                if (distance < best)
                {
                    closest = mascot;
                    best = distance;
                }
            }
            if (closest != null)
                CatchMascot(closest, true);
        }
    }
}
