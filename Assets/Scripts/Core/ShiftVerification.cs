using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    public sealed class ShiftVerification : MonoBehaviour
    {
        private IEnumerator scenario;

        public void Install(BarnGame game) => scenario = Run(game);

        private void Update()
        {
            if (scenario == null)
                return;

            // Driving the enumerator explicitly reports assertion failures to the calling build process.
            try
            {
                if (scenario.MoveNext())
                    return;

                Debug.Log("PLAY_BARN_SMOKE_OK");
                Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Exit(1);
            }
        }

        private void Exit(int status)
        {
            scenario = null;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(status);
#else
            Application.Quit(status);
#endif
        }

        private static IEnumerator Run(BarnGame game)
        {
            if (Debug.isDebugBuild && Array.IndexOf(Environment.GetCommandLineArgs(), "-barnVisualSmoke") >= 0)
            {
                game.StartNight(1);
                game.ToggleTestPanel();
                game.QueueTestCheckpoint(NightCheckpoint.CollectEvidence);
                yield return null;
                game.Player.Unhide(new Vector3(5.5f, 0.03f, 10.5f), 0);
                game.Player.AimForTest(new Vector3(6.5f, 1.6f, 20));
                game.Player.Torch.Toggle();
                yield return null;
                foreach (object frame in CaptureView(game, "show-floor"))
                    yield return frame;

                game.ToggleTestPanel();
                game.QueueTestCheckpoint(NightCheckpoint.ArcadeRecordings);
                yield return null;
                foreach (ArcadeStatue statue in game.World.Annex.Statues)
                    Require(Vector3.Distance(statue.transform.position, game.Player.transform.position) >= 8,
                        "Arcade checkpoint placed a mascot inside the arrival area.");
                game.Player.Video.Stop();
                game.Player.Torch.Toggle();
                foreach (object frame in CaptureView(game, "arcade-entry"))
                    yield return frame;

                game.ToggleTestPanel();
                game.QueueTestCheckpoint(NightCheckpoint.OfficeHour);
                yield return null;
                foreach (object frame in CaptureView(game, "office"))
                    yield return frame;
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnCheckpointSmoke") >= 0)
            {
                foreach (object frame in VerifyTestCheckpoints(game))
                    yield return frame;
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnOfficeInput") >= 0)
            {
                game.Save.FileArcadeTestimonies();
                game.StartOffice(0);
                var inputShift = game.Office;
                Debug.Log("OFFICE_INPUT_READY");
                float until = Time.unscaledTime + 15f;
                while (inputShift.Cameras.Channel != 1 && Time.unscaledTime < until)
                    yield return null;
                Require(inputShift.Cameras.Channel == 1, "The real Right Arrow press did not choose camera two.");
                Debug.Log("OFFICE_INPUT_RIGHT_OK");
                until = Time.unscaledTime + 15f;
                while (inputShift.Cameras.Channel != 4 && Time.unscaledTime < until)
                    yield return null;
                Require(inputShift.Cameras.Channel == 4, "The real number-key press did not choose camera five.");
                Debug.Log("OFFICE_INPUT_NUMBER_OK");
                until = Time.unscaledTime + 15f;
                while (!game.TestMode && Time.unscaledTime < until)
                    yield return null;
                Require(game.TestMode && inputShift.Cameras.Channel == 4, "The typed code did not preserve the selected camera.");
                Debug.Log("OFFICE_INPUT_CODE_ON_OK");
                until = Time.unscaledTime + 15f;
                while (!inputShift.DoorClosed && Time.unscaledTime < until)
                    yield return null;
                Require(inputShift.DoorClosed, "Test mode consumed the real door key.");
                Debug.Log("OFFICE_INPUT_DOOR_OK");
                until = Time.unscaledTime + 15f;
                while (game.TestMode && Time.unscaledTime < until)
                    yield return null;
                Require(!game.TestMode && inputShift.DoorClosed && inputShift.Cameras.Channel == 4,
                    "Typing the code twice did not restore the normal rules.");
                Debug.Log("OFFICE_INPUT_CODE_OFF_OK");
                double originalCall = game.World.Phone.PlaybackAt;
                Debug.Log("OFFICE_INPUT_PHONE_READY");
                until = Time.unscaledTime + 15f;
                while (game.World.Phone.PlaybackAt == originalCall && Time.unscaledTime < until)
                    yield return null;
                Require(game.World.Phone.PlaybackAt > originalCall &&
                        game.World.Phone.Caption == Words.Get("phone.call.2.0") && inputShift.DoorClosed,
                    "The actual Tab key did not replay the seated call independently of the door.");
                Debug.Log("OFFICE_INPUT_PHONE_OK");
                until = Time.unscaledTime + 15f;
                while (inputShift.DoorClosed && Time.unscaledTime < until)
                    yield return null;
                Require(!inputShift.DoorClosed, "Clicking the office HUD button did not open the physical door.");
                Debug.Log("OFFICE_INPUT_MOUSE_DOOR_OK");
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnPhoneSmoke") >= 0)
            {
                foreach (object frame in VerifyTelephone(game))
                    yield return frame;
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnOfficeSmoke") >= 0)
            {
                game.StartOffice();
                Require(game.Office == null, "The final shift opened before Barn Arcade was filed.");
                game.Save.FileArcadeTestimonies();
                foreach (object frame in VerifyOfficeShift(game))
                    yield return frame;
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnOfficeSoak") >= 0)
            {
                game.Save.FileArcadeTestimonies();
                EnterPracticeCode(game);
                game.StartOffice(2);
                var elapsed = System.Diagnostics.Stopwatch.StartNew();
                while (game.IsPlaying)
                    yield return null;
                Debug.Log($"OFFICE_REALTIME_RESULT {elapsed.Elapsed.TotalSeconds:F3}s " +
                    $"clock={game.Office.Elapsed:F3} mode={game.Mode} power={game.Office.Power:F1}");
                Require(game.Mode == GameMode.ShiftEnded && game.Office.Elapsed == OfficeShift.Duration &&
                        elapsed.Elapsed.TotalSeconds >= 359.75 && elapsed.Elapsed.TotalSeconds < 363.0,
                    "The final shift did not run for six real minutes.");
                Require(game.TestMode && Mathf.Approximately(game.Office.Power, 70f),
                    "Test mode changed the normal clock, battery drain or ending.");
                Debug.Log($"OFFICE_REALTIME_OK {elapsed.Elapsed.TotalSeconds:F2}s");
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnMuseSmoke=1") >= 0)
            {
                VerifySpeakerLog(game);
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnMuseSmoke=2") >= 0)
            {
                foreach (object frame in VerifyBraceDuration(game))
                    yield return frame;
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnMuseSmoke=3") >= 0)
            {
                foreach (object frame in VerifyMissingContent(game))
                    yield return frame;
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnMuseSmoke=4") >= 0)
            {
                VerifyVariantFootsteps(game);
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnMuseSmoke=5") >= 0)
            {
                foreach (object frame in VerifyHollowHiding(game))
                    yield return frame;
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnVhsSmoke") >= 0)
            {
                VerifyCamcorder(game);
                yield break;
            }

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnReelSmoke") >= 0)
            {
                foreach (object frame in VerifyOfficeReel(game))
                    yield return frame;
                foreach (object frame in VerifyArcadeHideChecks(game))
                    yield return frame;
                yield break;
            }

            Require(game.Mode == GameMode.Title, "The title screen did not initialize.");
            Vector3 vista = game.Player.View.transform.position;
            yield return null;
            yield return null;
            Require(game.World.Root.Find("Distant farm exterior") != null &&
                    (game.Player.View.transform.position - vista).sqrMagnitude > 0.000001f,
                "The menu did not show the moving farm vista.");
            VerifyControls();
            game.StartNight(1);
            yield return null;

            Require(game.IsPlaying && game.Objectives.Count == 0, "The night did not start clean.");
            VerifyAmbience(game);
            Require(game.World.Pools.UsesPrebaked, "The original layout did not load its baked static lighting.");
            var torch = game.Player.Torch.GetComponent<Light>();
            Require(torch.intensity <= 1.5f && torch.spotAngle >= 70 && torch.range >= 24,
                "The camera torch did not use the dimmer wide beam.");
            var crew = game.World.Root.GetComponentsInChildren<Animatronic>();
            Require(crew.Length == 4, "The arcade must have four mascots.");
            var names = new HashSet<Mascot>();
            foreach (Animatronic mascot in crew)
            {
                Require(names.Add(mascot.Id) && mascot.GetComponent<NavMeshAgent>().isOnNavMesh,
                    "A mascot is duplicated or unable to navigate.");
            }

            Require(NavMesh.SamplePosition(ArcadeFloor.Start, out NavMeshHit office, 1, NavMesh.AllAreas),
                "No navigable floor in the office.");
            Require(NavMesh.SamplePosition(new Vector3(3.93f, 0, 5.89f), out NavMeshHit hall, 1, NavMesh.AllAreas),
                "No navigable floor in the arcade entry.");
            var path = new NavMeshPath();
            Require(NavMesh.CalculatePath(office.position, hall.position, NavMesh.AllAreas, path) &&
                    path.status == NavMeshPathStatus.PathComplete, "The office and arcade must connect.");
            Require(game.World.Hides.FindAll(hide => !game.World.Annex.Contains(hide.SearchPoint)).Count == 14 &&
                    game.World.Doors.Count == 8 && game.Tools.Bars == 3,
                "Linking Barn Arcade changed the original hiding spots, doors or braces.");
            foreach (Vector3 point in new[]
                     {
                         new Vector3(-10, 0, 12), new Vector3(45, 0, 10.5f), new Vector3(15.5f, 0, 50),
                         new Vector3(47, 0, 26)
                     })
            {
                Require(NavMesh.SamplePosition(point, out NavMeshHit zone, 0.75f, NavMesh.AllAreas) &&
                        NavMesh.CalculatePath(office.position, zone.position, NavMesh.AllAreas, path) &&
                        path.status == NavMeshPathStatus.PathComplete, "No reachable wing floor at " + point);
            }
            foreach (EvidencePickup item in game.World.Evidence)
            {
                Vector3 floor = item.transform.position;
                floor.y = 0;
                Require(NavMesh.SamplePosition(floor, out NavMeshHit nearItem, 1.45f, NavMesh.AllAreas) &&
                        NavMesh.CalculatePath(office.position, nearItem.position, NavMesh.AllAreas, path) &&
                        path.status == NavMeshPathStatus.PathComplete, "No reachable approach for " + item.Kind);
            }

            bool impact = false;
            game.Noise.Heard += sound => impact |= sound.Radius >= 18;
            game.Tools.Throw(game.Player);
            float throwDeadline = Time.realtimeSinceStartup + 3;
            while (!impact && Time.realtimeSinceStartup < throwDeadline)
                yield return null;
            Require(game.Tools.Remaining == 2 && impact, "A thrown prop did not consume stock and emit impact noise.");

            Drawer drawer = game.World.Root.GetComponentInChildren<Drawer>();
            Require(!drawer.Contents.gameObject.activeSelf, "The tape starts inside a closed drawer.");
            drawer.Use(game.Player);
            Require(drawer.Contents.gameObject.activeSelf, "Opening the drawer did not expose its tape.");
            float drawerDeadline = Time.time + 0.25f;
            while (Time.time < drawerDeadline)
                yield return null;
            Physics.SyncTransforms();
            foreach (EvidencePickup item in game.World.Evidence)
                Require(HasClearRay(item), "No unobstructed interaction ray to " + item.Kind);

            HideSpot spot = game.World.Hides[0];
            spot.Use(game.Player);
            Require(game.Player.IsHidden && !game.Player.GetComponent<CharacterController>().enabled,
                "Hiding did not lock movement.");
            spot.Leave(game.Player);
            Require(!game.Player.IsHidden && game.Player.GetComponent<CharacterController>().enabled,
                "Leaving cover did not restore movement.");
            game.Player.Unhide(ArcadeFloor.Start, 0);

            // Use the physical door and breaker entry points. A restart must undo both.
            WingDoor door = game.World.Doors[0];
            door.Alternate(game.Player);
            Require(door.IsBarred && !door.IsOpen && game.Tools.Bars == 2, "Bracing did not close the door.");
            game.World.Root.GetComponentInChildren<BreakerBox>().Use(game.Player);
            Require(!game.World.Power[0].On, "The arcade circuit is still powered.");

            Animatronic target = Array.Find(crew, mascot => mascot.Id == Mascot.Barnaby);
            game.Noise.Emit(target.transform.position + Vector3.up, 16);
            Require(target.State == MascotState.Investigate, "A nearby noise did not trigger investigation.");

            game.Player.Torch.Toggle();
            float initial = game.Player.Torch.Charge;
            for (int frame = 0; frame < 4; frame++)
                yield return null;
            Require(game.Player.Torch.Charge < initial, "The torch did not spend battery.");
            game.Pause();
            float pausedCharge = game.Player.Torch.Charge;
            yield return null;
            Require(game.Mode == GameMode.Paused && game.Player.Torch.Charge == pausedCharge,
                "Pause did not freeze the shift.");
            game.Resume();

            foreach (object frame in VerifyScare(game, target))
                yield return frame;

            game.StartNight(1);
            Require(game.IsPlaying && game.Objectives.Count == 0 && game.Tools.Bars == 3 &&
                    game.Tools.Remaining == 3 && game.World.Power[0].On && game.Player.Torch.Charge == 1,
                "Retry carried transient state into the fresh night.");
            Require(Mathf.Approximately(game.Player.View.fieldOfView, 62) &&
                    (game.Player.transform.position - ArcadeFloor.Start).sqrMagnitude < 0.0001f,
                "Retry did not restore the regular camera and starting position.");
            game.EndFromExit();
            Require(game.Mode == GameMode.ShiftEnded && game.Save.clearedNights == 0 &&
                    game.ReportLine == Words.Get("report.ended.note"),
                "Early exit should file an incomplete inventory.");

            foreach (object frame in VerifyOfficeReel(game))
                yield return frame;
            foreach (object frame in VerifyArcadeHideChecks(game))
                yield return frame;

            string saveFile = Path.Combine(Path.GetTempPath(), "milos-play-barn-smoke-" + Guid.NewGuid() + ".json");
            try
            {
                game.Save.settings.invertY = true;
                game.Save.Write(saveFile);
                SaveGame fromDisk = SaveGame.Load(saveFile);
                Require(fromDisk.clearedNights == game.Save.clearedNights && fromDisk.settings.invertY &&
                        fromDisk.TapeUnlocked(1) && fromDisk.HasTape(1) && fromDisk.ArcadeReelUnlocked &&
                        fromDisk.ArcadeTestimoniesFiled && fromDisk.RecordingCount(2) == 3,
                    "Saving and reloading changed recorded progress or the reel archive.");
            }
            finally
            {
                File.Delete(saveFile);
            }

            game.StartBarnArcade();
            yield return null;
            Require(game.World.Pools.UsesPrebaked, "Barn Arcade did not load its baked static lighting.");
            Require(FirstPerson.SurfaceUnderfoot(new Vector3(0, 0, -33)) == Surface.Dirt,
                "The exterior apron did not use the dirt footstep surface.");
            Require(game.IsBarnArcade && game.World.SlideDoors.Count == 19 && game.World.Evidence.Count == 5,
                "The selectable Barn Arcade level did not initialize.");
            var imported = game.World.Root.GetComponentsInChildren<Animatronic>();
            Require(imported.Length == 4, "Barn Arcade needs four mascot actors.");
            var starts = new Vector3[imported.Length];
            for (int i = 0; i < imported.Length; i++)
            {
                var mascot = imported[i];
                var rig = mascot.Rig?.Parts;
                Require(rig != null && rig.isActiveAndEnabled && rig.BindParts() &&
                        mascot.GetComponent<NavMeshAgent>().isOnNavMesh,
                    "Imported mascot is missing a rig or valid patrol: " + mascot.Id);
                starts[i] = mascot.transform.position;
                Quaternion arm = rig.upperArmL.localRotation;
                rig.ApplyWalkPose(Mathf.PI / 2, 1);
                Require(Quaternion.Angle(arm, rig.upperArmL.localRotation) > 5, "Joint failed to animate: " + mascot.Id);
                rig.ApplyWalkPose(0, 0);
            }
            Require(NavMesh.SamplePosition(game.Player.transform.position, out NavMeshHit lobby, 0.6f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(new Vector3(0, 3.5f, 9.5f), out NavMeshHit loft, 0.6f, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(lobby.position, loft.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete,
                "Barn Arcade stairs do not reach the loft.");
            foreach (EvidencePickup item in game.World.Evidence)
                Require(HasClearRay(item), "No clear ray to Barn Arcade evidence " + item.Kind);
            float walkUntil = Time.time + 1.8f;
            while (Time.time < walkUntil)
                yield return null;
            for (int i = 0; i < imported.Length; i++)
                Require(Vector3.Distance(starts[i], imported[i].transform.position) > 0.20f,
                    "Mascot failed to advance on its new patrol: " + imported[i].Id);
            BarnArcadeDoor sliding = game.World.SlideDoors[4];
            sliding.Alternate(game.Player);
            Require(sliding.IsBarred && game.Tools.Bars == 2, "Sliding door did not accept a brace.");
            game.Retry();
            Require(game.IsBarnArcade && game.Tools.Bars == 3, "Retry did not reload Barn Arcade.");
            foreach (Mascot id in new[] { Mascot.Pip, Mascot.Hollow, Mascot.Milo })
            {
                var actor = Array.Find(game.World.Root.GetComponentsInChildren<Animatronic>(), mascot => mascot.Id == id);
                foreach (object frame in VerifyScare(game, actor))
                    yield return frame;
                game.Retry();
                Require(game.Player.enabled, "Retry did not restore player movement and mouse look.");
            }
            foreach (EvidencePickup item in game.World.Evidence)
                item.Use(game.Player);
            Require(game.Mode == GameMode.ShiftClear && game.Save.clearedNights == 3,
                "Collecting Barn Arcade evidence did not file its own completion.");
            Debug.Log("BARN_ARCADE_SMOKE_OK");
            foreach (object frame in VerifySight(game))
                yield return frame;
            foreach (object frame in VerifyOfficeShift(game))
                yield return frame;
            foreach (object frame in VerifyTelephone(game))
                yield return frame;
        }

        private static IEnumerable VerifyTelephone(BarnGame game)
        {
            if (!game.TestMode)
                EnterPracticeCode(game);

            game.StartNight(1);
            OfficePhone first = game.World.Phone;
            Require(first.Available && first.Ringing && string.IsNullOrEmpty(first.Caption),
                "The first call did not wait for the player to answer the ringing phone.");
            FirstPerson player = game.Player;
            Vector3 near = first.transform.position - first.transform.forward * 1.1f;
            near.y = 0.03f;
            player.Unhide(near, 90);
            player.enabled = false;
            player.View.transform.rotation = Quaternion.LookRotation(first.transform.position + Vector3.up * 0.08f - player.Eyes);
            Physics.SyncTransforms();
            Require(Physics.Raycast(player.Eyes, player.View.transform.forward, out RaycastHit hit, 2.25f,
                        BarnLayers.Occlusion, QueryTriggerInteraction.Ignore) &&
                    hit.collider.GetComponentInParent<OfficePhone>() == first,
                $"The desk telephone was unreachable through the normal interact ray from {player.Eyes}.");
            first.Use(player);
            Require(first.Caption == Words.Get("phone.call.1.0") && !first.Ringing &&
                    player.GetComponent<CharacterController>().enabled && Time.timeScale == 1,
                "Answering the desk phone did not start the subtitles while movement remained available.");
            VerifyCallLines(first, 1, 8);
            var barnaby = Array.Find(game.World.Root.GetComponentsInChildren<Animatronic>(),
                actor => actor.Id == Mascot.Barnaby);
            Vector3 barnabyStart = barnaby.transform.position;
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                for (int frame = 0; frame < 5; frame++)
                    yield return null;
            Debug.Log("PHONE_OPENING_VIEW");
            float until = Time.time + OfficePhone.LineSeconds + 0.08f;
            while (Time.time < until)
                yield return null;
            Require(first.Caption == Words.Get("phone.call.1.1") && game.IsPlaying &&
                    Vector3.Distance(barnabyStart, barnaby.transform.position) > 0.15f,
                "The opening call did not advance after four seconds with Barnaby still patrolling.");
            first.Use(player);
            Require(first.Caption == Words.Get("phone.call.1.0"), "The opening call did not replay from the first line.");
            Debug.Log("PHONE_OPENING_AND_REPLAY_OK");

            game.Save.FileArcadeTestimonies();
            game.StartOffice(4);
            OfficePhone second = game.World.Phone;
            Require(second.Caption == Words.Get("phone.call.2.0") && !second.Ringing && game.IsPlaying,
                "The security office call did not start automatically.");
            VerifyCallLines(second, 2, 6);
            var night = game.Office;
            Animatronic[] crew = game.World.Root.GetComponentsInChildren<Animatronic>();
            Vector3[] starts = Array.ConvertAll(crew, actor => actor.transform.position);
            night.Select(2);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                for (int frame = 0; frame < 5; frame++)
                    yield return null;
            Debug.Log("PHONE_SECURITY_VIEW");
            string expectedLine = Words.Get("phone.call.2.1");
            bool moved = false;
            until = Time.unscaledTime + 7f;
            while (game.IsPlaying && Time.unscaledTime < until)
            {
                for (int i = 0; i < crew.Length; i++)
                    moved |= (crew[i].transform.position - starts[i]).sqrMagnitude > 0.04f;
                if (moved && night.Elapsed >= OfficePhone.LineSeconds && second.Caption == expectedLine)
                    break;
                yield return null;
            }
            Require(moved && night.Elapsed >= OfficePhone.LineSeconds && second.Caption == expectedLine && night.Cameras.Channel == 2,
                $"Unexpected security phone state. Patrol moved {moved}, clock {night.Elapsed:F3}, " +
                $"camera {night.Cameras.Channel + 1}, mode {game.Mode}, caption [{second.Caption}].");
            second.Use(game.Player);
            Require(second.Caption == Words.Get("phone.call.2.0"), "The seated desk phone did not replay its own call.");
            Debug.Log("PHONE_SECURITY_AND_REPLAY_OK");
            EnterPracticeCode(game);
        }

        private static void VerifyCallLines(OfficePhone phone, int call, int count)
        {
            for (int index = 0; index < count; index++)
            {
                double starts = phone.PlaybackAt + index * OfficePhone.LineSeconds;
                string expected = call == 1 && index == 5
                    ? Words.Format("phone.call.1.5", WingDoor.DefaultBarSeconds)
                    : Words.Get($"phone.call.{call}.{index}");
                Require(phone.LineAt(starts + 0.001) == expected &&
                        phone.LineAt(starts + OfficePhone.LineSeconds - 0.001) == expected,
                    $"Call {call} line {index + 1} was not held for four seconds.");
            }
            Require(string.IsNullOrEmpty(phone.LineAt(phone.PlaybackAt + count * OfficePhone.LineSeconds + 0.001)),
                "Telephone subtitles remained after the last line.");
        }

        private static IEnumerable VerifyOfficeShift(BarnGame game)
        {
            game.ReturnToTitle();
            EnterPracticeCode(game);
            Require(game.TestMode && game.Office == null && !JsonUtility.ToJson(game.Save).Contains("testMode"),
                "The practice code was unavailable on the title or was stored in a save.");
            game.StartOffice(0);
            var office = game.Office;
            Require(office != null && game.IsPlaying && office.Power == 100 && !office.DoorClosed &&
                    !game.Player.enabled && !game.Player.GetComponent<CharacterController>().enabled,
                "The office shift did not start seated with full battery and an open door.");

            office.Advance(11.98f);
            Require(office.Power == 100, "The first idle battery tick fired before twelve seconds.");
            office.Advance(0.02f);
            Require(office.Power == 99 && office.Hour == 0, "An open door did not drain one battery point in twelve seconds.");
            office.ToggleDoor();
            Require(office.DoorClosed, "The door input did not close the physical door.");
            office.Advance(2.48f);
            Require(office.Power == 99, "The closed-door battery tick fired before two and a half seconds.");
            office.Advance(0.02f);
            Require(office.Power == 98, "The closed door did not drain one battery point in two and a half seconds.");
            office.Cycle(-1);
            Require(office.Cameras.Channel == OfficeCameras.Count - 1 && office.Power == 97.75f,
                "Left did not wrap to the last channel at a quarter of a battery point.");
            office.Cycle(1);
            Require(office.Cameras.Channel == 0 && office.Power == 97.5f, "Right did not wrap one channel and charge once.");
            game.PracticeDigit('3');
            Require(office.Cameras.Channel == 2 && office.Power == 97.25f, "The number key did not select its camera.");
            office.Select(office.Cameras.Channel);
            Require(office.Power == 97.25f, "Reselecting the current camera consumed power.");
            office.Advance(245f);
            Require(office.Power == 0 && !office.DoorClosed && !game.Player.Video.On,
                "Blackout did not release the physical door and disable recording.");
            office.ToggleDoor();
            office.Select(4);
            Require(!office.DoorClosed && office.Cameras.Channel == 2, "Blackout still accepted a door or camera command.");
            Debug.Log("OFFICE_POWER_AND_SWITCHING_OK");

            bool graphical = SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            for (int channel = 0; channel < OfficeCameras.HauntFeedCount; channel++)
            {
                game.StartOffice(channel);
                office = game.Office;
                office.Select(channel);
                office.Advance(OfficeShift.HauntStart - 0.02f);
                Require(!office.Cameras.HauntArrived && office.Hour == 4, "The fifth figure arrived before the last ninety seconds.");
                office.Advance(0.02f);
                Require(office.Cameras.CanFilmFifth(), "The fifth figure could not be filmed on camera " + (channel + 1));
                if (graphical)
                    for (int frame = 0; frame < 4; frame++)
                        yield return null;
                Debug.Log("OFFICE_CAMERA_READY " + (channel + 1));
                if (graphical)
                {
                    float until = Time.unscaledTime + 1.15f;
                    while (Time.unscaledTime < until)
                        yield return null;
                }
                int other = (channel + 1) % OfficeCameras.Count;
                office.ToggleCamcorder();
                office.Select(other);
                office.Advance(4);
                Require(!office.Cameras.HauntOnScreen && !office.Captured && !game.Player.Video.Recording,
                    "A second camera carried or recorded the fifth figure.");
                office.Select(channel);
                office.Advance(1.45f);
                office.Select(other);
                office.Select(channel);
                office.Advance(2.95f);
                Require(!office.Captured && game.Player.Video.Recording, "A channel switch did not reset partial recording.");
                office.Advance(0.10f);
                Require(office.Captured && game.Save.OfficeEvidenceFiled && !game.Player.Video.Recording,
                    "Three uninterrupted seconds of camcorder footage did not file evidence.");
            }
            office = game.Office;
            office.Advance(OfficeShift.Duration - office.Elapsed + 0.25f);
            Require(game.Mode == GameMode.ShiftClear && office.Hour == 6 &&
                    game.ReportLine == "EVIDENCE FILED — COUNTY RECORDS, 11/86.",
                "Six o'clock with recorded evidence did not show the filed ending.");
            Debug.Log("OFFICE_FIFTH_AND_FILED_ENDING_OK");

            game.Retry();
            office = game.Office;
            Require(!office.Captured && game.Save.OfficeEvidenceFiled && game.TestMode,
                "Retry did not reset only the live shift evidence.");
            office.Advance(OfficeShift.Duration);
            Require(game.Mode == GameMode.ShiftEnded && office.Hour == 6 &&
                    game.ReportLine == "SHIFT COMPLETE — INVENTORY INCOMPLETE.",
                "Six o'clock without the figure did not show the incomplete ending.");
            Debug.Log("OFFICE_INCOMPLETE_ENDING_OK");

            EnterPracticeCode(game);
            Require(!game.TestMode, "Entering 2004 twice did not switch test mode off.");
            game.StartOffice(2);
            office = game.Office;
            var patrols = office.Patrols;
            var pip = patrols.Statue(Mascot.Pip);
            var pipRenderer = pip.Rig.Eyes;
            Require(!pipRenderer.enabled, "Pip was visible with the aisle torch off.");
            office.Select(1);
            office.Cameras.ToggleTorch();
            office.Advance(0);
            Require(pip.GetComponent<NavMeshAgent>().isStopped && pipRenderer.enabled, "The aisle torch did not reveal Pip in his normal patrol lane.");
            office.Select(0);
            office.Advance(0);
            Require(!pip.GetComponent<NavMeshAgent>().isStopped && !pipRenderer.enabled, "Pip was rendered on another camera.");
            var hollow = patrols.Statue(Mascot.Hollow);
            WarpOfficeActor(hollow, new Vector3(4.52f, 0, 6));
            office.Advance(18f);
            Require(!patrols.Threatening(Mascot.Hollow), "Blind Hollow approached without a sound.");
            office.ToggleDoor();
            Require(patrols.Threatening(Mascot.Hollow), "Hollow did not follow the sound of the office door.");
            Debug.Log("OFFICE_HOLLOW_DOOR_REACTION_OK");

            EnterPracticeCode(game);
            Require(game.TestMode && !patrols.Threatening(Mascot.Hollow),
                "Test mode did not cancel an active route toward the player.");
            game.Caught(hollow);
            Require(game.IsPlaying, "Test mode allowed a mascot to kill the player.");
            Vector3 barnabyStart = patrols.Statue(Mascot.Barnaby).transform.position;
            float routeDeadline = Time.unscaledTime + 21f;
            while (!patrols.LoftInspectionSeen && Time.unscaledTime < routeDeadline)
                yield return null;
            Require(patrols.LoftInspectionSeen &&
                    (patrols.Statue(Mascot.Barnaby).transform.position - barnabyStart).sqrMagnitude > 4 &&
                    !patrols.Threatening(Mascot.Milo),
                $"Incorrect patrol in test mode. Loft inspected {patrols.LoftInspectionSeen}, " +
                $"Barnaby moved from {barnabyStart} to {patrols.Statue(Mascot.Barnaby).transform.position}, " +
                $"Milo approaching {patrols.Threatening(Mascot.Milo)}.");
            Debug.Log("OFFICE_TEST_MODE_AND_LOFT_PATROL_OK");
            EnterPracticeCode(game);

            game.StartOffice(1);
            office = game.Office;
            office.Select(OfficeCameras.Aisle);
            office.Advance(58f);
            Require(office.Patrols.VentThreat && office.Patrols.PipPressure == 0,
                "The aisle camera did not freeze Pip, or it also stopped Barnaby.");
            office.ToggleDoor();
            Require(office.Patrols.VentThreat, "The office door blocked Barnaby's vent route.");
            float beforePulse = office.Power;
            office.PulseVent();
            Require(!office.Patrols.VentThreat && office.Power < beforePulse,
                "The vent pulse did not repel Barnaby and consume power.");
            office.Select(0);
            office.Advance(2f);
            Require(office.Patrols.PipPressure > 0, "Pip did not advance when the player switched away.");

            game.StartOffice(1);
            office = game.Office;
            var milo = office.Patrols.Statue(Mascot.Milo);
            WarpOfficeActor(milo, new Vector3(4.55f, 0, 5.40f));
            office.ToggleDoor();
            office.Advance(42f);
            float doorDeadline = Time.unscaledTime + 6.2f;
            while (game.IsPlaying && milo.transform.position.z > 1.3f && Time.unscaledTime < doorDeadline)
                yield return null;
            Require(game.IsPlaying && milo.transform.position.z > 0 && milo.transform.position.z <= 1.3f,
                "Milo did not wait outside the closed office door.");
            office.ToggleDoor();
            float attackDeadline = Time.unscaledTime + 7f;
            while (game.IsPlaying && Time.unscaledTime < attackDeadline)
                yield return null;
            Require(game.Mode == GameMode.Caught && game.LastMascot == Mascot.Milo,
                "An open door did not let the statue enter and trigger the old scare.");
            while (game.Mode == GameMode.Caught && Time.unscaledTime < attackDeadline + 6f)
                yield return null;
            Require(game.Mode == GameMode.Dead && game.Office != null, "The office scare skipped the existing death screen.");
            Debug.Log("OFFICE_PHYSICAL_DOOR_AND_DEATH_OK");
        }

        private static void WarpOfficeActor(Animatronic actor, Vector3 at)
        {
            var agent = actor.GetComponent<NavMeshAgent>();
            Require(NavMesh.SamplePosition(at, out NavMeshHit point, 1.2f, NavMesh.AllAreas) && agent.Warp(point.position),
                "No office test position for " + actor.Id);
            agent.ResetPath();
            Physics.SyncTransforms();
        }

        private static IEnumerable CaptureView(BarnGame game, string name)
        {
            yield return null;
            Camera camera = game.Player.View;
            var target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            var frame = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target };
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                var pixels = frame.GetPixels32();
                Require(Array.Exists(pixels, color => color.r > 25 || color.g > 25 || color.b > 25),
                    "Empty render of " + name);
                File.WriteAllBytes(Path.Combine(Application.temporaryCachePath, "barn-" + name + ".png"),
                    frame.EncodeToPNG());
                Debug.Log("Captured " + name + " in " + Application.temporaryCachePath);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Destroy(frame);
            }
        }

        private static IEnumerable VerifyTestCheckpoints(BarnGame game)
        {
            game.StartNight(1);
            SaveGame original = game.Save;
            game.ToggleTestPanel();
            if (!Debug.isDebugBuild)
            {
                Require(!game.TestPanelOpen && game.IsPlaying && !game.InTestSession,
                    "A normal build opened the Test Mode panel.");
                yield break;
            }

            Require(game.TestPanelOpen && !game.IsPlaying && Time.timeScale == 0,
                "The open panel did not suspend gameplay.");
            game.ToggleTestPanel();
            Require(game.IsPlaying && Time.timeScale == 1 && game.Save == original,
                "Closing an unused panel changed the run or left input suspended.");

            game.ToggleTestPanel();
            game.QueueTestCheckpoint(NightCheckpoint.ReelFrame, 1);
            yield return null;
            Require(game.InTestSession && game.Save != original && original.reelPins == 0 &&
                    game.Objectives.Complete && game.Save.HasReelPin(0) && !game.Save.HasReelPin(1) &&
                    game.World.Deck.Reel.Candidate == 1 && game.World.Deck.Reel.CanPin &&
                    !game.World.ArcadeAccess.AccessLampOn,
                "The second VHS cue did not restore its earlier pin, objective and locked breaker.");

            game.ToggleTestPanel();
            game.QueueTestCheckpoint(NightCheckpoint.ArcadeExit);
            yield return null;
            Require(game.IsAnnex && game.World.Annex.PassageClear && game.World.Annex.ExitClear &&
                    game.World.Annex.Recorded == ArcadeAnnex.SiteCount && game.World.Annex.Statues.Length == 2,
                "The arcade exit checkpoint did not restore the linked area, statues and footage.");
            foreach (ArcadeStatue statue in game.World.Annex.Statues)
            {
                game.Caught(statue);
                Require(game.IsPlaying, "An arcade mascot killed the player at an F9 checkpoint.");
            }
            game.EndFromExit();
            Require(game.ContinueToOffice && game.Save.ArcadeTestimoniesFiled && !original.ArcadeTestimoniesFiled,
                "The arcade exit did not file testimony in the test session.");

            game.ToggleTestPanel();
            game.QueueTestCheckpoint(NightCheckpoint.OfficeRecording);
            yield return null;
            Require(game.Office.Cameras.HauntArrived && game.Office.Cameras.CanFilmFifth() &&
                    game.Player.Video.Recording && game.Player.Video.Progress > 0 && !game.Office.Captured,
                "The office checkpoint did not restore a partial recording on the correct feed.");

            game.ToggleTestPanel();
            game.QueueTestCheckpoint(NightCheckpoint.OfficeFiledReport);
            yield return null;
            Require(game.Mode == GameMode.ShiftClear && game.Office.Captured && game.Save.OfficeEvidenceFiled &&
                    !original.OfficeEvidenceFiled,
                "The office checkpoint did not produce an isolated filed report.");

            game.ToggleTestPanel();
            game.QueueTestAction(NightTestAction.Restart);
            yield return null;
            Require(game.IsPlaying && game.Office == null && game.Objectives.Count == 0 &&
                    game.Save.reelPins == 0 && !game.Save.OfficeEvidenceFiled,
                "Restart left unrelated checkpoint progress in Night 1.");
            game.Caught(game.World.Root.GetComponentInChildren<Animatronic>());
            Require(game.IsPlaying && game.TestMode, "A normal mascot catch bypassed F9 protection.");
            game.ToggleTestPanel();
            game.QueueTestAction(NightTestAction.Catch);
            yield return null;
            Require(game.Mode == GameMode.Caught && game.LastMascot.HasValue,
                "Kill me now did not enter the real mascot capture sequence.");
        }

        private static void EnterPracticeCode(BarnGame game)
        {
            if (Debug.isDebugBuild)
            {
                foreach (char digit in "2004")
                    game.PracticeDigit(digit);
            }
            else
                game.TogglePracticeForSmoke();
        }

        private static void VerifyControls()
        {
            string prefix = "playbarn.smoke." + Guid.NewGuid().ToString("N") + ".";
            var controls = new ControlBindings(prefix);
            try
            {
                Require(controls.Key(WatchAction.Forward) == KeyCode.W &&
                        controls.Key(WatchAction.Video) == KeyCode.V,
                    "The default bindings were not loaded.");
                Require(!controls.TryBind(WatchAction.Torch, KeyCode.W) &&
                        !controls.TryBind(WatchAction.Torch, KeyCode.Escape) &&
                        controls.TryBind(WatchAction.Torch, KeyCode.F7),
                    "Binding did not reject duplicates and accept a free key.");
                var reloaded = new ControlBindings(prefix);
                Require(reloaded.Key(WatchAction.Torch) == KeyCode.F7,
                    "The new key did not survive loading from PlayerPrefs.");
                reloaded.Reset();
                Require(new ControlBindings(prefix).Key(WatchAction.Torch) == KeyCode.F,
                    "Reset did not restore and save default bindings.");
            }
            finally
            {
                controls.Reset();
            }
            Debug.Log("CONTROLS_BINDINGS_OK");
        }

        private static IEnumerable VerifyOfficeReel(BarnGame game)
        {
            if (game.Mode == GameMode.Title)
            {
                game.PlayFromTitle(true);
                Require(game.Mode == GameMode.Title, "The title shortcut bypassed the evidence reel.");
            }
            game.StartNight(1);
            var deck = game.World.Deck;
            var reel = deck.Reel;
            var breaker = game.World.ArcadeAccess;
            var annex = game.World.Annex;
            FirstPerson player = game.Player;
            bool graphical = SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            deck.Use(player);
            Require(!reel.Inserted && !breaker.AccessLampOn && !game.TryOpenArcadePassage(breaker),
                "The tape or wing opened before the five collectibles.");
            var hall = new Vector3((ArcadeAnnex.HallLeft + ArcadeAnnex.HallRight) / 2, 0.03f, -5.8f);
            var lobby = annex.Point(new Vector3(0, 0.03f, -28.1f));
            player.Unhide(hall, 180);
            Require(!WalkStraight(player, lobby), "The closed lobby shutter did not block the player.");

            var memos = game.World.Root.GetComponentsInChildren<Readable>();
            foreach (string key in new[] { "memo.child", "memo.watchman", "memo.unmapped" })
            {
                var memo = Array.Find(memos, item => item.TextKey == key);
                Require(memo != null, "The noticeboard is missing " + key);
                memo.Use(player);
                Require(game.Message == Words.Get(key), "Interacting with the office note did not display it.");
            }
            game.World.Root.GetComponentInChildren<Drawer>().Use(player);
            Evidence first = game.World.Evidence[0].Kind;
            foreach (EvidencePickup item in game.World.Evidence)
                item.Use(player);
            Require(game.Message == Words.Get("story.pickup." + first),
                "Rapid pickups replaced the first queued story caption.");
            Require(game.IsPlaying && game.Objectives.Count == 5 && game.Save.clearedNights == 0 &&
                    !game.Save.ArcadeReelUnlocked && !breaker.AccessLampOn &&
                    game.ClipboardFooter == "reel.clipboard",
                "The five items did not lead to the office tape.");

            player.enabled = false;
            AimAtReel(player, deck);
            Require(Physics.Raycast(player.Eyes, player.View.transform.forward, out RaycastHit hit, 2.25f,
                    BarnLayers.Occlusion, QueryTriggerInteraction.Ignore) &&
                    hit.collider.GetComponentInParent<VhsDeck>() == deck,
                "The existing office deck could not be targeted through the interaction ray.");
            deck.Use(player);
            Require(reel.Inserted && reel.Playing && deck.Reviewing, "The office deck did not start the reel.");
            deck.UpdateReel(1.5f);
            float progress = reel.Position;
            Require(progress > 30 && progress < 80, "The reel time did not advance in compressed playback.");
            deck.Alternate(player);
            Require(game.Save.reelPins == 0, "Playback unexpectedly pinned a frame.");

            player.Unhide(new Vector3(4, 0, 1), 0);
            deck.UpdateReel(3);
            Require(reel.Position == progress && reel.Playing, "Leaving the office advanced or reset the reel.");
            AimAtReel(player, deck);
            deck.UpdateReel(0.5f);
            Require(reel.Position > progress && reel.Playing, "Returning did not resume the same reel.");
            deck.Use(player);
            progress = reel.Position;
            deck.UpdateReel(5);
            Require(!reel.Playing && reel.Position == progress, "Interact did not pause playback.");
            reel.Scrub(-1, 0.2f);
            Require(reel.Position < progress, "Rewind did not move backward.");
            deck.Alternate(player);
            Require(game.Save.reelPins == 0 && !breaker.AccessLampOn, "A regular frame unlocked the breaker.");

            for (int cue = 0; cue < ReelAnomalies.Count; cue++)
            {
                float delta = ReelAnomalies.Timecode(cue) - reel.Position;
                reel.Scrub(Mathf.Sign(delta), Mathf.Abs(delta) / OfficeReel.ScrubSpeed);
                deck.UpdateReel(0);
                Require(reel.CanPin && reel.Candidate == cue, "The requested timecode did not expose its anomaly.");
                if (graphical)
                    for (int frame = 0; frame < 4; frame++)
                        yield return null;
                Debug.Log("REEL_FRAME_READY " + ReelAnomalies.Clock(reel.Position + 0.01f));
                float frameUntil = Time.unscaledTime + (graphical ? 1.4f : 0);
                while (Time.unscaledTime < frameUntil)
                    yield return null;

                deck.Alternate(player);
                string entry = ReelAnomalies.ArchiveEntry(cue);
                Require(game.Save.HasReelPin(cue) && entry.StartsWith("[ " + ReelAnomalies.Clock(
                        ReelAnomalies.Timecode(cue)) + " — ", StringComparison.Ordinal) && entry.EndsWith(" ]", StringComparison.Ordinal),
                    "An anomaly was not filed with the canonical timecode and brackets.");
                if (cue < ReelAnomalies.Count - 1)
                {
                    deck.Alternate(player);
                    Require(!reel.CanPin && !breaker.AccessLampOn && !game.Save.ArcadeReelUnlocked,
                        "An incomplete reel or a duplicate pin unlocked the arcade.");
                }
            }

            Require(reel.Ready && game.Save.HasTape(1) && breaker.AccessLampOn &&
                    game.Objectives.Count == 5 && game.IsPlaying && !game.IsBarnArcade &&
                    Words.Get(game.ClipboardFooter) == "THE ARCADE FLOOR — REEL 10/86",
                "Pinning all three did not light the Arcade Floor breaker.");
            if (graphical)
                for (int frame = 0; frame < 4; frame++)
                    yield return null;
            Debug.Log("REEL_ARCADE_PREVIEW_READY");
            float previewUntil = Time.unscaledTime + (graphical ? 1.4f : 0);
            while (Time.unscaledTime < previewUntil)
                yield return null;

            Vector3 approach = breaker.transform.position - breaker.transform.forward * 1.3f;
            var route = new NavMeshPath();
            Require(NavMesh.SamplePosition(player.transform.position, out NavMeshHit deskFloor, 0.75f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(approach, out _, 1.9f, NavMesh.AllAreas),
                "The desk or breaker did not have a navigable approach.");
            Require(NavMesh.SamplePosition(approach, out NavMeshHit breakerFloor, 1.9f, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(deskFloor.position, breakerFloor.position, NavMesh.AllAreas, route) &&
                    route.status == NavMeshPathStatus.PathComplete, "The lit breaker was not reachable from the desk.");
            player.Unhide(breakerFloor.position, 0);
            player.View.transform.rotation = Quaternion.LookRotation(breaker.transform.position - player.Eyes);
            Physics.SyncTransforms();
            Require(Physics.Raycast(player.Eyes, player.View.transform.forward, out hit, 2.25f,
                        BarnLayers.Occlusion, QueryTriggerInteraction.Ignore) &&
                    hit.collider.GetComponentInParent<BreakerBox>() == breaker,
                "The lit breaker was not selectable through the interaction ray.");
            breaker.Use(player);
            Require(game.IsPlaying && annex.Open && game.Save.clearedNights == 0 && game.Player == player &&
                    game.Objectives.Count == 5 && game.World.Deck == deck,
                "The lit breaker did not open the passage in the same shift.");
            float shutterDeadline = Time.time + 2.8f;
            while (!annex.PassageClear && Time.time < shutterDeadline)
                yield return null;
            Require(annex.PassageClear, "The lobby shutter did not physically open.");
            for (int frame = 0; frame < 4; frame++)
                yield return null;
            player.Unhide(hall, 180);
            Require(WalkStraight(player, lobby) && game.IsAnnex && game.EvidenceSlot == 2,
                $"The player could not walk from the office through the opened shutter at {player.transform.position}.");
            Require(NavMesh.SamplePosition(lobby, out NavMeshHit lobbyFloor, 1, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(deskFloor.position, lobbyFloor.position, NavMesh.AllAreas, route) &&
                    route.status == NavMeshPathStatus.PathComplete,
                "The connected passage cannot carry mascots between the wings.");
            Require(game.World.Root.GetComponentsInChildren<Animatronic>().Length == 4 && annex.Statues.Length == 2 &&
                    Array.TrueForAll(annex.Statues, actor => actor.GetComponent<NavMeshAgent>().isOnNavMesh),
                "The transition dropped the original mascots or the new statues have no navigation.");
            if (graphical)
            {
                for (int frame = 0; frame < 4; frame++)
                    yield return null;
                Debug.Log("LINKED_ARCADE_LOBBY_VIEW");
                float viewUntil = Time.unscaledTime + 1.1f;
                while (Time.unscaledTime < viewUntil)
                    yield return null;
            }
            ArcadeStatue entryClaw = annex.Statues[0];
            ArcadeStatue entrySwitch = annex.Statues[1];
            Require(entryClaw.Kind == ArcadeStatueKind.Claw && entrySwitch.Kind == ArcadeStatueKind.Switch,
                "The linked arcade did not spawn the two supplied mascots.");
            Require(WalkStraight(player, hall) && !game.IsBarnArcade && game.Player == player,
                "The player could not walk back into the same office.");
            AimAtReel(player, deck);
            Require(reel.Ready && reel.Position == ReelAnomalies.Timecode(2) && game.World.Deck == deck,
                "Returning from the arcade lost the tape, its evidence or its position.");
            Debug.Log("OFFICE_REEL_CHAIN_OK");

            foreach (object frame in VerifyArcadeStatues(game))
                yield return frame;
            player.Unhide(lobby, 180);
            game.EndFromExit();
            Require(game.IsPlaying && !annex.ExitOpen, "The arcade exit opened without its three recordings.");
            VerifyRecordingSites(game);
            Require(annex.ExitOpen && annex.Recorded == 3 && game.IsPlaying &&
                    game.Save.RecordingCount(2) == 3, "The three footage sites did not release the rear arcade door.");
            float exitDeadline = Time.time + 2.5f;
            while (!annex.ExitClear && Time.time < exitDeadline)
                yield return null;
            player.Unhide(annex.Point(new Vector3(27, 0.03f, 28.2f)), 180);
            Require(annex.ExitClear && WalkStraight(player, annex.Point(new Vector3(27, 0.03f, 31.2f))),
                "The recorded arcade exit did not physically open.");
            yield return null;
            Require(game.Mode == GameMode.ShiftClear && game.Save.clearedNights == 1 &&
                    game.Save.ArcadeTestimoniesFiled && game.ReportLine == Words.Get("report.clear.note"),
                "Leaving through the arcade exit did not file the three recordings and the ending.");
            Debug.Log("LINKED_ARCADE_CHAIN_OK");
            if (graphical)
            {
                float viewUntil = Time.unscaledTime + 1.1f;
                while (Time.unscaledTime < viewUntil)
                    yield return null;
            }
        }

        private static bool WalkStraight(FirstPerson player, Vector3 goal)
        {
            Physics.SyncTransforms();
            var body = player.GetComponent<CharacterController>();
            for (int step = 0; step < 130; step++)
            {
                Vector3 offset = goal - player.transform.position;
                offset.y = 0;
                if (offset.sqrMagnitude < 0.08f * 0.08f)
                    return true;
                Vector3 before = player.transform.position;
                body.Move(Vector3.ClampMagnitude(offset, 0.13f));
                if ((player.transform.position - before).sqrMagnitude < 0.00001f)
                {
                    if (Physics.Raycast(before + Vector3.up * 0.50f, offset.normalized, out RaycastHit hit, 0.75f,
                        BarnLayers.Occlusion, QueryTriggerInteraction.Ignore))
                        Debug.Log($"PASSAGE_BLOCKED {before} {hit.collider.transform.parent.name}/{hit.collider.name}");
                    return false;
                }
            }
            return false;
        }

        private static IEnumerable VerifyArcadeStatues(BarnGame game)
        {
            ArcadeAnnex annex = game.World.Annex;
            FirstPerson player = game.Player;
            Vector3 playerAt = annex.Point(new Vector3(0, 0.03f, -25.6f));
            foreach (ArcadeStatue actor in annex.Statues)
            {
                Warp(actor, annex.Point(new Vector3(0, 0, -22.58f)));
                actor.GetComponent<NavMeshAgent>().ResetPath();
                player.Unhide(playerAt, 180f);
                actor.transform.rotation = Quaternion.LookRotation(playerAt - actor.transform.position);
                player.AimForTest(actor.transform.position + Vector3.up * 1.05f);
                Physics.SyncTransforms();
                if (actor.Kind == ArcadeStatueKind.Claw)
                {
                    player.Torch.Extinguish();
                    player.Torch.Toggle();
                    Require(actor.LitByTorch(player),
                        $"The retreat test has no clear beam from {player.Eyes} to Claw at {actor.transform.position}.");
                    float until = Time.time + 1f;
                    while (!actor.RuleTellPlaying && Time.time < until)
                        yield return null;
                    Require(actor.RuleTellPlaying, "The flashlight did not start Claw's retreat tell.");
                    player.Torch.Extinguish();
                    yield return null;
                    Require(!actor.RuleTellPlaying, "Claw's grind continued after the beam left.");
                }
                bool power = annex.Circuit.On;
                game.Noise.Emit(playerAt, 10f, NoiseKind.Footstep);
                yield return null;
                Require(power == annex.Circuit.On, "A mascot pulled the arcade breaker during ordinary pursuit.");
                actor.CancelPlayerTracking();
                player.Unhide(ArcadeFloor.Start, 0);
            }
        }

        private static void Warp(ArcadeStatue actor, Vector3 at)
        {
            Require(NavMesh.SamplePosition(at, out NavMeshHit floor, 2f, NavMesh.AllAreas) &&
                    actor.GetComponent<NavMeshAgent>().Warp(floor.position), "No navigable test position for " + actor.Kind);
        }

        private static IEnumerable VerifyArcadeHideChecks(BarnGame game)
        {
            foreach (ArcadeStatueKind kind in new[] { ArcadeStatueKind.Claw, ArcadeStatueKind.Switch })
            {
                game.ReturnToTitle();
                game.PlayFromTitle(true);
                game.Lore.Tick(game.Lore.StartedAt + LoreCard.ReadTime + LoreCard.FadeTime + 0.1f);
                var annex = game.World.Annex;
                FirstPerson player = game.Player;
                player.enabled = false;
                var spot = game.World.Hides.Find(hide => annex.Contains(hide.SearchPoint) && hide.Kind == "crate");
                ArcadeStatue actor = annex.Statues[(int)kind];
                player.Hide(spot);
                Warp(actor, spot.SearchPoint);
                actor.GetComponent<NavMeshAgent>().ResetPath();
                Physics.SyncTransforms();
                Vector3 start = actor.transform.position;
                Vector3 look = Vector3.up * 0.65f;
                bool obstructed = Physics.Linecast(start + look, spot.SearchPoint + look,
                    out RaycastHit obstruction, BarnLayers.Occlusion, QueryTriggerInteraction.Ignore);

                float until = Time.time + 3.5f;
                while (game.IsPlaying && Time.time < until)
                    yield return null;
                Require(game.Mode == GameMode.Caught && game.LastStatue == kind,
                    $"{kind} did not inspect the occupied crate. Start {start}, approach {spot.SearchPoint}, " +
                    $"end {actor.transform.position}, obstruction {(obstructed ? obstruction.collider.name : "clear")}, " +
                    $"mode {game.Mode}, captor {game.LastStatue}.");
                string scare = kind == ArcadeStatueKind.Claw ? "Claw_Jumpscare" : "Switch_ElectricalScreech";
                string deathLine = kind == ArcadeStatueKind.Claw ? "Claw_v2_5" : "Switch_v2_4";
                Require(game.ArcadeVoices.CaptureClip == scare, kind + " did not use the supplied catch sound.");
                until = Time.unscaledTime + 20f;
                while ((game.Mode != GameMode.Dead || game.ArcadeVoices.CaptureClip != deathLine) &&
                    Time.unscaledTime < until)
                    yield return null;
                Require(game.Mode == GameMode.Dead && game.ArcadeVoices.CaptureClip == deathLine,
                    kind + " did not finish the scare and play its death line.");
                while (game.ArcadeVoices.CapturePlaying && Time.unscaledTime < until)
                    yield return null;
                Require(game.World.Annex.Recorded == 0 && game.Save.RecordingCount(2) == 3 &&
                        game.Save.ArcadeTestimoniesFiled,
                    "A fresh arcade run inherited old footage or lost its archived testimony.");
                Debug.Log("ARCADE_HIDE_CHECK_OK " + kind);
            }
        }

        private static void AimAtReel(FirstPerson player, VhsDeck deck)
        {
            Vector3 front = deck.ScreenCenter - deck.transform.forward * 1.25f;
            front.y = 0.02f;
            player.Unhide(front, 0);
            player.View.transform.rotation = Quaternion.LookRotation(deck.ScreenCenter - player.Eyes);
            Physics.SyncTransforms();
        }

        private static void VerifySpeakerLog(BarnGame game)
        {
            game.StartNight(1);
            Require(!game.Save.HasFiledEvidence(1, Evidence.Doll), "An uncollected item showed in the archive.");
            var item = game.World.Evidence.Find(evidence => evidence.Kind == Evidence.Doll);
            item.Use(game.Player);
            Require(game.Save.HasFiledEvidence(1, Evidence.Doll) &&
                    !game.Save.HasFiledEvidence(2, Evidence.Doll) &&
                    Words.Get("beat.1.Doll").Length > 10,
                "Collected evidence did not produce its speaker log entry in the correct shift.");
            game.Retry();
            Require(!game.Objectives.Has(Evidence.Doll) && game.Save.HasFiledEvidence(1, Evidence.Doll),
                "Retry lost the evidence archive or skipped the collectible.");
            string file = Path.Combine(Path.GetTempPath(), "barn-speaker-" + Guid.NewGuid() + ".json");
            try
            {
                Require(game.Save.FileMascotEncounter(Mascot.Hollow, false) &&
                        !game.Save.FileMascotEncounter(Mascot.Hollow, false) &&
                        game.Save.FileMascotEncounter(Mascot.Hollow, true),
                    "Mascot testimony did not distinguish approaches and captures or deduplicate repeated events.");
                game.Save.Write(file);
                var archived = SaveGame.Load(file);
                Require(archived.HasFiledEvidence(1, Evidence.Doll) &&
                        archived.HasMascotEncounter(Mascot.Hollow, false) &&
                        archived.HasMascotEncounter(Mascot.Hollow, true),
                    "The speaker log did not survive save/load.");
            }
            finally
            {
                File.Delete(file);
            }
            var olderSave = new SaveGame { clearedNights = 1 };
            Require(olderSave.HasFiledEvidence(1, Evidence.Key) && !olderSave.HasFiledEvidence(2, Evidence.Key),
                "A previously completed shift did not backfill its evidence log.");
            Debug.Log("MUSE_SPEAKER_LOG_OK");
        }

        private static IEnumerable VerifyBraceDuration(BarnGame game)
        {
            foreach (bool arcade in new[] { false, true })
            {
                if (arcade)
                    game.StartBarnArcade();
                else
                    game.StartNight(1);
                foreach (Animatronic actor in game.World.Root.GetComponentsInChildren<Animatronic>())
                    actor.enabled = false;

                var wingDoor = arcade ? null : game.World.Doors[0];
                if (wingDoor != null)
                    Require(BarnUI.DeathTip(Mascot.Hollow, wingDoor).Contains("6 seconds"),
                        "Hollow's death tip reported the wrong duration.");
                var slidingDoor = arcade ? game.World.SlideDoors[0] : null;
                Interactable door = (Interactable)wingDoor ?? slidingDoor;
                float began = Time.time;
                door.Alternate(game.Player);
                do
                {
                    Require(arcade ? slidingDoor.IsBarred : wingDoor.IsBarred, "A brace released before twelve seconds.");
                    yield return null;
                }
                while (Time.time - began < 5.95f);
                while (Time.time - began < 6.05f)
                    yield return null;

                Require(!(arcade ? slidingDoor.IsBarred : wingDoor.IsBarred),
                    "A brace held for longer than six seconds.");
                door.Use(game.Player);
                Require(arcade ? slidingDoor.GetComponent<BarnArcade.Environment.BarnManualDoor>().TargetOpen : wingDoor.IsOpen,
                    "The door did not open after the brace released.");
            }

            Debug.Log("MUSE_BRACE_SIX_SECONDS_OK");
        }

        private static IEnumerable VerifyMissingContent(BarnGame game)
        {
            const string absent = "muse.absent_content";
            const string badFormat = "hud.throws";
            Require(Words.Get(absent) == "[" + absent + "]" &&
                    Words.Format(badFormat) == "[" + badFormat + "]",
                "Missing text and invalid format did not return readable fallbacks.");
            int warnings = 0;
            void Count(string message, string trace, LogType kind)
            {
                if (kind == LogType.Warning && message.Contains(absent))
                    warnings++;
            }
            Application.logMessageReceived += Count;
            try
            {
                game.Audio.Play(absent, Vector3.zero);
                game.Audio.Play(absent, Vector3.zero);
                Require(game.Audio.Clip(absent) == null && warnings == 1,
                    "Missing effects were not skipped or flooded the console.");
            }
            finally
            {
                Application.logMessageReceived -= Count;
            }

            var library = Resources.Load<MascotVoiceLibrary>("BarnArcade/MascotVoices");
            var speech = library.speech;
            var screams = library.screams;
            var pipScream = library.pipScare;
            var pipMetal = library.pipMetal;
            try
            {
                library.speech = null;
                library.screams = Array.Empty<AudioClip>();
                library.pipScare = null;
                library.pipMetal = null;
                game.StartNight(1);
                var actors = game.World.Root.GetComponentsInChildren<Animatronic>();
                foreach (Animatronic actor in actors)
                    actor.Voice.BeginEncounter();
                game.Caught(Array.Find(actors, actor => actor.Id == Mascot.Pip));
                float deadline = Time.unscaledTime + 4;
                while (game.Mode == GameMode.Caught && Time.unscaledTime < deadline)
                    yield return null;
                Require(game.Mode == GameMode.Dead, "Pip's silent scare did not proceed to the death screen.");
            }
            finally
            {
                library.speech = speech;
                library.screams = screams;
                library.pipScare = pipScream;
                library.pipMetal = pipMetal;
            }

            Debug.Log("MUSE_MISSING_CONTENT_OK");
        }

        private static void VerifyVariantFootsteps(BarnGame game)
        {
            game.StartNight(1);
            foreach (Surface surface in Enum.GetValues(typeof(Surface)))
            {
                var clips = new HashSet<AudioClip>();
                for (int variant = 0; variant < FootstepPattern.Variants; variant++)
                    Require(clips.Add(game.Audio.Clip("foot_" + surface + variant)), "A footstep clip was duplicated.");
                Require(clips.Count == 5 && !clips.Contains(null), "A floor did not have five steps.");

                var selection = new FootstepPattern();
                string previous = null;
                for (int i = 0; i < 64; i++)
                {
                    var cue = selection.Next(surface, 1, 0.5f);
                    Require(cue.Clip != previous && cue.Pitch >= 0.9f && cue.Pitch <= 1.1f &&
                            cue.Gain >= 0.469f && cue.Gain <= 0.531f, "Footstep variation was outside its range.");
                    previous = cue.Clip;
                }
            }

            game.Player.Step(false, false);
            game.Player.Step(false, false);
            var sounds = Array.FindAll(game.GetComponentsInChildren<AudioSource>(), source => source.isPlaying &&
                source.clip != null && source.clip.name.StartsWith("foot_", StringComparison.Ordinal));
            Require(sounds.Length == 2 && sounds[0].clip != sounds[1].clip &&
                    Array.TrueForAll(sounds, source => source.spatialBlend == 1),
                "Actual walking did not use two different positional footsteps.");
            Debug.Log("MUSE_VARIANT_FOOTSTEPS_OK");
        }

        private static IEnumerable VerifyHollowHiding(BarnGame game)
        {
            game.StartNight(1);
            var mascots = game.World.Root.GetComponentsInChildren<Animatronic>();
            var hollow = Array.Find(mascots, actor => actor.Id == Mascot.Hollow);
            foreach (Animatronic actor in mascots)
                if (actor != hollow)
                    actor.enabled = false;

            var agent = hollow.GetComponent<NavMeshAgent>();
            var path = new NavMeshPath();
            HideSpot selected = null;
            foreach (HideSpot spot in game.World.Hides)
            {
                if (!NavMesh.SamplePosition(spot.SearchPoint, out NavMeshHit approach, 0.70f, NavMesh.AllAreas))
                    continue;
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 6;
                    var offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 2.75f;
                    if (!NavMesh.SamplePosition(approach.position + offset, out NavMeshHit near, 0.55f, NavMesh.AllAreas) ||
                        BakedPools.WingAt(near.position) != BakedPools.WingAt(spot.SearchPoint) ||
                        !NavMesh.CalculatePath(near.position, approach.position, NavMesh.AllAreas, path) ||
                        path.status != NavMeshPathStatus.PathComplete || !agent.Warp(near.position))
                        continue;
                    selected = spot;
                    break;
                }
                if (selected != null)
                    break;
            }

            Require(selected != null, "Unable to stage Hollow beside a reachable hiding spot.");
            selected.Use(game.Player);
            float listenUntil = Time.time + 0.5f;
            while (Time.time < listenUntil)
            {
                Require(game.Player.IsHidden && game.IsPlaying && hollow.State == MascotState.Patrol &&
                        !hollow.CanSee(game.Player), "Hollow detected a silent player in cover.");
                yield return null;
            }

            game.Noise.Emit(game.Player.Eyes, 7.8f);
            Require(hollow.State == MascotState.Patrol, "Hollow inspected a hide without a player rustle.");
            game.Player.RustleInHiding();
            Require(hollow.State == MascotState.Investigate &&
                    Mathf.Approximately(agent.speed, hollow.Brain.Walk * hollow.Difficulty),
                "Hollow did not walk to the exact hiding spot after hearing the player.");

            float deadline = Time.time + 7.4f;
            while (game.IsPlaying && Time.time < deadline)
                yield return null;
            Require(game.Mode == GameMode.Caught && game.LastMascot == Mascot.Hollow,
                "Hollow did not reach and search the occupied hiding place.");
            Debug.Log("MUSE_HOLLOW_HIDE_OK");
        }

        private static void VerifyAmbience(BarnGame game)
        {
            AudioSource hum = Array.Find(game.GetComponentsInChildren<AudioSource>(),
                source => source.name == "Air conditioning");
            Require(hum.spatialBlend == 1 && hum.isPlaying, "The distant room hum was not positional and running.");
            Require(FirstPerson.SurfaceUnderfoot(new Vector3(6.5f, 0.2f, 19.8f)) == Surface.Wood &&
                    FirstPerson.SurfaceUnderfoot(new Vector3(15.5f, 0.02f, 39.5f)) == Surface.Steel,
                "Wood and metal floor colliders did not pick distinct steps.");
            Require(game.Audio.Clip("foot_Dirt0") != game.Audio.Clip("foot_Dirt1"),
                "Dirt footsteps did not have both samples.");
            float due = game.Ambience.NextNoiseAt;
            Require(due - Time.time >= 14.9f && due - Time.time <= 40,
                "The first ambience cue was not scheduled at 15 to 40 seconds.");
            game.Ambience.Tick(due);
            Require(game.Ambience.NextNoiseAt - due >= 15 && game.Ambience.NextNoiseAt - due <= 40 &&
                    Array.Exists(game.GetComponentsInChildren<AudioSource>(), source => source.isPlaying &&
                        source.spatialBlend == 1 && (source.clip.name == BarnCues.DistantMetal ||
                                                    source.clip.name == BarnCues.CabinetCrack)),
                "The ambience timer did not play and reschedule a positional sound.");

            var actor = game.World.Root.GetComponentInChildren<Animatronic>();
            var player = game.Player;
            Vector3 spawn = player.transform.position;
            player.Unhide(actor.transform.position, 0);
            game.Ambience.Tick(Time.time);
            Require(!hum.isPlaying, "The background hum kept playing beside a mascot.");
            player.Unhide(spawn, 0);
            game.Ambience.Tick(Time.time);
            Require(hum.isPlaying, "The hum did not resume after leaving the danger radius.");
            Debug.Log("POSITIONAL_AUDIO_OK");
        }

        private static IEnumerable VerifySight(BarnGame game)
        {
            game.StartBarnArcade();
            FirstPerson player = game.Player;
            var actors = game.World.Root.GetComponentsInChildren<Animatronic>();
            var crew = Array.FindAll(actors, actor => actor.Id != Mascot.Hollow);
            var hollow = Array.Find(actors, actor => actor.Id == Mascot.Hollow);
            var pip = Array.Find(actors, actor => actor.Id == Mascot.Pip);
            Require(NavMesh.SamplePosition(new Vector3(-7, 0, -25), out NavMeshHit floor, 0.6f, NavMesh.AllAreas),
                "Cannot stage a sight test in the clear front lobby.");

            foreach (Animatronic actor in actors)
            {
                var agent = actor.GetComponent<NavMeshAgent>();
                Require(agent.Warp(floor.position), "Cannot move the sight test actor to the lobby.");
                agent.updatePosition = false;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
                actor.transform.rotation = Quaternion.Euler(0, 270, 0);
            }

            player.Unhide(floor.position + Vector3.right * 27, 270);
            yield return null;
            yield return null;
            foreach (Animatronic actor in actors)
            {
                AudioSource source = actor.Voice.Source;
                Require(source.spatialBlend == 1 && source.rolloffMode == AudioRolloffMode.Logarithmic &&
                        source.minDistance == 2 && source.maxDistance == 25 && source.mute,
                    actor.Id + " did not enforce the three-dimensional twenty-five-metre audio limit.");
            }
            var pipBody = pip.Rig.Parts.GetComponentInChildren<MeshRenderer>();
            Require(!pipBody.enabled && pip.Rig.Parts.wheels.Length == 0 && !pip.Voice.Source.isPlaying,
                "Pip should have the replacement wheel-free rig and no idle audio.");
            player.Unhide(floor.position + Vector3.right * 13, 270);
            player.Torch.Toggle();
            yield return null;
            yield return null;
            Require(pipBody.enabled && pip.GetComponent<NavMeshAgent>().isStopped,
                "The flashlight did not reveal and stop Pip.");
            player.Torch.Extinguish();
            yield return null;
            yield return null;
            Require(!pipBody.enabled && !pip.GetComponent<NavMeshAgent>().isStopped,
                "Pip did not disappear and resume motion after the beam moved away.");
            Require(!hollow.CanSee(player) && hollow.State == MascotState.Patrol,
                "Hollow reacted to a stationary player in his line of sight.");
            game.Noise.Emit(floor.position + Vector3.right * 5, 20);
            Require(hollow.State == MascotState.Patrol, "Hollow reacted to a non-footstep, non-door sound.");
            game.Noise.Emit(floor.position + Vector3.right * 5, 20, NoiseKind.Door);
            Require(hollow.State == MascotState.Investigate &&
                    Mathf.Approximately(hollow.GetComponent<NavMeshAgent>().speed, hollow.Brain.Walk * hollow.Difficulty) &&
                    IsClipPlaying(hollow, "hollow"),
                "Hollow did not investigate a door at walking speed with his own voice.");
            game.Noise.Emit(floor.position, 20, NoiseKind.Footstep);
            float searchDeadline = Time.time + 1f;
            while (hollow.State != MascotState.Search && Time.time < searchDeadline)
                yield return null;
            Require(hollow.State == MascotState.Search, "Hollow did not search around the last footstep.");
            Debug.Log("HOLLOW_SOUND_OK");
            Debug.Log("PIP_TORCH_WALK_OK");
            Debug.Log("MASCOT_AUDIO_RANGE_OK");

            var worldText = game.World.Root.GetComponentsInChildren<TMPro.TextMeshPro>();
            Require(Array.FindAll(worldText, sign => sign.text == Words.Get("arcade.label.barn_arcade")).Length == 1 &&
                    Array.TrueForAll(worldText, sign => sign.font.name == "MetalMania-SDF") &&
                    game.World.Root.GetComponentsInChildren<TextMesh>().Length == 0,
                "The arcade signage did not use the expected single TMP front title and Metal Mania font.");
            Debug.Log("TMP_SIGNAGE_OK");

            player.Unhide(floor.position + Vector3.right * 16, 270);
            Physics.SyncTransforms();
            foreach (Animatronic actor in crew)
                Require(!actor.CanSee(player), actor.Id + " saw beyond fifteen metres.");

            player.Unhide(floor.position + Vector3.right * 13, 270);
            foreach (Animatronic actor in crew)
                actor.transform.rotation = Quaternion.Euler(0, 144, 0);
            Physics.SyncTransforms();
            foreach (Animatronic actor in crew)
                Require(!actor.CanSee(player), actor.Id + " saw outside the ninety degree cone.");

            var wall = new GameObject("Sight test wall");
            wall.transform.SetParent(game.World.Root, false);
            wall.transform.position = floor.position + new Vector3(6, 1.5f, 0);
            wall.AddComponent<BoxCollider>().size = new Vector3(0.25f, 3, 4);
            foreach (Animatronic actor in crew)
                actor.transform.rotation = Quaternion.Euler(0, 90, 0);
            Physics.SyncTransforms();
            foreach (Animatronic actor in crew)
                Require(!actor.CanSee(player), actor.Id + " saw through a solid wall.");
            wall.SetActive(false);
            Physics.SyncTransforms();
            foreach (Animatronic actor in crew)
                Require(actor.CanSee(player), actor.Id + " did not see the player in the cone.");

            foreach (object frame in WaitForChase(crew))
                yield return frame;
            float began = Time.time;
            Require(Array.TrueForAll(crew, actor => IsClipPlaying(actor, actor.Id.ToString().ToLowerInvariant())),
                "The first sightings did not each start the corresponding spoken line.");
            foreach (Animatronic actor in crew)
            {
                var agent = actor.GetComponent<NavMeshAgent>();
                Require(Mathf.Approximately(agent.speed, actor.Brain.Run * actor.Difficulty),
                    actor.Id + " did not switch to running speed.");
                Require(AlertEyes(actor), actor.Id + " eyes did not turn red.");
                Debug.Log("SIGHT_ALERT_OK " + actor.Id);
            }

            float persistUntil = began + 0.24f;
            while (Time.time < persistUntil)
                yield return null;
            Require(Array.TrueForAll(crew, actor => IsClipPlaying(actor, actor.Id.ToString().ToLowerInvariant())),
                "The scream interrupted the spoken line while sight was continuous.");
            // Simulate completion of the full-length real clips to verify ordering without waiting for playback.
            foreach (Animatronic actor in crew)
                actor.Voice.Source.Stop();
            yield return null;
            yield return null;
            Require(Array.TrueForAll(crew, actor => IsClipPlaying(actor, "sc_" + actor.Id.ToString().ToLowerInvariant())),
                "The spoken lines did not advance to the corresponding screams.");
            float screamed = Time.time;
            foreach (Animatronic actor in crew)
                actor.Voice.Source.Stop();

            foreach (object frame in LoseSight(crew, wall))
                yield return frame;
            Require(Time.time - screamed < 8, "The cooldown test missed its first re-entry window.");
            foreach (object frame in Reacquire(crew, wall))
                yield return frame;
            Require(Array.TrueForAll(crew, actor => !IsClipPlaying(actor, actor.Id.ToString().ToLowerInvariant()) &&
                    !IsClipPlaying(actor, "sc_" + actor.Id.ToString().ToLowerInvariant())),
                "A reacquisition under eight seconds started another voice sequence.");

            foreach (object frame in LoseSight(crew, wall))
                yield return frame;
            while (Time.time - screamed < 8.1f)
                yield return null;
            foreach (object frame in Reacquire(crew, wall))
                yield return frame;
            Require(Array.TrueForAll(crew, actor => IsClipPlaying(actor, actor.Id.ToString().ToLowerInvariant())),
                "A new chase after the cooldown did not play its spoken line.");
            Debug.Log("MASCOT_VOICE_SEQUENCE_OK");
            Debug.Log("VISION_CHASE_SMOKE_OK");
            VerifyCamcorder(game);
            VerifyListening(game);
            VerifyFlashlight(game);
            VerifyLore(game);
        }

        private static void VerifyCamcorder(BarnGame game)
        {
            game.StartNight(1);
            var player = game.Player;
            player.Unhide(new Vector3(2.0f, 0.62f, -4.84f), 270f);
            Physics.SyncTransforms();
            Camcorder video = player.Video;
            video.Toggle();
            Require(video.On && video.GetComponent<Light>().enabled &&
                    video.GetComponent<UnityEngine.Rendering.Volume>().weight == 1,
                "The camcorder did not engage night vision.");
            video.Advance(1.3f);
            Require(video.Recorded == 1 && game.Save.HasRecording(1, 0),
                "The camcorder did not record the noticeboard evidence.");
            video.Advance(2f);
            Require(video.Recorded == 1, "The camcorder recorded the same clue twice.");
            video.Advance(Camcorder.Capacity - 3.4f);
            Require(video.On && video.Charge > 0, "The camcorder depleted before 90 seconds.");
            video.Advance(0.2f);
            Require(!video.On && video.Charge == 0, "The camcorder did not shut off at 90 seconds.");
            video.Advance(12f);
            Require(video.Charge > 0.03f && video.Charge < 0.04f, "Camcorder battery recharge rate changed.");
            game.Retry();
            Require(game.Player.Video.Recorded == 1, "Recorded evidence was lost on Retry.");
            VerifyRecordingSites(game);
            game.StartBarnArcade();
            VerifyRecordingSites(game);
            game.StartNight(1);
            Debug.Log("VHS_CAMCORDER_OK");
        }

        private static void VerifyRecordingSites(BarnGame game)
        {
            var player = game.Player;
            var video = player.Video;
            video.Toggle();
            for (int i = 0; i < video.EvidenceCount; i++)
            {
                if (game.HasCurrentRecording(i))
                    continue;
                Vector3 point = video.EvidencePoint(i);
                bool filmed = false;
                for (int step = 0; step < 32 && !filmed; step++)
                {
                    float angle = 2 * Mathf.PI * (step % 16) / 16;
                    float distance = step < 16 ? 1.55f : 3.10f;
                    var offset = new Vector3(Mathf.Sin(angle) * distance, -1.65f, Mathf.Cos(angle) * distance);
                    if (!NavMesh.SamplePosition(point + offset, out NavMeshHit floor, 1.35f, NavMesh.AllAreas))
                        continue;
                    Vector3 eye = floor.position + Vector3.up * 1.03f;
                    if (!MascotBrain.Clear(eye, point))
                        continue;
                    player.Unhide(floor.position, 0);
                    player.View.transform.rotation = Quaternion.LookRotation(point - player.Eyes);
                    Physics.SyncTransforms();
                    video.Advance(1.3f);
                    filmed = game.HasCurrentRecording(i);
                }
                Require(filmed, "No camcorder recording angle for " + game.EvidenceSlot + "/" + i);
                if (game.IsAnnex)
                    Require(game.World.Annex.ExitOpen == (video.Recorded == video.EvidenceCount),
                        "The arcade exit released before the third recording.");
            }
            Require(video.Recorded == video.EvidenceCount, "The camcorder could not record every marked location.");
            Debug.Log("VHS_RECORDING_SITES_OK " + game.EvidenceSlot);
        }

        private static void VerifyListening(BarnGame game)
        {
            ListeningFocus focus = game.Listening;
            var source = game.World.Root.GetComponentInChildren<Animatronic>().Voice;
            source.Cue("foot_Wood0", 0.3f, isFootstep: true);
            float now = Time.time;
            float normal = source.Source.volume;
            Require(focus.TryStart(now) && game.Player.MovementLocked && game.Audio.MusicScale == 0.25f,
                "Listening did not lock movement and reduce the music.");
            source.Silence();
            source.Cue("foot_Wood0", 0.3f, isFootstep: true);
            Require(Mathf.Approximately(source.Source.volume, normal * 2),
                "Listening did not double mascot footsteps.");
            focus.Tick(now + 3.99f);
            Require(focus.Active && !focus.TryStart(now + 3.99f), "Listening ended early or stacked.");
            focus.Tick(now + 4f);
            Require(!game.Player.MovementLocked && game.Audio.MusicScale == 1 && !focus.TryStart(now + 13.99f),
                "Listening did not restore movement/music or enforce its cooldown.");
            Require(focus.TryStart(now + 14f), "Listening was unavailable after ten seconds of cooldown.");
            focus.Stop();
            Debug.Log("LISTEN_FOCUS_OK");
        }

        private static void VerifyFlashlight(BarnGame game)
        {
            Flashlight torch = game.Player.Torch;
            Light beam = torch.GetComponent<Light>();
            torch.Toggle();
            Require(torch.On && Mathf.Approximately(beam.intensity, 1.5f), "The full torch did not light.");
            torch.Advance(100f);
            Require(torch.On && beam.intensity < 1.5f && torch.Charge < 0.18f,
                "A near-empty torch did not sputter.");
            torch.Advance(19.9f);
            Require(torch.On && torch.Charge > 0, "The torch shut off before 120 seconds.");
            torch.Advance(0.2f);
            Require(!torch.On && torch.Charge == 0 && beam.intensity == 0,
                "The drained torch left residual light.");
            torch.Advance(12f);
            Require(torch.Charge > 0.034f && torch.Charge < 0.036f,
                "The torch did not slowly recharge while off.");
            torch.Toggle();
            Require(torch.On, "The torch could not turn back on after recharging.");
            Debug.Log("RECHARGEABLE_TORCH_OK");
        }

        private static void VerifyLore(BarnGame game)
        {
            var facts = new HashSet<string>();
            for (int i = 0; i < LoreCard.Count; i++)
                Require(facts.Add(LoreCard.Fact(i)), "A lore line was duplicated.");
            Require(facts.Count == 12, "The game did not provide twelve lore lines.");
            int last = -1;
            int seen = 0;
            for (int cycle = 0; cycle < 5; cycle++)
            {
                facts.Clear();
                for (int choice = 0; choice < LoreCard.Count; choice++)
                {
                    int next = LoreCard.Pick(ref seen, last);
                    Require(next >= 0 && next < LoreCard.Count && next != last && facts.Add(LoreCard.Fact(next)),
                        "A lore line repeated before the full set was seen.");
                    last = next;
                }
            }

            game.ReturnToTitle();
            game.PlayFromTitle(false);
            LoreCard lore = game.Lore;
            int first = lore.Last;
            float start = lore.StartedAt;
            lore.Tick(start + 3.95f);
            Require(game.Mode == GameMode.Lore && lore.Visible && lore.Alpha == 1,
                "The lore screen did not hold for four seconds.");
            lore.Tick(start + 4.22f);
            Require(game.IsPlaying && lore.Visible && lore.Alpha > 0 && lore.Alpha < 1,
                "The lore screen did not fade into the shift.");
            lore.Tick(start + 4.8f);
            Require(game.IsPlaying && !lore.Visible, "The lore screen did not clear.");
            game.ReturnToTitle();
            game.PlayFromTitle(true);
            Require(lore.Last != first && game.Mode == GameMode.Lore, "Consecutive plays showed the same lore.");
            lore.Tick(lore.StartedAt + 4.8f);
            Require(game.IsBarnArcade && !lore.Visible, "The lore did not lead to the alternate level.");
            Debug.Log("LORE_TRANSITION_OK");
        }

        private static IEnumerable WaitForChase(Animatronic[] crew)
        {
            float until = Time.time + 1;
            while (!Array.TrueForAll(crew, actor => actor.State == MascotState.Chase) && Time.time < until)
                yield return null;
            Require(Array.TrueForAll(crew, actor => actor.State == MascotState.Chase),
                "A mascot did not enter Chase on clear sight.");
        }

        private static IEnumerable Reacquire(Animatronic[] crew, GameObject wall)
        {
            foreach (Animatronic actor in crew)
                actor.transform.rotation = Quaternion.Euler(0, 90, 0);
            wall.SetActive(false);
            Physics.SyncTransforms();
            foreach (object frame in WaitForChase(crew))
                yield return frame;
        }

        private static IEnumerable LoseSight(Animatronic[] crew, GameObject wall)
        {
            wall.SetActive(true);
            Physics.SyncTransforms();
            float blocked = Time.time;
            while (Time.time - blocked < 3.65f)
                yield return null;
            Require(Array.TrueForAll(crew, actor => actor.State == MascotState.Chase && AlertEyes(actor)),
                "A mascot ended the chase too early when sight was blocked.");
            while (!Array.TrueForAll(crew, actor => actor.State == MascotState.Patrol) && Time.time - blocked < 4.35f)
                yield return null;
            Require(Array.TrueForAll(crew, actor => actor.State == MascotState.Patrol && !AlertEyes(actor)),
                "A mascot did not drop the red eyes and resume patrol after four seconds.");
        }

        private static bool AlertEyes(Animatronic actor)
        {
            var properties = new MaterialPropertyBlock();
            actor.Rig.Eyes.GetPropertyBlock(properties);
            return properties.GetVector("_AlertEmission").x > 1;
        }

        private static bool IsClipPlaying(Animatronic actor, string clip) =>
            actor.Voice.Source.isPlaying && actor.Voice.Source.clip != null && actor.Voice.Source.clip.name == clip;

        private static IEnumerable VerifyScare(BarnGame game, Animatronic actor)
        {
            var patrolMeshes = new HashSet<Mesh>(Array.ConvertAll(
                actor.Rig.Parts.GetComponentsInChildren<MeshFilter>(), filter => filter.sharedMesh));
            float captured = Time.unscaledTime;
            game.Caught(actor);
            bool pip = actor.Id == Mascot.Pip;
            var model = Array.Find(game.GetComponentsInChildren<MascotParts>(),
                parts => parts.transform.parent.name == (pip ? "Pip approach" : "Close view"));
            Require(!pip || !game.Player.enabled && !actor.enabled && model.GetComponent<PipSpecialJumpscare>().IsPlaying,
                "The exclusive Pip scare failed to lock the player controls and pursuer.");
            if (pip)
            {
                AudioSource voice = model.GetComponentInChildren<AudioSource>();
                Require(voice != null && voice.clip == Resources.Load<MascotVoiceLibrary>("BarnArcade/MascotVoices").pipScare,
                    "Pip did not use the new scream from PipSpecial.");
                Debug.Log("PIP_SPECIAL_LOCK_AND_AUDIO_OK");
            }
            Require(model != null && model.name == actor.Id + "(Clone)" && model.BindParts(),
                "The scare did not instantiate the articulated " + actor.Id + " GLB.");
            var portraitMeshes = new HashSet<Mesh>(Array.ConvertAll(
                model.GetComponentsInChildren<MeshFilter>(), filter => filter.sharedMesh));
            Require(portraitMeshes.Count > 0 && portraitMeshes.SetEquals(patrolMeshes),
                "The scare used different meshes from the patrol for " + actor.Id);

            Quaternion restingJaw = model.jaw.localRotation;
            if (!pip)
            {
                Require(AudioListener.pause && !actor.Voice.Source.isPlaying && game.ScareFade == 1,
                    "The capture did not start with silence and a black frame.");
                while (Time.unscaledTime - captured < 1.37f)
                    yield return null;
                Require(!actor.Voice.Source.isPlaying && game.ScareFade == 1,
                    "The scare played a sound or appeared during the silent lead.");
                while (!actor.Voice.Source.isPlaying && Time.unscaledTime - captured < 1.72f)
                    yield return null;
                Require(IsClipPlaying(actor, "sc_" + actor.Id.ToString().ToLowerInvariant()) &&
                        actor.Voice.Source.transform.IsChildOf(model.transform.parent) &&
                        Time.unscaledTime - captured >= ScareSequence.SilentLead && game.ScareFade == 1,
                    "The scare did not give exactly its positional cue before revealing the mascot.");
                float reveal = ScareSequence.RevealDelay(actor.Id);
                while (game.ScareFade == 1 && Time.unscaledTime - captured < reveal + 0.25f)
                    yield return null;
                Require(game.ScareFade < 1 && Time.unscaledTime - captured >= reveal,
                    "The scare did not reveal on its character-specific timing.");
                Debug.Log("SCARE_SILENCE_CUE_OK " + actor.Id);
            }
            float deadline = Time.realtimeSinceStartup + 6;
            while (game.Mode == GameMode.Caught &&
                   game.ScareProgress < (pip ? 1.86f / PipSpecialJumpscare.Duration : 2.20f / ScareSequence.Duration) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;

            Vector3 face = game.Player.View.WorldToViewportPoint(
                pip ? model.Head.position : model.Head.TransformPoint(new Vector3(0, 0.17f, 0.14f)));
            Require(game.Mode == GameMode.Caught && face.z > game.Player.View.nearClipPlane &&
                    face.x > 0.12f && face.x < 0.88f && face.y > 0.12f && face.y < 0.88f,
                "The imported face is out of frame for " + actor.Id);
            Require(Quaternion.Angle(restingJaw, model.jaw.localRotation) > 5,
                "The imported scare jaw did not move for " + actor.Id);
            Debug.Log("SCARE_MODEL_OK " + actor.Id);

            while (game.Mode == GameMode.Caught && Time.realtimeSinceStartup < deadline)
                yield return null;
            Require(game.Mode == GameMode.Dead, "The scare never advanced to the death screen for " + actor.Id);
            Require(game.LastMascot == actor.Id && !string.IsNullOrWhiteSpace(BarnUI.DeathTip(actor.Id, game.LastBraceDoor)),
                "The death screen did not have counterplay for " + actor.Id);
            Debug.Log("DEATH_GUIDE_OK " + actor.Id);
            float guideUntil = Time.realtimeSinceStartup +
                (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null ? 0 : 1.30f);
            while (Time.realtimeSinceStartup < guideUntil)
                yield return null;
        }

        private static bool HasClearRay(EvidencePickup item)
        {
            Vector3 target = item.transform.position;
            for (int step = 0; step < 24; step++)
            {
                float angle = step * Mathf.PI / 12f;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                for (int radius = 1; radius <= 2; radius++)
                {
                    Vector3 origin = target + offset * (radius * 0.78f);
                    if (!NavMesh.SamplePosition(origin, out NavMeshHit floor, 1.9f, NavMesh.AllAreas) ||
                        Vector3.ProjectOnPlane(floor.position - origin, Vector3.up).sqrMagnitude > 0.20f)
                        continue;

                    Vector3 eyes = floor.position + Vector3.up * 1.63f;
                    if ((target - eyes).sqrMagnitude <= 2.25f * 2.25f &&
                        Physics.Linecast(eyes, target, out RaycastHit hit, BarnLayers.Occlusion,
                            QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<EvidencePickup>() == item)
                        return true;
                }
            }

            return false;
        }

        private static void Require(bool condition, string reason)
        {
            if (!condition)
                throw new InvalidOperationException(reason);
        }
    }
}
