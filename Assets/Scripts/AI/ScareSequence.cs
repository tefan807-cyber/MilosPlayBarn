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
        private readonly Transform figure;
        private readonly MascotParts parts;
        private readonly MeshRenderer eyes;
        private readonly MaterialPropertyBlock eyeLighting = new MaterialPropertyBlock();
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
            // This insert sits above both levels and stays in the baked light atlas in XZ.
            stage = BarnArt.Node("Scare insert", game.transform, new Vector3(9.8f, 16, 6.16f));
            figure = BarnArt.Node("Close view", stage, Vector3.forward * (mascot == Mascot.Milo ? 1.6f : 3.4f),
                mascot == Mascot.Pip ? 216 : 180);
            var rig = new ArticulatedMascot(figure, mascot);
            parts = rig.Parts;
            // The cinematic drives the supplied joint poses on its unscaled timeline.
            parts.enabled = false;
            parts.Head.localRotation = Quaternion.Euler(0, 0, HeadTilt(0));
            string eyeMesh = mascot switch
            {
                Mascot.Pip => "Head__chrome",
                Mascot.Milo => "Head__lens",
                _ => "Head__eye"
            };
            eyes = Array.Find(parts.Head.GetComponentsInChildren<MeshRenderer>(), renderer => renderer.name == eyeMesh);

            // The imported figures have different head heights, especially Pip.
            float height = parts.Head.position.y + (mascot == Mascot.Hollow ? 0.16f : 0.18f);
            cameraPosition = new Vector3(stage.position.x, height, stage.position.z);
            camera.transform.SetPositionAndRotation(cameraPosition, Quaternion.identity);
            camera.backgroundColor = Color.black;

            BarnArt art = game.World.Art;
            Material backing = art.Material(null, 0x1b1a17, 0, shine: 0);
            art.Box("Matte backdrop", stage, new Vector3(0, 2.12f, 5.6f), new Vector3(32, 18, 0.15f), backing);

            key = Spot("Left key", new Vector3(-1.35f, 0.32f, 0.65f), 0xc2a184, 4.2f, 42);
            fill = Spot("Cool fill", new Vector3(0.95f, -0.10f, 1.20f), 0x3a4a4a, 3, 70);
            rim = Spot("Back rim", new Vector3(0.10f, 0.65f, -1.22f), 0x6e8a7a, 4, 50);

            started = Time.unscaledTime;
            game.Audio.Play("stinger", cameraPosition, 0.40f, 0.62f, false);
        }

        private Light Spot(string name, Vector3 position, uint color, float range, float angle)
        {
            Transform mount = BarnArt.Node(name, figure, figure.InverseTransformPoint(parts.Head.position) + position);
            mount.rotation = Quaternion.LookRotation(parts.Head.TransformPoint(new Vector3(0, 0.17f, 0.14f)) - mount.position);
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
                Lunge();
            else if (elapsed >= ApproachStart && mascot != Mascot.Milo)
            {
                float approach = Span(ApproachStart, LungeStart);
                figure.localPosition = Vector3.forward * Mathf.Lerp(3.4f, 2.2f, approach);
                parts.ApplyWalkPose(approach * 2 * Mathf.PI, Mathf.Sin(approach * Mathf.PI));
                parts.Head.localRotation = Quaternion.Euler(0, 0, HeadTilt(Span(ApproachStart, 0.95f)));
            }

            PlayCues(previous);
            return elapsed >= Duration;
        }

        private void Lunge()
        {
            float reach = Mathf.SmoothStep(0, 1, Span(LungeStart, LungeEnd));
            if (mascot != Mascot.Milo)
            {
                figure.localPosition = Vector3.forward * Mathf.Lerp(2.2f, 0.85f, reach);
                parts.ApplyWalkPose(-0.5f * Mathf.PI, reach * 0.55f);
                parts.Head.localRotation = Quaternion.Euler(9 * reach, 0, HeadTilt(1 - reach));
            }
            parts.Lunge(Span(LungeEnd, 2.30f));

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
                if (eyes != null)
                {
                    eyeLighting.SetFloat(Glow, emission);
                    eyes.SetPropertyBlock(eyeLighting);
                }
            }
        }

        private float HeadTilt(float amount) => mascot switch
        {
            Mascot.Pip => 22,
            Mascot.Milo => 12,
            _ => 8 * amount
        };

        private void PlayCues(float previous)
        {
            if (mascot != Mascot.Milo && previous < 0.62f && elapsed >= 0.62f)
                game.Audio.Play("foot_Wood0", figure.position, 0.55f);
            if (mascot != Mascot.Milo && previous < 1.02f && elapsed >= 1.02f)
                game.Audio.Play("foot_Wood1", figure.position, 0.55f);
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
            stage.gameObject.SetActive(false);
            Object.Destroy(stage.gameObject);
        }
    }
}
