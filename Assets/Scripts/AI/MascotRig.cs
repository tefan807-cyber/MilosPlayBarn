using UnityEngine;

namespace PlayBarn
{
    public enum Mascot { Barnaby, Pip, Hollow, Milo }

    public sealed class MascotRig
    {
        public Transform Root { get; }
        public Transform Head { get; }
        public Transform Spotlight { get; }
        public Vector3 Face => Head.TransformPoint(new Vector3(0, 0.06f, 0.31f));
        internal Material EyeMaterial { get; }

        private readonly BarnArt art;
        private readonly Mascot mascot;
        private readonly Transform body;
        private readonly Transform jaw;
        private readonly Transform[] hips = new Transform[2];
        private readonly Transform[] knees = new Transform[2];
        private readonly Transform[] arms = new Transform[2];
        private readonly Transform[] elbows = new Transform[2];
        private readonly Material skin;
        private readonly Material inset;
        private readonly Material pupil;
        private readonly float bulk;
        private readonly float height;
        private float gait;
        private float stance;

        public MascotRig(BarnArt art, Transform root, Mascot mascot, bool instanceEyes = false)
        {
            this.art = art;
            this.mascot = mascot;
            Root = root;
            bulk = mascot == Mascot.Hollow ? 1.18f : mascot == Mascot.Pip ? 0.86f : 1f;
            height = mascot == Mascot.Hollow ? 0.98f : 1f;
            skin = art.Material("Fabric", SkinColor(mascot), 0.9f, shine: 0.11f);
            inset = art.Material("Fabric", MuzzleColor(mascot), 0.95f);
            Material sharedEye = art.Material(null, mascot == Mascot.Pip ? 0xdabc79u : 0xdad3b1u, 0, 0.26f);
            EyeMaterial = instanceEyes ? new Material(sharedEye) : sharedEye;
            pupil = art.Material(null, 0x0d1210, 0);
            body = BarnArt.Node("Mascot body", root, Vector3.zero);
            Orb("Torso shell", body, V(0, 1.36f, 0), V(0.79f * bulk, 0.92f, 0.53f * bulk), skin);
            Orb("Belly panel", body, V(0, 1.33f, 0.221f * bulk), V(0.55f * bulk, 0.63f, 0.16f), inset);
            Orb("Hip frame", body, V(0, 0.933f, 0), V(0.62f * bulk, 0.36f, 0.44f), skin);
            Orb("Neck gimbal", body, V(0, 1.78f, 0), V(0.24f, 0.23f, 0.26f), art.Trim);
            BuildLimbs();
            Speaker();

            Head = BarnArt.Node("Head hinge", body, V(0, 2.08f * height, 0.015f));
            Orb("Head shell", Head, V(0, 0.04f, 0), V(0.70f * bulk, 0.64f, 0.59f), skin);
            jaw = BarnArt.Node("Jaw hinge", Head, V(0, -0.16f, 0.08f));
            Orb("Lower jaw", jaw, V(0, -0.062f, 0.118f), V(0.46f * bulk, 0.19f, 0.29f), inset);
            Orb("Mouth recess", Head, V(0, -0.169f, 0.235f), V(0.44f * bulk, 0.092f, 0.202f), art.Trim);
            Orb("Muzzle", Head, V(0, -0.080f, 0.228f), V(0.49f * bulk, 0.172f, 0.266f), inset);
            BuildFace(instanceEyes);
            BuildSilhouette();
            Spotlight = BarnArt.Node("Torch gimbal", Head, V(0, -0.085f, 0.38f));
            Spotlight.localRotation = Quaternion.Euler(12, 0, 0);
        }

        private void BuildLimbs()
        {
            for (int index = 0; index < 2; index++)
            {
                int side = index == 0 ? -1 : 1;
                hips[index] = BarnArt.Node("Hip", body, V(side * 0.234f * bulk, 0.916f, 0));
                Orb("Thigh shell", hips[index], V(0, -0.16f, 0), V(0.295f * bulk, 0.42f, 0.32f), skin);
                knees[index] = BarnArt.Node("Knee", hips[index], V(0, -0.405f, 0.015f));
                Orb("Knee joint", knees[index], V(0, 0, 0), V(0.23f, 0.24f, 0.24f), art.Trim);
                Orb("Shin shell", knees[index], V(0, -0.19f, 0), V(0.29f * bulk, 0.37f, 0.32f), skin);
                Orb("Padded boot", knees[index], V(0, -0.379f, 0.102f), V(0.39f * bulk, 0.23f, 0.54f),
                    mascot == Mascot.Milo ? art.Red : inset);
                art.Box("Heel sole", knees[index], V(0, -0.469f, 0.063f), V(0.29f * bulk, 0.043f, 0.38f), art.Trim);

                arms[index] = BarnArt.Node("Shoulder", body, V(side * 0.392f * bulk, 1.64f, -0.015f));
                Orb("Shoulder ring", arms[index], Vector3.zero, V(0.27f, 0.29f, 0.28f), art.Trim);
                Orb("Upper arm", arms[index], V(0, -0.173f, 0), V(0.27f * bulk, 0.38f, 0.28f), skin);
                elbows[index] = BarnArt.Node("Elbow", arms[index], V(0, -0.377f, 0.028f));
                Orb("Elbow joint", elbows[index], Vector3.zero, V(0.18f, 0.19f, 0.18f), art.Brass);
                Orb("Forearm", elbows[index], V(0, -0.13f, 0), V(0.237f * bulk, 0.29f, 0.245f), skin);
                Orb("Mitten", elbows[index], V(0, -0.322f, 0.026f), V(0.242f * bulk, 0.24f, 0.225f), inset);
                Orb("Thumb", elbows[index], V(-side * 0.095f, -0.313f, 0.066f), V(0.096f, 0.147f, 0.11f), inset);
            }
        }

