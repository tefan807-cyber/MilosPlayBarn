using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlayBarn
{
    internal sealed class OpeningAdvert : IDisposable
    {
        internal const float Duration = 52f;
        private const float PitAt = 11.5f, StageAt = 24f, CardAt = 39f, VoiceAt = 44f;
        private const float TrackingAt = 47f, BlackAt = 48.7f, TitleAt = 49.6f;
        private const int SetLayer = 12;
        private const int ScreenLayer = 15;
        private readonly Transform root;
        private readonly Camera camera, playback;
        private readonly RenderTexture raw, picture;
        private readonly Material tape;
        private readonly AudioSource transport, jingle, voice, staticBurst;
        private readonly OpeningAdvertSets sets;
        private readonly float start;
        private readonly int firstFrame;
        private bool spoken, jumped, restartedJingle;
        private bool disposed;

        internal Texture Picture => picture;
        internal bool ShowLogo => Elapsed >= TitleAt;
        internal bool ShowPicture => Elapsed < BlackAt;
        internal bool ShowDate => Elapsed >= TrackingAt && Elapsed < BlackAt;
        internal bool ShowSkip => Elapsed < TrackingAt;
        private float Elapsed => Time.unscaledTime - start;

        internal OpeningAdvert(BarnGame game, BarnArt art)
        {
            root = BarnArt.Node("1986 opening advert", game.transform, new Vector3(0, 153, 0));
            sets = new OpeningAdvertSets(art, root);
            AssignLayer(sets.Root, SetLayer);
            raw = Target("Advert camera 4:3");
            picture = Target("Advert VHS 4:3");
            camera = CameraAt("Advert camera", root, SetLayer, raw, -5);
            camera.fieldOfView = 42;
            camera.backgroundColor = BarnArt.Color(0x472f48);

            Transform monitor = BarnArt.Node("VHS playback", root, new Vector3(0, 45, 0));
            tape = new Material(Resources.Load<Shader>("Shaders/ReelScreen"));
            tape.SetTexture("_BaseMap", raw);
            art.Shape("VHS picture", monitor, PrimitiveType.Quad, Vector3.zero,
                new Vector3(8f / 3f, 2, 1), tape).gameObject.layer = ScreenLayer;
            playback = CameraAt("VHS playback camera", monitor, ScreenLayer, picture, -4);
            playback.transform.localPosition = Vector3.back * 2f;
            playback.orthographic = true;
            playback.orthographicSize = 1;

            transport = Audio("VHS transport", "roomtone", 0.16f, true);
            staticBurst = Audio("VHS tracking", "static", 0.37f);
            jingle = Audio("Advert jingle", "advert_jingle", 0.60f);
            voice = Audio("Advert announcer", "advert_announcer", 0.87f);
            BarnAudio.PlayConfigured(transport);
            BarnAudio.PlayConfigured(staticBurst);
            BarnAudio.PlayConfigured(jingle);

            start = Time.unscaledTime;
            firstFrame = Time.frameCount;
            Frame(0);

            AudioSource Audio(string name, string clip, float gain, bool loop = false)
            {
                var source = BarnAudio.CreateSource(name, root, root.position, false);
                game.Audio.Configure(source, clip, gain, loop, false);
                source.ignoreListenerPause = true;
                var filter = source.gameObject.AddComponent<AudioLowPassFilter>();
                filter.cutoffFrequency = 3350;
                return source;
            }
        }

        internal bool Tick()
        {
            float t = Elapsed;
            if (t >= Duration || Time.frameCount > firstFrame && Input.anyKeyDown)
                return true;

            if (!restartedJingle && t >= StageAt)
            {
                restartedJingle = true;
                jingle.pitch = 0.94f;
                BarnAudio.PlayConfigured(jingle);
            }
            if (!spoken && t >= VoiceAt)
            {
                spoken = true;
                jingle.Stop();
                BarnAudio.PlayConfigured(voice);
            }
            if (!jumped && t >= TrackingAt)
            {
                jumped = true;
                BarnAudio.PlayConfigured(staticBurst);
            }
            if (t >= BlackAt)
            {
                transport.Stop();
                camera.enabled = playback.enabled = false;
                return false;
            }
            Frame(t);
            return false;
        }

        private void Frame(float t)
        {
            float travel;
            if (t < PitAt)
            {
                travel = t / PitAt;
                Aim(sets.Exterior, Vector3.Lerp(new Vector3(-8.8f, 3.85f, -21), new Vector3(-5.8f, 3.5f, -19), travel),
                    new Vector3(0, 2.35f, 1));
                camera.backgroundColor = BarnArt.Color(0x634654);
            }
            else if (t < StageAt)
            {
                travel = (t - PitAt) / (StageAt - PitAt);
                sets.PoseChildren(t - PitAt);
                Aim(sets.Pit, Vector3.Lerp(new Vector3(-4.5f, 2.9f, -8.4f), new Vector3(-2.9f, 2.6f, -7.5f), travel),
                    new Vector3(0, 0.98f, 0.25f));
                camera.backgroundColor = BarnArt.Color(0x362437);
            }
            else if (t < CardAt)
            {
                travel = (t - StageAt) / (CardAt - StageAt);
                sets.Wave(t - StageAt);
                Aim(sets.Stage, Vector3.Lerp(new Vector3(0, 2.12f, -11.6f), new Vector3(0.25f, 2.08f, -10.45f), travel),
                    new Vector3(0, 1.72f, 0.65f));
            }
            else
            {
                float jump = t >= TrackingAt ? Mathf.Sin(t * 75f) * 0.31f : 0;
                Aim(sets.Card, new Vector3(0, 1.6f + jump, -7.2f), new Vector3(0, 1.6f + jump, 0));
            }

            float burst = t >= TrackingAt ? 1 : t < 0.4f ? 0.66f : 0.085f;
            tape.SetFloat("_TapeTime", t);
            tape.SetFloat("_TapeDamage", burst);
        }

        private void Aim(Transform set, Vector3 eye, Vector3 target)
        {
            Vector3 position = set.TransformPoint(eye);
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(set.TransformPoint(target) - position));
        }

        private static RenderTexture Target(string name) =>
            new RenderTexture(640, 480, 24, RenderTextureFormat.ARGB32) { name = name, filterMode = FilterMode.Bilinear };

        private static Camera CameraAt(string name, Transform parent, int layer, RenderTexture target, float depth)
        {
            var view = BarnArt.Node(name, parent, Vector3.zero).gameObject.AddComponent<Camera>();
            view.cullingMask = 1 << layer;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.black;
            view.allowHDR = false;
            view.allowMSAA = false;
            view.nearClipPlane = 0.055f;
            view.farClipPlane = 58;
            view.aspect = 4f / 3f;
            view.depth = depth;
            view.targetTexture = target;
            return view;
        }

        private static void AssignLayer(Transform parent, int layer)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = layer;
            foreach (Light light in parent.GetComponentsInChildren<Light>(true))
                light.cullingMask = 1 << layer;
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            transport.Stop();
            jingle.Stop();
            voice.Stop();
            staticBurst.Stop();
            camera.enabled = playback.enabled = false;
            camera.targetTexture = playback.targetTexture = null;
            raw.Release();
            picture.Release();
            UnityEngine.Object.Destroy(raw);
            UnityEngine.Object.Destroy(picture);
            UnityEngine.Object.Destroy(tape);
            UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
