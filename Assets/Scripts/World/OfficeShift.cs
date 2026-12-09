using System;
using UnityEngine;

namespace PlayBarn
{
    internal sealed class OfficeShift : IDisposable
    {
        internal const int SecondsPerHour = 60;
        internal const int EndHour = 6;
        internal const float Duration = EndHour * SecondsPerHour;
        internal const float HauntStart = Duration - 90f;
        private const float ChannelCost = 0.25f;
        private const double IdleSecondsPerPoint = 12.0;
        private const double LatchedSecondsPerPoint = 2.5;
        private readonly BarnGame game;
        private readonly WingDoor door;
        private readonly Camcorder camcorder;
        private readonly ArcadeStatue claw, switchMascot;
        private readonly Light hallLamp, roomLamp, deskLamp;
        internal float SwitchPressure => switchMascot.SwitchPressure;
        internal bool TabletUp { get; private set; } = true;
        private double drain;
        private double elapsed;
        private double lastFrame;
        private float switchInterferenceUntil;

        internal OfficeCameras Cameras { get; }
        internal OfficePatrols Patrols { get; }
        internal float Elapsed => (float)elapsed;
        internal float Power { get; private set; } = 100f;
        internal bool Powered => Power > 0;
        internal bool DoorClosed => !door.IsOpen;
        internal bool Captured { get; private set; }
        internal int Hour => Mathf.Min(EndHour, Mathf.FloorToInt(Elapsed / SecondsPerHour));

        internal OfficeShift(BarnGame game, WingDoor door, HideSpot loftLocker, int hauntChannel)
        {
            this.game = game;
            this.door = door;
            FirstPerson player = game.Player;
            VhsDeck deck = game.World.Deck;
            var seat = new Vector3(4.89f, 0.03f, -5.37f);
            deck.PlaceForSecurity(game.World, new Vector3(4.14f, 1.11f, -4.25f), 328f);
            player.Unhide(seat, 340f);
            player.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            player.View.transform.position = seat + Vector3.up * 1.44f;
            player.View.transform.rotation = Quaternion.Euler(0, 340f, 0);
            player.View.fieldOfView = 62f;
            player.View.cullingMask &= ~(1 << OfficeCameras.FigureLayer);

            var lamp = BarnArt.Node("Security door spill", game.World.Root, new Vector3(4.9f, 2.8f, -2.15f))
                .gameObject.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.transform.rotation = Quaternion.LookRotation(new Vector3(-0.38f, -0.8f, 1.55f));
            lamp.color = BarnArt.Color(0xd28e53);
            lamp.spotAngle = 78f;
            lamp.range = 5f;
            lamp.intensity = 5.8f;
            lamp.shadows = LightShadows.None;
            hallLamp = lamp;
            roomLamp = WarningLamp("Office ceiling lamp", new Vector3(4.25f, 3.1f, -4.1f), 7f);
            deskLamp = WarningLamp("Office desk lamp", new Vector3(4.14f, 1.74f, -4.25f), 2.6f);
            camcorder = player.Video;
            camcorder.UseMonitor();

            Cameras = new OfficeCameras(game.World, hauntChannel);
            Patrols = new OfficePatrols(game, this, loftLocker);
            claw = ArcadeStatue.PlaceOffice(game.World, ArcadeStatueKind.Claw);
            player.Torch.ConfigureOffice(claw.Tuning);
            switchMascot = ArcadeStatue.PlaceOffice(game.World, ArcadeStatueKind.Switch);
            switchMascot.OfficeEntry();
        }

        private Light WarningLamp(string name, Vector3 position, float range)
        {
            var lamp = BarnArt.Node(name, game.World.Root, position).gameObject.AddComponent<Light>();
            lamp.color = BarnArt.Color(0xd89e65);
            lamp.type = LightType.Point;
            lamp.range = range;
            lamp.intensity = 1.15f;
            lamp.shadows = LightShadows.None;
            return lamp;
        }

        internal void ReadControls()
        {
            ControlBindings keys = game.Controls;
            bool left = Input.GetKeyDown(KeyCode.LeftArrow) || keys.Pressed(WatchAction.Left);
            bool right = Input.GetKeyDown(KeyCode.RightArrow) || keys.Pressed(WatchAction.Right);
            if (left != right)
                Cycle(right ? 1 : -1);
            if (keys.Pressed(WatchAction.Use))
                ToggleDoor();
            if (keys.Pressed(WatchAction.Brace))
                PulseVent();
            if (keys.Pressed(WatchAction.Listen))
                ToggleTablet();
            if (keys.Pressed(WatchAction.Torch))
            {
                if (!TabletUp)
                    game.Player.Torch.Toggle();
                else if (Powered)
                {
                    Cameras.ToggleTorch();
                    if (!Cameras.TorchOn)
                        claw.StopCameraTell();
                }
            }
            if (keys.Pressed(WatchAction.Video))
                ToggleCamcorder();
            if (keys.Pressed(WatchAction.Clipboard))
                game.World.Phone.Use(game.Player);
        }

        internal void Cycle(int direction) =>
            Select((Cameras.Channel + direction + OfficeCameras.Count) % OfficeCameras.Count);

