using UnityEngine;

namespace PlayBarn
{
    internal enum ArcadeStatueKind { Claw, Switch }

    internal sealed class ArcadeStatueModel
    {
        private readonly ArticulatedMascot rig;
        private float stride;
        private float blend;

        internal Transform Face => rig.Spotlight;

        internal ArcadeStatueModel(BarnArt art, Transform root, ArcadeStatueKind kind)
        {
            bool claw = kind == ArcadeStatueKind.Claw;
            rig = new ArticulatedMascot(root, claw ? Mascot.Milo : Mascot.Barnaby);
            rig.Parts.enabled = false; // The statue's agent supplies its own walk and reach pose.
            var tint = new MaterialPropertyBlock();
            foreach (var renderer in rig.Parts.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.GetPropertyBlock(tint);
                tint.SetColor("_BaseColor", BarnArt.Color(claw ? 0xc48254u : 0xc1c2afu));
                tint.SetFloat("_Glow", claw ? 0.18f : 0.14f);
                renderer.SetPropertyBlock(tint);
            }

            if (claw)
                FitClaw(art, root, rig.Parts.handR);
            else
                FitTools(art, root, rig.Parts.hips);
        }

        private static void FitClaw(BarnArt art, Transform root, Transform hand)
        {
            Material rust = art.ArcadeAtmosphere("Rust", 0.68f, 0.42f, 0.045f);
            Transform claw = BarnArt.Node("Salvaged prize machine claw", root, root.InverseTransformPoint(hand.position));
            claw.localPosition += new Vector3(-0.045f, -0.15f, 0.15f);
            claw.SetParent(hand, true);
            art.Shape("Three-jaw claw motor", claw, PrimitiveType.Cylinder, new Vector3(0, 0.04f, 0),
                new Vector3(0.33f, 0.11f, 0.31f), rust);
            art.Shape("Bearing ring", claw, PrimitiveType.Cylinder, new Vector3(0, -0.075f, 0),
                new Vector3(0.27f, 0.037f, 0.27f), art.Metal);
            for (int i = 0; i < 3; i++)
            {
                Transform prong = BarnArt.Node("Steel claw prong", claw, Vector3.zero, i * 120f);
                art.Box("Hinged upper prong", prong, new Vector3(0.21f, -0.21f, 0),
                    new Vector3(0.10f, 0.32f, 0.13f), rust).localRotation = Quaternion.Euler(0, 0, 25f);
                art.Box("Curved claw tip", prong, new Vector3(0.235f, -0.42f, 0),
                    new Vector3(0.085f, 0.25f, 0.10f), art.Metal).localRotation = Quaternion.Euler(0, 0, -25f);
            }
        }

        private static void FitTools(BarnArt art, Transform root, Transform hips)
        {
            Transform belt = BarnArt.Node("Electrician tool belt", root, root.InverseTransformPoint(hips.position));
            belt.SetParent(hips, true);
            Material leather = art.Material(null, 0x4f3321, 0, glow: 0.09f);
            art.Shape("Leather belt band", belt, PrimitiveType.Cylinder, new Vector3(0, 0.045f, 0),
                new Vector3(0.74f, 0.062f, 0.47f), leather);
            art.Box("Steel belt buckle", belt, new Vector3(0, 0.046f, 0.24f),
                new Vector3(0.145f, 0.13f, 0.063f), art.Metal);
            foreach (int side in new[] { -1, 1 })
                art.Box("Canvas tool pouch", belt, new Vector3(side * 0.32f, -0.056f, 0.105f),
                    new Vector3(0.22f, 0.26f, 0.21f), leather).localRotation = Quaternion.Euler(0, side * 20, 0);
            Transform wrench = art.Box("Spanner shaft", belt, new Vector3(0.31f, 0.018f, 0.225f),
                new Vector3(0.045f, 0.32f, 0.043f), art.Metal);
            wrench.localRotation = Quaternion.Euler(0, 0, -22);
            art.Box("Spanner head", belt, new Vector3(0.366f, 0.154f, 0.225f),
                new Vector3(0.105f, 0.083f, 0.055f), art.Metal);
            Transform beacon = BarnArt.Node("Yellow electrician lamp", root, new Vector3(0.30f, 1.73f, 0.25f));
            art.Box("Lamp cage", beacon, Vector3.zero, new Vector3(0.19f, 0.23f, 0.13f), art.Trim);
            art.Box("Yellow glass", beacon, Vector3.forward * 0.073f, new Vector3(0.14f, 0.18f, 0.037f),
                art.Material(null, 0xf1d05a, 0, glow: 1.65f));
        }

        internal void Animate(float speed, float delta, float scan, float reach = 0)
        {
            stride = Mathf.Repeat(stride + speed * delta * 8.5f, Mathf.PI * 2);
            blend = Mathf.MoveTowards(blend, Mathf.Clamp01(speed / 1.14f), delta * 7f);
            rig.Parts.ApplyWalkPose(stride, blend);
            rig.Look(scan);
            rig.Parts.Lunge(reach);
            if (reach > 0)
                rig.Parts.upperArmR.localRotation *= Quaternion.Euler(-54f * reach, 0, 0);
        }
    }
}