        private void Speaker()
        {
            art.Box("Speaker plate", body, V(0, 1.22f, 0.310f * bulk),
                V(0.16f, 0.125f, 0.055f), art.Trim);
            for (int side = -2; side <= 2; side++)
                art.Box("Speaker slot", body, V(0, 1.22f + side * 0.019f, 0.342f * bulk),
                    V(0.118f, 0.006f, 0.009f), art.Brass);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int stitch = 0; stitch < 5; stitch++)
                    art.Box("Fabric stitch", body, V(side * 0.19f, 1.48f + stitch * 0.028f, 0.265f),
                        V(0.028f, 0.008f, 0.017f), art.Trim);
            }
        }

        private void BuildFace(bool scare)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.154f * bulk;
                bool darkEye = scare && mascot == Mascot.Milo && side > 0;
                Orb("Eye socket", Head, V(x, 0.084f, 0.265f), V(0.22f, 0.206f, 0.128f), art.Trim);
                Orb("Glass eye", Head, V(x, 0.084f, 0.306f), V(0.141f, 0.133f, 0.086f), darkEye ? pupil : EyeMaterial);
                Orb("Black lens", Head, V(x + side * 0.012f, 0.082f, 0.349f),
                    V(0.065f, 0.084f, 0.026f), pupil);
                Orb("Catchlight", Head, V(x + 0.012f, 0.106f, 0.365f), V(0.021f, 0.018f, 0.012f), darkEye ? pupil : art.Mint);
                Transform brow = art.Box("Brow seam", Head, V(x, 0.206f, 0.247f),
                    V(0.187f, 0.042f, 0.066f), art.Trim);
                brow.localRotation = Quaternion.Euler(0, 0, side * (mascot == Mascot.Barnaby ? 16 : -7));
            }

            Material nose = mascot == Mascot.Milo ? art.Red : art.Trim;
            Orb("Nose", Head, V(0, -0.044f, 0.369f),
                mascot == Mascot.Milo ? V(0.149f, 0.143f, 0.139f) : V(0.13f, 0.077f, 0.093f), nose);
            if (mascot == Mascot.Barnaby)
            {
                for (int side = -1; side <= 1; side += 2)
                    art.Box("Rabbit incisor", Head, V(side * 0.031f, -0.158f, 0.365f),
                        V(0.052f, 0.090f, 0.052f), art.Cream);
            }
        }

        private void BuildSilhouette()
        {
            switch (mascot)
            {
                case Mascot.Barnaby:
                    Ear(-1, 0.47f, -14);
                    Ear(1, 0.62f, 12);
                    Bow(art.Red);
                    break;
                case Mascot.Pip:
                    Orb("Beak", Head, V(0, -0.035f, 0.355f), V(0.37f, 0.17f, 0.43f), art.Brass);
                    Orb("Mandible", jaw, V(0, -0.021f, 0.33f), V(0.30f, 0.10f, 0.38f), art.Ochre);
                    for (int feather = -1; feather <= 1; feather++)
                    {
                        Transform quill = Orb("Crest feather", Head, V(feather * 0.075f, 0.357f, -0.08f),
                            V(0.105f, 0.35f - Mathf.Abs(feather) * 0.05f, 0.15f), art.Red);
                        quill.localRotation = Quaternion.Euler(-17, 0, -feather * 19);
                    }
                    break;
                case Mascot.Hollow:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Orb("Bear ear", Head, V(side * 0.33f * bulk, 0.28f, -0.049f),
                            V(0.28f * bulk, 0.285f, 0.17f), side == 1 ? art.Metal : skin);
                        Orb("Ear lining", Head, V(side * 0.33f * bulk, 0.28f, 0.019f),
                            V(0.15f, 0.156f, 0.081f), inset);
                    }
                    art.Box("Reused shoulder shell", arms[0], V(0, -0.129f, 0.095f), V(0.18f, 0.31f, 0.12f), art.Metal);
                    Bow(art.Trim);
                    break;
                default:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int puff = 0; puff < 4; puff++)
                            Orb("Clown wig", Head, V(side * (0.335f + puff * 0.012f), 0.07f + puff * 0.071f, -0.105f),
                                V(0.22f, 0.20f, 0.29f), art.Red);
                        Orb("Painted cheek", Head, V(side * 0.237f, -0.084f, 0.25f), V(0.112f, 0.082f, 0.082f), art.Red);
                    }
                    Transform hat = BarnArt.Node("Clown cap", Head, V(0.086f, 0.314f, -0.044f));
                    hat.localRotation = Quaternion.Euler(0, 0, -13);
                    art.Shape("Hat brim", hat, PrimitiveType.Cylinder, Vector3.zero, V(0.39f, 0.027f, 0.36f), art.Trim);
                    art.Shape("Hat crown", hat, PrimitiveType.Cylinder, V(0, 0.1f, 0), V(0.26f, 0.1f, 0.26f), art.Green);
                    Orb("Hat button", hat, V(0, 0.218f, 0), V(0.105f, 0.105f, 0.105f), art.Red);
                    Bow(art.Brass);
                    break;
            }
        }

        private void Ear(int side, float length, float tilt)
        {
            Transform ear = BarnArt.Node("Rabbit ear hinge", Head, V(side * 0.197f, 0.269f, -0.055f));
            ear.localRotation = Quaternion.Euler(side == 1 ? -8 : 17, 0, side * tilt);
            Orb("Rabbit ear shell", ear, V(0, length * 0.54f, 0), V(0.169f, length, 0.142f), skin);
            Orb("Rabbit ear lining", ear, V(0, length * 0.56f, 0.069f), V(0.088f, length * 0.75f, 0.049f), inset);
        }

        private void Bow(Material material)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Transform wing = art.Box("Tie wing", body, V(side * 0.103f, 1.64f, 0.257f),
                    V(0.169f, 0.105f, 0.084f), material);
                wing.localRotation = Quaternion.Euler(0, 0, side * 19);
            }
            Orb("Tie knot", body, V(0, 1.64f, 0.296f), V(0.109f, 0.101f, 0.093f), material);
        }

        public void Motion(float speed, float look, bool alarm, float delta)
        {
            stance = Mathf.MoveTowards(stance, Mathf.Clamp01(speed * 1.02f), delta * 3.2f);
            gait += speed * delta * (mascot == Mascot.Hollow ? 5.2f : 6.3f);
            float stride = Mathf.Sin(gait) * stance;
            body.localPosition = V(0, Mathf.Abs(stride) * 0.035f, 0);
            body.localRotation = Quaternion.Euler(alarm ? 7 : 1, 0, -stride * 2.5f);
            Head.localRotation = Quaternion.Euler(alarm ? -3 : 2, look, stride * 2f);
            jaw.localRotation = Quaternion.Euler((alarm ? 8 : 2) + Mathf.Abs(stride) * 6, 0, 0);
            for (int index = 0; index < 2; index++)
            {
                float direction = index == 0 ? -1 : 1;
                hips[index].localRotation = Quaternion.Euler(stride * 29 * direction, 0, direction * 3);
                knees[index].localRotation = Quaternion.Euler(Mathf.Max(0, stride * direction) * 27, 0, 0);
                arms[index].localRotation = Quaternion.Euler(-stride * 27 * direction - (alarm ? 17 : 4), 0,
                    direction * 9);
                elbows[index].localRotation = Quaternion.Euler(-12 - Mathf.Abs(stride) * 20, 0, 0);
            }
        }

        public void Lunge(float progress)
        {
            // The closer staging needs a shallower lean to keep the muzzle in front of the lens.
            body.localRotation = Quaternion.Euler(6 * progress, 0, 0);
            Head.localRotation = Quaternion.Euler(-6 * progress, 7 * (1 - progress), 0);
            for (int index = 0; index < 2; index++)
            {
                arms[index].localRotation = Quaternion.Euler(-48 * progress, 0, index == 0 ? -11 : 11);
                elbows[index].localRotation = Quaternion.Euler(-19 * progress, 0, 0);
            }
        }

        internal void SetJaw(float degrees) => jaw.localRotation = Quaternion.Euler(degrees, 0, 0);

        private Transform Orb(string name, Transform node, Vector3 at, Vector3 size, Material material) =>
            art.Shape(name, node, PrimitiveType.Sphere, at, size, material);

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static uint SkinColor(Mascot id) => id switch
        {
            Mascot.Barnaby => 0x949d79,
            Mascot.Pip => 0xb98351,
            Mascot.Hollow => 0x7d8988,
            _ => 0x9b6760
        };

        private static uint MuzzleColor(Mascot id) => id switch
        {
            Mascot.Barnaby => 0xd8c29a,
            Mascot.Pip => 0xcfb07b,
            Mascot.Hollow => 0xa8ab9d,
            _ => 0xe0c59b
        };
    }
}
