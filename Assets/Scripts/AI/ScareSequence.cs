using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlayBarn
{
    internal sealed class ScareSequence : IDisposable
    {
        public const float Duration = 3.10f;
        private const float ApproachStart = 0.45f;
        private const float LungeStart = 1.30f;
        private const float LungeEnd = 1.95f;
        private static readonly int Glow = Shader.PropertyToID("_Glow");

        public float Progress => elapsed / Duration;

        private readonly BarnGame game;
        private readonly Camera camera;
        private readonly Transform stage;
        private readonly Vector3 cameraPosition;
        private readonly MascotRig rig;
        private readonly Light key;
        private readonly Light fill;
        private readonly Light rim;
        private readonly float started;
        private readonly Mascot mascot;
        private float elapsed;
        private int stingerFrame = -1;
        private bool layeredStinger;

        public static ScareSequence Begin(BarnGame game, Mascot mascot) => new ScareSequence(game, mascot);

        private ScareSequence(BarnGame game, Mascot mascot)
        {
            this.game = game;
            this.mascot = mascot;
            game.Audio.StopEffects();
            game.ScareFade = 0.85f;
            camera = game.Player.View;
            // Keep the set above the arcade roof within the baked lighting atlas.
            stage = BarnArt.Node("Scare insert", game.transform, new Vector3(9.8f, 6, 6.16f));
            float height = mascot == Mascot.Pip ? 1.87f : mascot == Mascot.Hollow ? 1.82f : 2.12f;
            float pitch = mascot == Mascot.Barnaby ? 4 : mascot == Mascot.Hollow ? -10 : 0;
            cameraPosition = stage.position + Vector3.up * height;
            camera.transform.SetPositionAndRotation(cameraPosition, Quaternion.Euler(pitch, 0, 0));
            camera.backgroundColor = Color.black;

            BarnArt art = game.World.Art;
            Material backing = art.Material(null, 0x1b1a17, 0, shine: 0);
            art.Box("Matte backdrop", stage, new Vector3(0, 2.12f, 5.6f), new Vector3(32, 18, 0.15f), backing);

            Transform figure = BarnArt.Node("Close view", stage, Vector3.forward * (mascot == Mascot.Milo ? 1.6f : 3.4f),
                mascot == Mascot.Pip ? 270 : 180);
            rig = new MascotRig(art, figure, mascot, instanceEyes: true);
            rig.Head.localRotation = Quaternion.Euler(0, 0, mascot == Mascot.Pip ? 22 : mascot == Mascot.Milo ? 12 : 0);
            key = Spot("Left key", new Vector3(-1.35f, 2.05f, 0.35f), 0xc2a184, 4.2f, 42);
            fill = Spot("Cool fill", new Vector3(0.95f, 1.60f, 1.40f), 0x3a4a4a, 3, 70);
            rim = Spot("Back rim", new Vector3(0.10f, 2.35f, -1.30f), 0x6e8a7a, 4, 50);

            started = Time.unscaledTime;
            game.Audio.Play("stinger", cameraPosition, 0.40f, 0.62f, false);
        }

        private Light Spot(string name, Vector3 position, uint color, float range, float angle)
        {
            Transform mount = BarnArt.Node(name, rig.Root, position);
            mount.rotation = Quaternion.LookRotation(rig.Face - mount.position);
            Light light = mount.gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = BarnArt.Color(color);
            light.range = range;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.55f;
            light.intensity = 0;
            light.shadows = LightShadows.None;
            return light;
        }

        public bool Tick(float now)
        {
            float previous = elapsed;
            elapsed = Mathf.Clamp(now - started, 0, Duration);
            rim.intensity = 1.40f * Span(ApproachStart, 0.70f);
            fill.intensity = 0.30f * Span(ApproachStart, 0.70f);
            key.intensity = 2.40f * Span(LungeStart, 1.48f);
            game.ScareFade = Overlay();

            if (elapsed >= LungeStart)
            {
                if (previous < LungeStart)
                    rig.Motion(0, 0, false, 0.34f);
                Lunge();
            }
            else if (elapsed >= ApproachStart && mascot != Mascot.Milo)
            {
                rig.Root.localPosition = Vector3.forward * Mathf.Lerp(3.4f, 2.2f, Span(ApproachStart, LungeStart));
                rig.Motion(1.1f, 0, false, elapsed - Mathf.Max(ApproachStart, previous));
                float tilt = mascot == Mascot.Pip ? 22 : 8 * Span(ApproachStart, 0.95f);
                rig.Head.localRotation *= Quaternion.Euler(0, 0, tilt);
            }

            PlayCues(previous);
            return elapsed >= Duration;
        }

        private void Lunge()
        {
            float reach = Mathf.SmoothStep(0, 1, Span(LungeStart, LungeEnd));
            if (mascot == Mascot.Milo)
                rig.Head.localRotation = Quaternion.Euler(0, 0, 12);
            else
            {
                rig.Root.localPosition = Vector3.forward * Mathf.Lerp(2.2f, 0.85f, reach);
                rig.Lunge(reach);
                rig.Head.localRotation *= Quaternion.Euler(0, 0, mascot == Mascot.Pip ? 22 : 8 * (1 - reach));
            }
            rig.SetJaw(34 * Span(LungeEnd, 2.30f));

            float sinceLunge = elapsed - LungeStart;
            float shake = mascot == Mascot.Milo ? 0 : 0.035f * (1 - Span(LungeStart, 2.30f));
            float phase = sinceLunge * 31 * 2 * Mathf.PI;
            camera.transform.position = cameraPosition + new Vector3(Mathf.Sin(phase), 0.45f * Mathf.Sin(phase * 0.87f), 0) * shake;
            camera.fieldOfView = Mathf.Lerp(71, 63, Span(LungeStart, 2.00f));

            if (elapsed >= LungeEnd)
            {
                float eyeTime = elapsed - LungeEnd;
                // Twelve cycles a second, with a dark, bright and fading segment in each cycle.
                float segment = Mathf.Repeat(eyeTime * 12, 1);
                float emission = eyeTime >= 0.40f ? 0.20f : segment < 1f / 3 ? 0 : segment < 2f / 3 ? 1.2f : 0.20f;
                rig.EyeMaterial.SetFloat(Glow, emission);
            }
        }

        private void PlayCues(float previous)
        {
            if (mascot != Mascot.Milo && previous < 0.62f && elapsed >= 0.62f)
                game.Audio.Play("foot_Wood0", rig.Root.position, 0.55f);
            if (mascot != Mascot.Milo && previous < 1.02f && elapsed >= 1.02f)
                game.Audio.Play("foot_Wood1", rig.Root.position, 0.55f);
            if (stingerFrame < 0 && elapsed >= 1.35f)
            {
                stingerFrame = Time.frameCount;
                game.Audio.Play("stinger", camera.transform.position, 0.90f, 0.92f, false);
            }
            else if (stingerFrame >= 0 && !layeredStinger && Time.frameCount > stingerFrame)
            {
                layeredStinger = true;
                game.Audio.Play("stinger", camera.transform.position, 0.80f, 0.70f, false);
            }
        }

        private float Overlay()
        {
            if (elapsed >= 2.60f)
                return Mathf.Lerp(0.85f, 1, Span(2.60f, Duration));
            if (elapsed >= 2.40f)
                return Mathf.Lerp(0.08f, 0.85f, Span(2.40f, 2.60f));
            if (elapsed >= LungeStart)
                return Mathf.Lerp(0.55f, 0.08f, Span(LungeStart, 1.48f));
            return Mathf.Lerp(0.85f, 0.55f, Span(ApproachStart, 0.70f));
        }

        private float Span(float from, float to) => Mathf.InverseLerp(from, to, elapsed);

        public void Dispose()
        {
            Object.Destroy(rig.EyeMaterial);
            Object.Destroy(stage.gameObject);
        }
    }
}