        internal void Select(int channel)
        {
            if (!TabletUp || !Powered || channel == Cameras.Channel || channel < 0 || channel >= OfficeCameras.Count)
                return;
            claw.StopCameraTell();
            switchMascot.StopCameraTell();
            Cameras.Select(channel);
            Patrols.CallMiloAway();
            camcorder.RecordMonitor(0, false);
            game.Audio.Play("switch", game.World.Deck.ScreenCenter, 0.35f);
            game.Noise.Emit(game.World.Deck.ScreenCenter, 6.8f);
            Spend(ChannelCost);
        }

        internal void ToggleDoor()
        {
            if (Powered)
                door.SetOfficeLatch(!DoorClosed);
        }

        internal void PulseVent()
        {
            if (!Powered || !Patrols.RepelBarnaby())
                return;
            game.Audio.Play("switch", game.World.Deck.ScreenCenter, 0.72f);
            Spend(3f);
        }

        internal void ReleaseDoor() => door.SetOfficeLatch(false);

        internal void ToggleTablet()
        {
            claw.StopCameraTell();
            switchMascot.StopCameraTell();
            TabletUp = !TabletUp;
            game.Player.Torch.Extinguish();
            if (!TabletUp)
                camcorder.Stop();
            SetLive(game.IsPlaying);
        }

        internal void ToggleCamcorder()
        {
            if (TabletUp && Powered && !Captured)
                camcorder.Toggle();
        }

        internal void ResetClock() => lastFrame = Time.realtimeSinceStartupAsDouble;

        internal void SetLive(bool active)
        {
            ResetClock();
            Cameras.SetLive(active && TabletUp);
            if (!active)
            {
                claw?.Silence();
                switchMascot?.Silence();
            }
        }

        internal void Tick()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            double seconds = now - lastFrame;
            lastFrame = now;
            Advance(seconds);
        }

        internal void Advance(double seconds) => Advance(seconds, runPatrols: true);

        internal void RestoreTestClock(double seconds, bool blackout = false)
        {
            Advance(seconds, runPatrols: false);
            Patrols.ResetTestSchedule(Elapsed);
            game.World.Phone.SetTestElapsed(Elapsed);
            if (blackout)
                Spend(Power);
            ResetClock();
        }

        private void Advance(double seconds, bool runPatrols)
        {
            if (!game.IsPlaying)
                return;

            double before = elapsed;
            elapsed = Math.Min(Duration, elapsed + seconds);
            double advance = elapsed - before;
            if (Powered)
            {
                drain += advance / (DoorClosed ? LatchedSecondsPerPoint : IdleSecondsPerPoint);
                int whole = (int)Math.Floor(drain + 1e-7);
                drain -= whole;
                if (whole > 0)
                    Spend(whole);
            }
            if (!Cameras.HauntArrived && elapsed >= HauntStart)
                Cameras.RevealFifth();

            float available = (float)Math.Max(0, elapsed - Math.Max(before, HauntStart));
            if (!Captured && camcorder.RecordMonitor(available, TabletUp && Cameras.CanFilmFifth()))
            {
                Captured = true;
                game.Save.FileOfficeEvidence();
                game.Store();
                game.Audio.Play("switch", game.World.Deck.ScreenCenter, 0.44f);
            }
            Cameras.Tick(Elapsed);
            if (elapsed >= Duration)
            {
                game.FinishOfficeShift(Captured);
                return;
            }
            if (runPatrols)
            {
                Patrols.Tick(Elapsed, (float)advance);
                if (!game.IsPlaying)
                    return;
                claw.TickOffice(this, (float)advance);
                if (!game.IsPlaying)
                    return;
                switchMascot.TickOffice(this, (float)advance);
                UpdateWarning();
            }
        }

        private void UpdateWarning()
        {
            bool warning = claw.AtOfficeDoor;
            float stutter = Mathf.PerlinNoise(4.2f, Elapsed * claw.Tuning.warningFlickerHz);
            roomLamp.intensity = warning && stutter > 0.42f ? 0.16f : 1.15f;
            deskLamp.intensity = warning && stutter < 0.62f ? 0.13f : 1.15f;
            hallLamp.intensity = warning && stutter > 0.71f ? 2.2f : 5.8f;
            Cameras.SetInterference(warning ? claw.Tuning.clawInterference : Elapsed < switchInterferenceUntil ? switchMascot.Tuning.switchInterference : 0);
        }

        internal void ClearArcadeThreats()
        {
            claw.ClearOfficeThreat();
            switchMascot.ClearOfficeThreat();
            switchInterferenceUntil = 0;
            UpdateWarning();
        }

        internal void PulseSwitchInterference() => switchInterferenceUntil = Elapsed + switchMascot.Tuning.switchInterferenceSeconds;

        private void Spend(float amount)
        {
            Power = Mathf.Max(0, Power - amount);
            if (Powered)
                return;
            if (DoorClosed)
                door.SetOfficeLatch(false);
            Cameras.LosePower();
            camcorder.Stop();
            game.Audio.Play("switch", game.World.Deck.ScreenCenter, 0.45f);
        }

        public void Dispose()
        {
            Patrols.Dispose();
            Cameras.Dispose();
        }
    }
}
