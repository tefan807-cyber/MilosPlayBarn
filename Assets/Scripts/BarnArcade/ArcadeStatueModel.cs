using UnityEngine;

namespace PlayBarn
{
    internal enum ArcadeStatueKind { Claw, Switch }

    internal sealed class ArcadeStatueModel
    {
        private readonly Transform leftLeg;
        private readonly Transform rightLeg;
        private readonly Transform head;
        private readonly Transform hand;
        private float stride;
        internal Transform Face { get; }

        internal ArcadeStatueModel(BarnArt art, Transform root, ArcadeStatueKind kind)
        {
            bool claw = kind == ArcadeStatueKind.Claw;
            var shell = art.Material("Steel", claw ? 0x706b49u : 0x4c5655u, 0.8f, glow: 0.16f);
            var edge = art.Material("Steel", claw ? 0x9e8252u : 0x796751u, 0.7f, glow: 0.19f);
            var lamp = art.Material(null, claw ? 0x916731u : 0x734629u, 0, glow: 0.8f);
            float width = claw ? 0.98f : 0.59f;
            art.Box("Service cabinet", root, new Vector3(0, 1.13f, 0), new Vector3(width, 0.96f, 0.50f), shell);
            art.Box("Faceplate", root, new Vector3(0, 1.16f, 0.267f), new Vector3(width * 0.81f, 0.72f, 0.08f), art.Trim);
            for (int i = 0; i < 3; i++)
                art.Box("Air grille", root, new Vector3(0, 1.02f + i * 0.095f, 0.313f),
                    new Vector3(width * 0.52f, 0.024f, 0.018f), edge);

            leftLeg = Leg(-1);
            rightLeg = Leg(1);
            Transform Leg(int side)
            {
                Transform joint = BarnArt.Node("Knee", root, new Vector3(side * width * 0.31f, 0.70f, 0));
                art.Box("Drive block", joint, new Vector3(0, -0.22f, 0), new Vector3(0.17f, 0.48f, 0.23f), edge);
                art.Box("Foot", joint, new Vector3(0, -0.62f, 0.085f), new Vector3(0.25f, 0.16f, 0.43f), art.Trim);
                return joint;
            }

            head = BarnArt.Node("Sensor plate", root, new Vector3(0, 1.73f, 0));
            art.Box("Sensor housing", head, Vector3.zero, new Vector3(width * 0.76f, 0.32f, 0.44f), edge);
            for (int side = -1; side <= 1; side += 2)
                art.Box("Lens", head, new Vector3(side * width * 0.18f, 0.02f, 0.23f),
                    new Vector3(0.095f, 0.075f, 0.035f), lamp);
            Face = BarnArt.Node("Voice grille", head, new Vector3(0, 0.035f, 0.29f));

            hand = BarnArt.Node(claw ? "Three-prong arm" : "Breaker tool", root, new Vector3(width * 0.52f, 1.43f, 0.04f));
            art.Box("Mechanical arm", hand, new Vector3(0.12f, -0.29f, 0),
                new Vector3(0.16f, 0.68f, 0.19f), shell);
            if (claw)
            {
                art.Shape("Claw spindle", hand, PrimitiveType.Sphere, new Vector3(0.12f, -0.65f, 0),
                    new Vector3(0.22f, 0.25f, 0.22f), edge);
                for (int i = 0; i < 3; i++)
                {
                    Transform hinge = BarnArt.Node("Grabber hinge", hand, new Vector3(0.12f, -0.67f, 0), i * 120);
                    art.Box("Grabber tine", hinge, new Vector3(0, -0.18f, 0.12f),
                        new Vector3(0.075f, 0.28f, 0.073f), edge).localRotation = Quaternion.Euler(21, 0, 0);
                }
            }
            else
            {
                art.Box("Insulated handle", hand, new Vector3(0.12f, -0.65f, 0.036f),
                    new Vector3(0.113f, 0.23f, 0.137f), art.Red);
                art.Box("Contact probe", hand, new Vector3(0.12f, -0.76f, 0.14f),
                    new Vector3(0.065f, 0.083f, 0.31f), edge);
                art.Box("Porcelain conduit", head, new Vector3(-0.22f, 0.22f, 0),
                    new Vector3(0.09f, 0.21f, 0.09f), art.Cream);
            }
        }

        internal void Animate(float speed, float delta, float scan, float reach = 0)
        {
            stride += speed * delta * 5f;
            float pace = Mathf.Sin(stride) * Mathf.Min(speed * 12f, 25);
            leftLeg.localRotation = Quaternion.Euler(pace, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(-pace, 0, 0);
            head.localRotation = Quaternion.Euler(reach * 5, scan, 0);
            hand.localRotation = Quaternion.Euler(-reach * 72 - pace * 0.33f, 0, -9);
        }
    }
}
