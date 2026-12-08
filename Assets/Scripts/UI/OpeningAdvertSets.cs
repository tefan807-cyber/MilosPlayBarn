using UnityEngine;

namespace PlayBarn
{
    // Isolated, noninteractive sets built with the same barn materials, primitive meshes and mascot models as the game.
    internal sealed class OpeningAdvertSets
    {
        private readonly BarnArt art;
        private readonly Transform[] children = new Transform[3];
        private readonly ArticulatedMascot[] cast = new ArticulatedMascot[4];
        private readonly Quaternion[] arms = new Quaternion[4];
        private readonly Quaternion[] elbows = new Quaternion[4];
        private readonly Mascot[] billing = { Mascot.Barnaby, Mascot.Milo, Mascot.Pip, Mascot.Hollow };

        internal Transform Root { get; }
        internal Transform Exterior { get; }
        internal Transform Pit { get; }
        internal Transform Stage { get; }
        internal Transform Card { get; }

        internal OpeningAdvertSets(BarnArt art, Transform parent)
        {
            this.art = art;
            Root = BarnArt.Node("Advert filming sets", parent, Vector3.zero);
            Exterior = BarnArt.Node("Dusk car park", Root, Vector3.zero);
            Pit = BarnArt.Node("Play area", Root, Vector3.right * 80);
            Stage = BarnArt.Node("Mascot show", Root, Vector3.right * 160);
            Card = BarnArt.Node("Station card", Root, Vector3.right * 240);
            BuildExterior();
            BuildPit();
            BuildStage();
            BuildCard();
        }

        private void BuildExterior()
        {
            var asphalt = art.Material(null, 0x65596a, 0, glow: 0.34f);
            var siding = art.Material("Wood", 0xb45e50, 0.4f, glow: 0.31f);
            var cream = art.Material(null, 0xe8bd82, 0, glow: 0.58f);
            var window = art.Material(null, 0xe7a955, 0, glow: 0.76f);
            art.Box("Car park", Exterior, new Vector3(0, -0.14f, -6), new Vector3(52, 0.26f, 31), asphalt);
            art.Box("Centre siding", Exterior, new Vector3(0, 2.25f, 3.2f), new Vector3(18.6f, 4.5f, 10.5f), siding);
            for (int side = -1; side <= 1; side += 2)
            {
                art.Box("Roof pitch", Exterior, new Vector3(side * 4.75f, 5.46f, 3.2f),
                    new Vector3(10.25f, 0.30f, 11.3f), art.Trim).localRotation = Quaternion.Euler(0, 0, -side * 12);
                for (int bay = 0; bay < 3; bay++)
                {
                    float x = side * (3.9f + bay * 1.9f);
                    art.Box("Lit play centre window", Exterior, new Vector3(x, 1.95f, -2.09f),
                        new Vector3(1.46f, 1.39f, 0.11f), window);
                    art.Box("Window mullion", Exterior, new Vector3(x, 1.95f, -2.17f),
                        new Vector3(0.059f, 1.45f, 0.035f), art.Trim);
                }
            }
            art.Box("Bright entry", Exterior, new Vector3(0, 1.13f, -2.11f), new Vector3(2.86f, 2.26f, 0.13f), window);
            art.Box("Awning", Exterior, new Vector3(0, 2.49f, -2.44f), new Vector3(3.6f, 0.19f, 0.94f), cream);
            art.Box("Lit signbox", Exterior, new Vector3(0, 3.46f, -2.20f), new Vector3(8.4f, 1.12f, 0.3f), cream);
            art.Type(Exterior, "advert.name", new Vector3(0, 3.46f, -2.40f), 0, 0.54f, BarnArt.Color(0x773231), 7.75f);
            for (int stripe = -4; stripe <= 4; stripe++)
                art.Box("Painted bay line", Exterior, new Vector3(stripe * 2.72f, -0.002f, -6.2f),
                    new Vector3(0.075f, 0.016f, 4.8f), cream);
            Car(new Vector3(-8.25f, 0, -6.6f), 4f, 0xa85952);
            Car(new Vector3(-3.14f, 0, -7.1f), -6f, 0xb9b190);
            Car(new Vector3(4.89f, 0, -6.7f), 8f, 0x50767e);
            Car(new Vector3(8.1f, 0, -8f), -7f, 0xb0804d);
            Lamp(Exterior, new Vector3(0, 5, -6), 0xffc071, 11f, 22f);
            Lamp(Exterior, new Vector3(-11, 9, -13), 0xb9b8eb, 9f, 31f);
        }

