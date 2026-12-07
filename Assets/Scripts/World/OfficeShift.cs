using System;
using UnityEngine;

namespace PlayBarn
{
    internal sealed class OfficeShift : IDisposable
    {
        internal const float Duration = 360f;
        internal const float HauntStart = Duration - 90f;
        private const float ChannelCost = 0.25f;
        private const double IdleSecondsPerPoint = 12.0;
        private const double LatchedSecondsPerPoint = 2.5;
        private readonly BarnGame game;
        private readonly WingDoor door;
        private readonly Camcorder camcorder;
        private double drain;
        private double elapsed;
        private double lastFrame;

        internal OfficeCameras Cameras { get; }
        internal OfficePatrols Patrols { get; }
        internal float Elapsed => (float)elapsed;
        internal float Power { get; private set; } = 100f;
        internal bool Powered => Power > 0;
        internal bool DoorClosed => !door.IsOpen;
        internal bool Captured { get; private set; }
        internal int Hour => Mathf.Min(6, Mathf.FloorToInt(Elapsed / 60f));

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
            camcorder = player.Video;
            camcorder.UseMonitor();

            Cameras = new OfficeCameras(game.World, hauntChannel);
            Patrols = new OfficePatrols(game, this, loftLocker);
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
            if (Powered && keys.Pressed(WatchAction.Brace))
                Patrols.PurgeVent();
            if (keys.Pressed(WatchAction.Torch) && Powered)
                Cameras.ToggleTorch();
            if (keys.Pressed(WatchAction.Video))
                ToggleCamcorder();
            if (keys.Pressed(WatchAction.Clipboard))
                game.World.Phone.Use(game.Player);
        }

        internal void Cycle(int direction) =>
            Select((Cameras.Channel + direction + OfficeCameras.Count) % OfficeCameras.Count);

        internal void Select(int channel)
        {
            if (!Powered || channel == Cameras.Channel || channel < 0 || channel >= OfficeCameras.Count)
                return;
            Cameras.Select(channel);
            Patrols.CallMiloAway();
            camcorder.RecordMonitor(0, false);
            game.Audio.Play("switch", game.World.Deck.ScreenCenter, 0.35f);
            game.Noise.Emit(game.World.Deck.ScreenCenter, 6.8f);
            Spend(ChannelCost);
        }

        internal void ForceDoorOpen() => door.SetOfficeLatch(false);
        internal void ToggleDoor()
        {
            if (Powered)
                door.SetOfficeLatch(!DoorClosed);
        }

        internal void ToggleCamcorder()
        {
            if (Powered && !Captured)
                camcorder.Toggle();
        }

        internal void ResetClock() => lastFrame = Time.realtimeSinceStartupAsDouble;

        internal void SetLive(bool active)
        {
            ResetClock();
            Cameras.SetLive(active);
        }

        internal void Tick()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            double seconds = now - lastFrame;
            lastFrame = now;
            Advance(seconds);
        }

        internal void Advance(double seconds)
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
            if (!Captured && camcorder.RecordMonitor(available, Cameras.CanFilmFifth()))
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
            Patrols.Tick(Elapsed);
        }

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
