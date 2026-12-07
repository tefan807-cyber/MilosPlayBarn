using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlayBarn
{
    // The CRT films a separate miniature so the patrols and puzzles in the live map never enter the tape.
    internal sealed class ReelFootage : IDisposable
    {
        private const int Layer = 12;
        private readonly BarnArt art;
        private readonly Transform set;
        private readonly Transform showStage;
        private readonly Transform door;
        private readonly Transform silhouette;
        private readonly Light showLight;
        private readonly Light sideLight;
        private readonly Camera camera;
        private readonly RenderTexture output;
        private readonly Material screenMaterial;
        private readonly ArticulatedMascot[] crew = new ArticulatedMascot[4];
        private readonly Transform[] stands = new Transform[4];
        private Transform arcade;
        private float lastPosition = -1;
        private bool lastPreview;
        private int renderThrough;

        internal ReelFootage(BarnArt art, Transform parent, Renderer screen)
        {
            this.art = art;
            set = BarnArt.Node("Archive filming sets", parent, Vector3.up * 112);
            showStage = BarnArt.Node("October show", set, Vector3.zero);
            var floor = art.Material("Wood", 0x685d48, 1, glow: 0.17f);
            var velvet = art.Material("Fabric", 0xa85351, 0.7f, glow: 0.22f);
            var trim = art.Material(null, 0x413d33, 0, glow: 0.14f);
            art.Box("Stage floor", showStage, new Vector3(0, -0.17f, 1), new Vector3(13, 0.34f, 12), floor);
            art.Box("Back curtain", showStage, new Vector3(0, 2, 4), new Vector3(14, 4.5f, 0.18f), velvet);
            art.Box("Left wall", showStage, new Vector3(-5.55f, 1.85f, 1.8f), new Vector3(2.1f, 3.7f, 0.2f), trim);
            art.Box("Right wall", showStage, new Vector3(5.55f, 1.85f, 1.8f), new Vector3(2.1f, 3.7f, 0.2f), trim);
            for (int side = -1; side <= 1; side += 2)
                for (int fold = 0; fold < 7; fold++)
                    art.Box("Curtain fold", showStage, new Vector3(side * (4.1f + fold * 0.24f), 2, 3.81f),
                        new Vector3(0.15f, 4, 0.28f), velvet);

            art.Box("Show lintel", showStage, new Vector3(0, 3.42f, -0.48f), new Vector3(11.7f, 0.44f, 0.32f), trim);
            art.Type(showStage, "sign.stage", new Vector3(0, 3.4f, -0.66f), 0, 0.21f, BarnArt.Color(0xb7a477), 4);
            for (int lamp = -4; lamp <= 4; lamp++)
                art.Box("Footlight", showStage, new Vector3(lamp, 0.06f, -1.6f), new Vector3(0.21f, 0.13f, 0.18f),
                    art.Material(null, 0xbc905f, 0, glow: 0.46f));

            door = BarnArt.Node("Unmapped left door", showStage, new Vector3(-5.13f, 0, 1.63f));
            var doorway = art.Material(null, 0xb99b63, 0, glow: 0.60f);
            art.Box("Door frame", door, new Vector3(0, 1.15f, 0), new Vector3(1.10f, 2.3f, 0.16f), doorway);
            art.Box("Door panel", door, new Vector3(0, 1.10f, -0.10f), new Vector3(0.93f, 2.08f, 0.055f), art.Wood);
            art.Box("Door handle", door, new Vector3(0.28f, 0.99f, -0.15f), new Vector3(0.10f, 0.05f, 0.04f), doorway);

            silhouette = PlaceFifthFigure(art, showStage, new Vector3(0.18f, 0, 3.05f));

            for (int i = 0; i < crew.Length; i++)
            {
                stands[i] = BarnArt.Node("Recorded mascot", showStage, new Vector3(-3.43f + i * 2.28f, 0, 0.58f), 180);
                stands[i].localScale = Vector3.one * 1.22f;
                crew[i] = new ArticulatedMascot(stands[i], (Mascot)i);
                crew[i].Parts.enabled = false;
            }
            showLight = Lamp(showStage, new Vector3(-2.3f, 2.4f, -1.6f), new Color(1f, 0.77f, 0.52f), 25f, 16f);
            sideLight = Lamp(showStage, new Vector3(2.6f, 2.4f, -1.6f), new Color(1f, 0.65f, 0.43f), 22f, 16f);
            Lamp(showStage, new Vector3(0.15f, 2.25f, 3.85f), new Color(0.49f, 0.67f, 0.54f), 3.5f, 5f);
            AssignLayer(showStage);

            output = new RenderTexture(384, 260, 24, RenderTextureFormat.ARGB32)
            {
                name = "Physical CRT feed",
                filterMode = FilterMode.Bilinear
            };
            camera = BarnArt.Node("Archive camera", set, Vector3.zero).gameObject.AddComponent<Camera>();
            camera.cullingMask = 1 << Layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.052f, 0.049f, 0.043f);
            camera.fieldOfView = 41;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60;
            camera.allowMSAA = false;
            camera.allowHDR = false;
            camera.depth = -2;
            camera.targetTexture = output;
            camera.enabled = false;

            screenMaterial = new Material(Resources.Load<Shader>("Shaders/ReelScreen"));
            screenMaterial.SetTexture("_BaseMap", output);
            screen.sharedMaterial = screenMaterial;
            Display(0, false);
        }

        internal void Display(float seconds, bool preview)
        {
            // Keep the camera enabled through the next frame even if called twice before rendering.
            bool changed = lastPosition != seconds || lastPreview != preview || !output.IsCreated();
            if (changed)
                renderThrough = Time.frameCount + 1;
            camera.enabled = Time.frameCount <= renderThrough;
            if (!changed)
                return;

            lastPosition = seconds;
            lastPreview = preview;
            screenMaterial.SetFloat("_TapeTime", seconds);
            if (preview)
            {
                if (arcade == null)
                {
                    arcade = BarnArt.Node("Recorded arcade floor", set, new Vector3(120, 0, 0));
                    BarnArcadeLevel.BuildReelView(art, arcade);
                    Lamp(arcade, new Vector3(-3.5f, 3.5f, -14.2f), new Color(0.90f, 0.76f, 0.49f), 42f, 19f);
                    Lamp(arcade, new Vector3(-4.1f, 3.15f, -7.0f), new Color(0.56f, 0.76f, 0.59f), 36f, 21f);
                    AssignLayer(arcade);
                }
                Aim(arcade, new Vector3(-2.7f, 2.13f, -17.4f), new Vector3(-8f, 1.24f, -8f));
                return;
            }

            int cue = ReelAnomalies.At(seconds);
            bool afterShow = seconds >= ReelAnomalies.ShowEnds;
            door.gameObject.SetActive(cue == 1);
            silhouette.gameObject.SetActive(cue == 2);
            showLight.intensity = afterShow ? cue == 2 ? 5.8f : 2.5f : 25f;
            sideLight.intensity = afterShow ? 3.0f : 22f;
            for (int i = 0; i < crew.Length; i++)
            {
                bool backwards = i == (int)Mascot.Milo && cue == 0;
                stands[i].localRotation = Quaternion.Euler(0, backwards ? 0 : 180, 0);
                float phase = cue == 0
                    ? Mathf.Repeat((seconds - ReelAnomalies.Timecode(0)) / 14f, 1f) * Mathf.PI * 2
                    : seconds * 0.23f;
                crew[i].Parts.ApplyWalkPose(phase + i * 0.6f, afterShow ? 0 : 0.70f);
                crew[i].Parts.Lunge(afterShow ? 0 : Mathf.Max(0, Mathf.Sin(phase)) * 0.35f);
                crew[i].Look(afterShow ? 0 : Mathf.Sin(phase + i) * 12);
            }
            Aim(showStage, new Vector3(-0.1f, 1.98f, -9.3f), new Vector3(cue == 1 ? -0.72f : 0, 1.32f, 1.3f));
        }

        internal static Transform PlaceFifthFigure(BarnArt art, Transform parent, Vector3 at, bool security = false)
        {
            Transform figure = BarnArt.Node("Fifth figure", parent, at);
            var shadow = security ? art.Material(null, 0xbacabb, 0, glow: 0.37f) :
                art.Material(null, 0x55443a, 0, glow: 0.42f);
            art.Shape("Head", figure, PrimitiveType.Sphere, new Vector3(0, 1.57f, 0),
                new Vector3(0.36f, 0.43f, 0.34f), shadow);
            art.Shape("Body", figure, PrimitiveType.Capsule, new Vector3(0, 0.91f, 0),
                new Vector3(0.52f, 0.56f, 0.31f), shadow);
            for (int side = -1; side <= 1; side += 2)
                art.Shape("Arm", figure, PrimitiveType.Capsule, new Vector3(side * 0.31f, 0.89f, 0),
                    new Vector3(0.14f, 0.36f, 0.14f), shadow);
            return figure;
        }

        private void Aim(Transform stage, Vector3 from, Vector3 at)
        {
            Vector3 eye = stage.TransformPoint(from);
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(stage.TransformPoint(at) - eye));
        }

        private static Light Lamp(Transform stage, Vector3 at, Color color, float intensity, float range)
        {
            Light lamp = BarnArt.Node("Recorded light", stage, at).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = color;
            lamp.intensity = intensity;
            lamp.range = range;
            lamp.shadows = LightShadows.None;
            lamp.cullingMask = 1 << Layer;
            return lamp;
        }

        private static void AssignLayer(Transform root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = Layer;
        }

        public void Dispose()
        {
            if (camera != null)
            {
                camera.enabled = false;
                camera.targetTexture = null;
            }
            output.Release();
            UnityEngine.Object.Destroy(output);
            UnityEngine.Object.Destroy(screenMaterial);
            UnityEngine.Object.Destroy(set.gameObject);
        }
    }
}