        private void Car(Vector3 position, float yaw, uint color)
        {
            Transform car = BarnArt.Node("Parked car", Exterior, position, yaw);
            var paint = art.Material(null, color, 0, glow: 0.25f);
            var glass = art.Material(null, 0x595869, 0, glow: 0.35f);
            var lens = art.Material(null, 0xd97458, 0, glow: 0.62f);
            art.Box("Car body", car, new Vector3(0, 0.61f, 0), new Vector3(1.85f, 0.57f, 4.38f), paint);
            art.Box("Cabin windows", car, new Vector3(0, 1, -0.24f), new Vector3(1.55f, 0.53f, 2.22f), glass);
            art.Box("Roof", car, new Vector3(0, 1.30f, -0.27f), new Vector3(1.55f, 0.11f, 1.84f), paint);
            art.Box("Rear chrome bumper", car, new Vector3(0, 0.45f, -2.22f), new Vector3(1.86f, 0.095f, 0.11f), art.Metal);
            foreach (float side in new[] { -1f, 1f })
            {
                art.Box("Tail light", car, new Vector3(side * 0.67f, 0.68f, -2.21f),
                    new Vector3(0.35f, 0.15f, 0.08f), lens);
                foreach (float axle in new[] { -1.38f, 1.43f })
                    art.Shape("Tyre", car, PrimitiveType.Cylinder, new Vector3(side * 0.91f, 0.32f, axle),
                        new Vector3(0.62f, 0.14f, 0.62f), art.Charcoal).localRotation = Quaternion.Euler(0, 0, 90);
            }
        }

        private void BuildPit()
        {
            var pink = art.Material("Fabric", 0xa84c66, 0.7f, glow: 0.29f);
            var mustard = art.Material(null, 0xe5ad5c, 0, glow: 0.30f);
            var shadow = art.Material(null, 0x382b38, 0, glow: 0.075f);
            art.Box("Play hall floor", Pit, new Vector3(0, -0.14f, 0), new Vector3(16, 0.28f, 14), art.Carpet);
            art.Box("Pastel play hall wall", Pit, new Vector3(0, 2.1f, 4.4f), new Vector3(16, 4.2f, 0.14f), pink);
            art.Box("Rear play mat", Pit, new Vector3(0, 0.33f, 2.69f), new Vector3(8.7f, 0.66f, 0.36f), mustard);
            art.Box("Near play mat", Pit, new Vector3(0, 0.31f, -2.6f), new Vector3(8.7f, 0.62f, 0.34f), pink);
            foreach (float side in new[] { -1f, 1f })
                art.Box("Side play mat", Pit, new Vector3(side * 4.25f, 0.33f, 0), new Vector3(0.36f, 0.66f, 5.36f), mustard);
            Material[] colors =
            {
                mustard, pink, art.Material(null, 0x568b91, 0, glow: 0.27f),
                art.Material(null, 0xdca480, 0, glow: 0.34f)
            };
            var random = new System.Random(1986);
            for (int row = 0; row < 12; row++)
            for (int column = 0; column < 19; column++)
            {
                float size = 0.30f + (float)random.NextDouble() * 0.18f;
                var point = new Vector3(-3.94f + column * 0.43f + (float)random.NextDouble() * 0.18f,
                    0.16f + (float)random.NextDouble() * 0.20f,
                    -2.40f + row * 0.41f + (float)random.NextDouble() * 0.19f);
                art.Shape("Play ball", Pit, PrimitiveType.Sphere, point, Vector3.one * size, colors[random.Next(colors.Length)]);
            }
            for (int i = 0; i < children.Length; i++)
            {
                Transform figure = children[i] = BarnArt.Node("Child silhouette", Pit, new Vector3(-2.15f + i * 2.1f, 0, 0.5f + i * 0.36f));
                float height = i == 1 ? 1.36f : 1.19f;
                art.Shape("Head", figure, PrimitiveType.Sphere, new Vector3(0, height, 0),
                    new Vector3(0.31f, 0.32f, 0.30f), shadow);
                art.Shape("Torso", figure, PrimitiveType.Capsule, new Vector3(0, height - 0.48f, 0),
                    new Vector3(0.42f, 0.38f, 0.29f), shadow);
                for (int side = -1; side <= 1; side += 2)
                    art.Shape("Arm", figure, PrimitiveType.Capsule,
                        new Vector3(side * 0.24f, height - 0.47f, 0), new Vector3(0.15f, 0.3f, 0.15f), shadow)
                        .localRotation = Quaternion.Euler(0, 0, side * 12f);
            }
            Lamp(Pit, new Vector3(0, 2.7f, 3.62f), 0xeab676, 15f, 13f);
            Lamp(Pit, new Vector3(-5, 4.3f, -4), 0xb2a7be, 3f, 12f);
        }

