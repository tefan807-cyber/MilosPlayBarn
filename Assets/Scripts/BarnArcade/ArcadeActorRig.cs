using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PlayBarn
{
    public sealed class ArcadeActorRig : MonoBehaviour
    {
        // Claw Generic FBX contract. The playables drive its Animator directly, with no controller parameters.
        // Switch uses MascotParts and SwitchMascotController, and has no Animator parameters or clips.
        private const string ClawIdle = "Idle", ClawWalk = "Walk";
        public const string ClawScare = "Jumpscare";
        private const string ClawResource = "BarnArcade/Mascots/Claw/Claw";
        private const string SwitchResource = "BarnArcade/Mascots/Switch/Switch";
        private PlayableGraph graph;
        private AnimationClipPlayable idle, walk, scare;
        private AnimationMixerPlayable locomotion;
        private Material[] clawMaterials;
        private Renderer[] renderers;
        private Transform boom, elbow, claw;
        private Quaternion clawRest;
        private MascotParts parts;
        private SwitchMascotController mechanisms;
        private float stride;
        internal Transform Face { get; private set; }
        internal bool CanScare { get; private set; }

        internal static ArcadeActorRig Place(Transform parent, ArcadeStatueKind kind)
        {
            string resource = kind == ArcadeStatueKind.Claw ? ClawResource : SwitchResource;
            GameObject asset = Resources.Load<GameObject>(resource);
            if (asset == null)
                throw new System.InvalidOperationException("Missing supplied mascot model: " + resource);

            GameObject model = Instantiate(asset, parent, false);
            var rig = model.AddComponent<ArcadeActorRig>();
            rig.renderers = model.GetComponentsInChildren<Renderer>(true);
            rig.Face = Find(model.transform, "Head");
            if (kind == ArcadeStatueKind.Claw)
                rig.BindClaw(model.GetComponentInChildren<Animator>(true));
            else
            {
                rig.parts = model.GetComponent<MascotParts>();
                rig.mechanisms = model.AddComponent<SwitchMascotController>();
                rig.parts.enabled = false;
                rig.mechanisms.SetSwitchPosition(1);
                rig.CanScare = rig.parts.BindParts() && rig.mechanisms.switchLever &&
                    rig.mechanisms.clampJawA && rig.mechanisms.clampJawB && rig.mechanisms.flickerEye;
            }
            if (rig.Face == null)
                throw new System.InvalidOperationException("Missing Head pivot on " + kind);
            return rig;
        }

        private void BindClaw(Animator animator)
        {
            boom = Find(transform, "Boom_R");
            elbow = Find(transform, "BoomFore_R");
            claw = Find(transform, "Claw_R");
            if (animator == null)
            {
                Debug.LogWarning("Claw Generic Animator is missing.");
                return;
            }
            var clips = Resources.LoadAll<AnimationClip>(ClawResource);
            AnimationClip FindClip(string name) => System.Array.Find(clips,
                clip => clip.name == name || clip.name.EndsWith("|" + name, System.StringComparison.Ordinal));
            AnimationClip idleClip = FindClip(ClawIdle), walkClip = FindClip(ClawWalk), scareClip = FindClip(ClawScare);
            if (idleClip == null || walkClip == null)
                Debug.LogWarning("Claw FBX is missing Idle or Walk.");
            CanScare = scareClip != null && boom && elbow && claw;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Claw FBX Animator");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            locomotion = AnimationMixerPlayable.Create(graph, 2);
            idle = Connect(idleClip, 0);
            walk = Connect(walkClip, 1);
            if (scareClip != null)
                scare = AnimationClipPlayable.Create(graph, scareClip);
            var output = AnimationPlayableOutput.Create(graph, "Generic skeleton", animator);
            output.SetSourcePlayable(locomotion);
            graph.Play();
            ApplyClawTextures();
        }

        private AnimationClipPlayable Connect(AnimationClip clip, int port)
        {
            if (clip == null)
                return default;
            var animation = AnimationClipPlayable.Create(graph, clip);
            graph.Connect(animation, 0, locomotion, port);
            return animation;
        }

        internal void Walk(float speed, float seconds)
        {
            if (locomotion.IsValid())
            {
                float blend = idle.IsValid() ? Mathf.Clamp01(speed / 0.8f) : 1;
                KeepLooping(idle);
                KeepLooping(walk);
                locomotion.SetInputWeight(0, 1 - blend);
                locomotion.SetInputWeight(1, walk.IsValid() ? blend : 0);
                graph.Evaluate(seconds);
            }
            if (parts != null)
            {
                stride = Mathf.Repeat(stride + speed * seconds * 8f, Mathf.PI * 2);
                parts.ApplyWalkPose(stride, Mathf.Clamp01(speed / parts.fullWalkSpeed));
            }
        }

        private static void KeepLooping(AnimationClipPlayable clip)
        {
            if (!clip.IsValid())
                return;
            float duration = clip.GetAnimationClip().length;
            if (duration > 0 && clip.GetTime() >= duration)
                clip.SetTime(clip.GetTime() % duration);
        }

        internal void MoveSwitch(bool on)
        {
            mechanisms?.SetSwitchPosition(on ? 1 : 0);
            mechanisms?.SetRightHandGrip(on ? 0 : 1);
        }

        internal void Show(bool visible, int layer)
        {
            foreach (Renderer renderer in renderers)
            {
                renderer.forceRenderingOff = !visible;
                renderer.gameObject.layer = layer;
            }
        }

        internal void Attack(float progress, Vector3 lens)
        {
            if (scare.IsValid())
            {
                graph.GetOutput(0).SetSourcePlayable(scare);
                scare.SetTime(progress * scare.GetAnimationClip().length);
                graph.Evaluate(0);
                clawRest = claw.rotation;
                float reach = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.04f, 0.32f, progress));
                for (int n = 0; n < 3; n++)
                {
                    AimJoint(elbow, lens, reach);
                    AimJoint(boom, lens, reach);
                }
                claw.rotation = Quaternion.Slerp(clawRest, Quaternion.LookRotation(lens - claw.position), reach * 0.65f);
            }
            else if (mechanisms != null)
            {
                mechanisms.eyeFlickerEnabled = false;
                float lunge = Mathf.InverseLerp(0.28f, 0.62f, progress);
                mechanisms.Lunge(lunge);
                mechanisms.SetSwitchPosition(progress < 0.12f ? 1 : 0);
                mechanisms.SetRightHandGrip(progress > 0.12f ? 1 : 0);
                mechanisms.SetClampOpen(lunge);
                mechanisms.SetEyeFlicker(Mathf.Repeat(progress * 17f, 1) > 0.33f);
                mechanisms.ApplyPose(0.05f);
            }
        }

        private void AimJoint(Transform joint, Vector3 lens, float weight)
        {
            Vector3 current = claw.position - joint.position;
            Vector3 desired = lens - joint.position;
            joint.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(current, desired), weight) *
                joint.rotation;
        }

        private void ApplyClawTextures()
        {
            // The supplied material names identify the original albedo maps.
            var materials = new System.Collections.Generic.Dictionary<Material, Material>();
            var shader = Shader.Find("PlayBarn/Interior");
            foreach (Renderer renderer in renderers)
            {
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    Material original = slots[i];
                    if (original == null)
                        continue;
                    if (!materials.TryGetValue(original, out Material material))
                    {
                        material = new Material(shader) { name = original.name };
                        string map = original.name.ToLowerInvariant() switch
                        {
                            string n when n.Contains("orange") => "Orange_Enamel",
                            string n when n.Contains("red vinyl") => "Red_Vinyl",
                            string n when n.Contains("cream plush") => "Cream_Plush",
                            string n when n.Contains("oxidized") => "Oxidized_Steel",
                            string n when n.Contains("fiberglass") => "Mask_Fiberglass",
                            string n when n.Contains("rubber") => "Dark_Rubber",
                            string n when n.Contains("yellowed") => "Teeth",
                            _ => null
                        };
                        if (map != null)
                            material.SetTexture("_BaseMap", Resources.Load<Texture2D>("BarnArcade/Mascots/Claw/Textures/" + map));
                        else if (original.HasProperty("_Color"))
                            material.SetColor("_BaseColor", original.color);
                        if (original.name.Contains("amber lens"))
                            material.SetFloat("_Glow", 1);
                        materials.Add(original, material);
                    }
                    slots[i] = material;
                }
                renderer.sharedMaterials = slots;
            }
            clawMaterials = materials.Values.ToArray();
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform joint in root.GetComponentsInChildren<Transform>(true))
                if (joint.name == name)
                    return joint;
            return null;
        }

        private void OnDestroy()
        {
            if (graph.IsValid())
                graph.Destroy();
            if (clawMaterials != null)
                foreach (Material material in clawMaterials)
                    Destroy(material);
        }
    }
}
