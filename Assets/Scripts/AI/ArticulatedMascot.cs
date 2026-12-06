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

        public ArticulatedMascot(Transform root, Mascot mascot)
        {
            GameObject prefab = Resources.Load<GameObject>("BarnArcade/Mascots/" + mascot);
            if (prefab == null)
                throw new InvalidOperationException("Missing articulated mascot " + mascot);
            var model = UnityEngine.Object.Instantiate(prefab, root, false);
            Parts = model.GetComponent<MascotParts>();
            Parts.Root = root;
            var faceOffset = mascot == Mascot.Pip
                ? new Vector3(0, 0.20f, 0.30f)
                : new Vector3(0, 0.20f, 0.24f);
            Spotlight = BarnArt.Node("Mascot torch", Parts.Head, faceOffset);
        }

        public void Look(float angle) => Parts.Head.localRotation = Quaternion.Euler(0, angle, 0);
    }
}