        internal void PoseChildren(float elapsed)
        {
            // Cut into a held pose. One child starts moving again a beat late.
            for (int i = 0; i < children.Length; i++)
            {
                float motion = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.4f + i * 0.8f, 6.1f + i * 0.8f, elapsed));
                children[i].localRotation = Quaternion.Euler(0, Mathf.Sin(elapsed * 1.35f + i) * 10f * motion,
                    Mathf.Sin(elapsed * 0.9f + i) * 3f * motion);
            }
        }

        private void BuildStage()
        {
            var red = art.Material("Fabric", 0x903d50, 0.6f, glow: 0.28f);
            var gold = art.Material(null, 0xd9a15d, 0, glow: 0.45f);
            art.Box("Stage deck", Stage, new Vector3(0, -0.17f, 0), new Vector3(14, 0.34f, 9), art.Wood);
            art.Box("Show curtain", Stage, new Vector3(0, 2.18f, 3.70f), new Vector3(14, 4.62f, 0.19f), red);
            for (int fold = -14; fold <= 14; fold++)
                art.Box("Curtain fold", Stage, new Vector3(fold * 0.47f, 2.18f, 3.57f),
                    new Vector3(0.17f, 4.4f, 0.18f), red);
            art.Box("Scalloped header", Stage, new Vector3(0, 3.83f, 1.8f), new Vector3(13, 0.40f, 0.21f), gold);
            art.Type(Stage, "advert.name", new Vector3(0, 3.82f, 1.66f), 0, 0.26f, BarnArt.Color(0x51293b), 4.4f);
            for (int i = 0; i < cast.Length; i++)
            {
                Transform position = BarnArt.Node(billing[i].ToString(), Stage,
                    new Vector3(-3.34f + i * 2.23f, 0, i == 1 ? 0.25f : 0.75f), 180);
                cast[i] = new ArticulatedMascot(position, billing[i]);
                cast[i].Parts.enabled = false;
                arms[i] = cast[i].Parts.upperArmR.localRotation;
                elbows[i] = cast[i].Parts.forearmR.localRotation;
            }
            Lamp(Stage, new Vector3(-2.4f, 3.8f, -2.9f), 0xffdfa1, 29f, 15f);
            Lamp(Stage, new Vector3(4, 2.8f, -1.5f), 0xe5a0ab, 12f, 14f);
        }

        internal void Wave(float elapsed)
        {
            for (int i = 0; i < cast.Length; i++)
            {
                ArticulatedMascot mascot = cast[i];
                float time = elapsed - (i == 1 ? 0 : i == 2 ? 0.25f : 0.10f);
                float waving = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 0.7f, time));
                float swing = Mathf.Sin(time * (i == 1 ? 3.4f : 3.14f) + i * 0.2f);
                if (i == 3 && elapsed > 9.1f && elapsed < 10.0f)
                    swing = 0.18f;
                mascot.Parts.upperArmR.localRotation = arms[i] * Quaternion.Euler(-8f * waving, 0,
                    waving * (116f + swing * (i == 1 ? 13f : 8f)));
                mascot.Parts.forearmR.localRotation = elbows[i] * Quaternion.Euler(0, 0, waving * (22f + swing * 17f));
                mascot.Look(i == 2 ? 9f : Mathf.Sin(time * 1.65f) * (i == 1 ? 7f : 2f));
                mascot.Parts.Lunge(i == 1 ? 0.16f + swing * 0.055f : i == 0 ? 0.10f : 0);
            }
        }

        private void BuildCard()
        {
            var teal = art.Material(null, 0x447681, 0, glow: 0.89f);
            var gold = art.Material(null, 0xe6ae66, 0, glow: 0.88f);
            art.Box("Advert title card", Card, new Vector3(0, 1.6f, 0), new Vector3(12, 8, 0.15f), teal);
            foreach (float side in new[] { -1f, 1f })
            {
                art.Box("Gold horizontal frame", Card, new Vector3(0, 1.6f + side * 2.16f, -0.09f),
                    new Vector3(6.16f, 0.065f, 0.035f), gold);
                art.Box("Gold vertical frame", Card, new Vector3(side * 3.07f, 1.6f, -0.09f),
                    new Vector3(0.065f, 4.36f, 0.035f), gold);
            }
            art.Type(Card, "advert.name", new Vector3(0, 2.18f, -0.14f), 0, 0.58f, BarnArt.Color(0xffe5b6), 5.68f);
            art.Type(Card, "advert.hours", new Vector3(0, 0.91f, -0.14f), 0, 0.26f, BarnArt.Color(0xffe5b6), 5.51f);
            Lamp(Card, new Vector3(0, 2.5f, -3.2f), 0xffecba, 5f, 9f);
        }

        private static void Lamp(Transform parent, Vector3 position, uint color, float intensity, float range)
        {
            var light = BarnArt.Node("Advert set light", parent, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = BarnArt.Color(color);
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }
    }
}
