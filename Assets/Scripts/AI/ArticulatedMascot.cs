using System;
using UnityEngine;

namespace PlayBarn
{
    public enum Mascot { Barnaby, Pip, Hollow, Milo }

    public sealed class ArticulatedMascot
    {
        public MascotParts Parts { get; }
        public Transform Spotlight { get; }
        public Vector3 Face => Spotlight.position;
        internal MeshRenderer Eyes { get; }
        private readonly MeshRenderer[] renderers;
        private bool visible = true;

        private static readonly int AlertEmission = Shader.PropertyToID("_AlertEmission");
        private static readonly Vector4 RedAlert = new Vector4(1.45f, 0.005f, 0.008f, 0.96f);
        private readonly MaterialPropertyBlock eyeProperties = new MaterialPropertyBlock();

        public ArticulatedMascot(Transform root, Mascot mascot)
        {
            GameObject prefab = Resources.Load<GameObject>("BarnArcade/Mascots/" + mascot);
            if (prefab == null)
                throw new InvalidOperationException("Missing articulated mascot " + mascot);
            var model = UnityEngine.Object.Instantiate(prefab, root, false);
            Parts = model.GetComponent<MascotParts>();
            Parts.Root = root;
            if (mascot == Mascot.Pip)
                PipSpecialJumpscare.TuneWalk(Parts);
            renderers = model.GetComponentsInChildren<MeshRenderer>();
            string eyeMesh = mascot switch
            {
                Mascot.Pip => "Eye_R__led",
                Mascot.Milo => "Head__lens",
                _ => "Head__eye"
            };
            Eyes = Array.Find(Parts.Head.GetComponentsInChildren<MeshRenderer>(), renderer => renderer.name == eyeMesh);
            if (Eyes == null)
                throw new InvalidOperationException("Missing eye mesh on " + mascot);
            var faceOffset = mascot == Mascot.Pip
                ? new Vector3(0, 0.055f, 0.17f)
                : new Vector3(0, 0.20f, 0.24f);
            Spotlight = BarnArt.Node("Mascot torch", Parts.Head, faceOffset);
        }

        internal void SetModelVisible(bool value)
        {
            if (value == visible)
                return;
            visible = value;
            foreach (MeshRenderer renderer in renderers)
                renderer.enabled = value;
        }

        internal void SetAlertEyes(bool alert)
        {
            Eyes.GetPropertyBlock(eyeProperties);
            eyeProperties.SetVector(AlertEmission, alert ? RedAlert : Vector4.zero);
            Eyes.SetPropertyBlock(eyeProperties);
        }

        public void Look(float angle) => Parts.Head.localRotation = Quaternion.Euler(0, angle, 0);
    }
}
