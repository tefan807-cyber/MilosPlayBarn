using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlayBarn
{
    internal sealed class OfficeCameras : IDisposable
    {
        internal const int Count = 5;
        internal const int Aisle = 1;
        private readonly Building world;
        private readonly Camera camera;
        private readonly RenderTexture picture;
        private readonly Material screen;
        private readonly Light aisleLamp;
        private readonly Transform fifth;
        private readonly View[] views;
        private bool live = true;
        private bool powered = true;
        private bool dirty = true;
        private float nextPicture;

        private readonly struct View
        {
            internal readonly Vector3 Eye, Aim, Mark;

            internal View(Vector3 eye, Vector3 aim, Vector3 mark)
            {
                Eye = eye;
                Aim = aim;
                Mark = mark;
            }
        }

        internal int Channel { get; private set; }
        internal int HauntChannel { get; }
        internal bool HauntArrived { get; private set; }
        internal bool HauntOnScreen => powered && HauntArrived && Channel == HauntChannel;
        internal bool TorchOn { get; private set; }
        internal bool AisleLit => TorchOn && Channel == Aisle && powered;
        internal Vector3 FifthPosition => views[HauntChannel].Mark;
        internal static string Label(int channel) => Words.Get($"office.camera.{channel}");

        internal OfficeCameras(Building world, int hauntChannel)
        {
            this.world = world;
            HauntChannel = hauntChannel;
            ArcadeAnnex arcade = world.Annex;
            views = new[]
            {
                new View(new Vector3(8.2f, 3.06f, 15.05f), new Vector3(6.5f, 1.29f, 19.65f), new Vector3(7.15f, 0.19f, 19.55f)),
                ArcadeView(new Vector3(0, 3.06f, -17.4f), new Vector3(0, 1.25f, -9.1f), new Vector3(0, 0, -10.8f)),
                ArcadeView(new Vector3(10.9f, 6.12f, 8.65f), new Vector3(-0.65f, 4.35f, 9.70f), new Vector3(0.3f, 3.5f, 9.60f)),
                new View(new Vector3(18.35f, 3.03f, 28.05f), new Vector3(12.4f, 1.18f, 27.45f), new Vector3(13.55f, 0, 27.65f)),
                new View(new Vector3(5.65f, 2.94f, 3.72f), new Vector3(4.47f, 1.16f, 0.2f), new Vector3(4.80f, 0, 1.20f))
            };

            View ArcadeView(Vector3 eye, Vector3 aim, Vector3 mark) =>
                new View(arcade.Point(eye), arcade.Point(aim), arcade.Point(mark));

            fifth = ReelFootage.PlaceFifthFigure(world.Art, world.Root, FifthPosition);
            Vector3 towardCamera = views[HauntChannel].Eye - FifthPosition;
            towardCamera.y = 0;
            fifth.rotation = Quaternion.LookRotation(towardCamera);
            fifth.gameObject.SetActive(false);
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                picture = new RenderTexture(512, 344, 24, RenderTextureFormat.ARGB32)
                {
                    name = "Security CRT picture",
                    filterMode = FilterMode.Bilinear
                };
                camera = BarnArt.Node("CCTV router", world.Root, Vector3.zero).gameObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.fieldOfView = 57;
                camera.nearClipPlane = 0.08f;
                camera.farClipPlane = 29;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.025f, 0.027f, 0.021f);
                camera.allowHDR = false;
                camera.allowMSAA = false;
                camera.depth = -3;
                camera.targetTexture = picture;
                screen = new Material(Resources.Load<Shader>("Shaders/ReelScreen"));
                screen.SetTexture("_BaseMap", picture);
                world.Deck.SetSecurityFeed(screen);
            }

            Transform lamp = BarnArt.Node("Arcade aisle CCTV torch", world.Root, views[Aisle].Eye);
            lamp.rotation = Quaternion.LookRotation(views[Aisle].Aim - views[Aisle].Eye);
            aisleLamp = lamp.gameObject.AddComponent<Light>();
            aisleLamp.type = LightType.Spot;
            aisleLamp.spotAngle = 64;
            aisleLamp.innerSpotAngle = 44;
            aisleLamp.range = 13.5f;
            aisleLamp.intensity = 5.5f;
            aisleLamp.color = BarnArt.Color(0xd6dcb8);
            aisleLamp.shadows = LightShadows.None;
            Select(0);
        }

        internal bool CanFilmFifth() => HauntOnScreen && Visible(Channel, FifthPosition + Vector3.up * 1.35f);

        internal bool Visible(int channel, Vector3 point)
        {
            View view = views[channel];
            Vector3 offset = point - view.Eye;
            return Vector3.Dot((view.Aim - view.Eye).normalized, offset.normalized) > 0.81f &&
                MascotBrain.Clear(view.Eye, point);
        }

        internal bool TorchCovers(Vector3 point) => AisleLit &&
            (point - views[Aisle].Eye).sqrMagnitude < aisleLamp.range * aisleLamp.range &&
            Visible(Aisle, point) &&
            Vector3.Dot(aisleLamp.transform.forward, (point - views[Aisle].Eye).normalized) >= 0.848f;

        internal void Select(int channel)
        {
            Channel = channel;
            View view = views[channel];
            if (camera != null)
                camera.transform.SetPositionAndRotation(view.Eye, Quaternion.LookRotation(view.Aim - view.Eye));
            Refresh();
        }

        internal void RevealFifth()
        {
            HauntArrived = true;
            Refresh();
        }

        internal void ToggleTorch()
        {
            TorchOn = !TorchOn;
            Refresh();
        }

        internal void LosePower()
        {
            powered = false;
            TorchOn = false;
            Refresh();
        }

        internal void SetLive(bool value)
        {
            live = value;
            Refresh();
        }

        internal void Tick(float elapsed)
        {
            if (camera == null)
                return;
            bool render = live && powered && (dirty || elapsed >= nextPicture);
            camera.enabled = render;
            if (!render)
                return;
            screen.SetFloat("_TapeTime", elapsed * 4);
            nextPicture = elapsed + 1f / 12f;
            dirty = false;
        }

        private void Refresh()
        {
            dirty = true;
            if (camera != null && (!live || !powered))
                camera.enabled = false;
            fifth.gameObject.SetActive(HauntOnScreen);
            aisleLamp.enabled = live && AisleLit && camera != null;
            world.Deck.ShowSecurityChannel(Words.Get(powered ? $"office.camera.{Channel}" : "office.offline"),
                powered && camera != null);
        }

        public void Dispose()
        {
            if (camera != null)
            {
                camera.enabled = false;
                camera.targetTexture = null;
            }
            if (picture != null)
            {
                picture.Release();
                UnityEngine.Object.Destroy(picture);
                UnityEngine.Object.Destroy(screen);
            }
        }
    }
}
