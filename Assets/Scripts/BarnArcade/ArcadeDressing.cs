using UnityEngine;

namespace PlayBarn
{
    internal static class ArcadeDressing
    {
        internal static void Lobby(Building world, Transform hall, float center)
        {
            BarnArt art = world.Art;
            Material concrete = art.ArcadeAtmosphere("Concrete", 0.72f);
            Material steel = art.ArcadeAtmosphere("Rust", 0.68f, 0.42f, 0.045f);
            world.CrossWall(hall, ArcadeAnnex.HallLeft, ArcadeAnnex.EntranceZ, -7, steel, concrete);
            world.CrossWall(hall, ArcadeAnnex.HallRight, ArcadeAnnex.EntranceZ, -7, steel, concrete);
            world.Ceiling(hall, new Vector3(center, 3.18f, -10), new Vector3(2.66f, 0.23f, 6));
            art.Box("Checker tile over the service passage", hall, new Vector3(center, 0.009f, -10),
                new Vector3(2.40f, 0.020f, 6), art.ArcadeAtmosphere("Checker", 0.27f));

            Vector3 fitting = new Vector3(center, 2.92f, -9.95f);
            art.Shape("Pendant shade", hall, PrimitiveType.Cylinder, fitting + Vector3.up * 0.08f,
                new Vector3(0.52f, 0.075f, 0.52f), steel);
            Material amber = art.Material(null, 0xe9ad65, 0, glow: 1.35f);
            art.Shape("Single warm bulb", hall, PrimitiveType.Sphere, fitting,
                new Vector3(0.15f, 0.16f, 0.15f), amber);
            Practical(world.Power[0], hall, "2700 K pendant pool", fitting + Vector3.down * 0.10f,
                Vector3.down, 2700f, 5.5f, 8f, 146f);

            foreach (int side in new[] { -1, 1 })
            {
                float wall = center + side * 1.035f;
                for (int i = 0; i < 3; i++)
                {
                    float y = 2.34f + i * 0.075f;
                    Segment(art, hall, "Wall cable", new Vector3(wall, y, -7.40f),
                        new Vector3(wall, y - 0.09f, -10.17f - i * 0.12f), 0.023f, art.Charcoal);
                    Segment(art, hall, "Sagging cable", new Vector3(wall, y - 0.09f, -10.17f - i * 0.12f),
                        new Vector3(wall, y, -12.84f), 0.023f, art.Charcoal);
                    Segment(art, hall, "Cable drop", new Vector3(wall, y, -12.84f),
                        new Vector3(wall, 0.56f + i * 0.04f, -12.84f), 0.023f, art.Charcoal);
                }
                Transform stack = BarnArt.Node("Abandoned CRT stack", hall,
                    new Vector3(center + 0.89f * side, 0, side == -1 ? -11.35f : -8.48f), side * 90f);
                CrtStack(art, stack);
            }

            Transform poster = BarnArt.Node("Torn Milo poster", hall, new Vector3(center - 1.046f, 1.50f, -10.33f), -90);
            poster.localRotation *= Quaternion.Euler(0, 0, -6);
            art.Shape("Weathered paper", poster, PrimitiveType.Quad, Vector3.zero, new Vector3(0.62f, 0.84f, 1),
                art.ArcadeAtmosphere("MiloPoster", repeat: 0, glow: 0.095f));
            art.Type(poster, "arcade.decor.milo", new Vector3(0, 0.294f, -0.012f), 0, 0.16f,
                BarnArt.Color(0xd8b179), 0.46f);
            WarningStrip(art, hall, new Vector3(center, 0.12f, -12.77f), 0);
            WarningStrip(art, hall, new Vector3(center + 1.06f, 1.50f, -11.48f), 90);
            art.Box("Red emergency fitting", hall, new Vector3(center, 2.78f, -12.80f),
                new Vector3(0.24f, 0.085f, 0.113f), art.Material(null, 0x9c1811, 0, glow: 1.45f));
        }

        internal static void Aisle(Building world, Transform arcade, PowerCircuit circuit)
        {
            BarnArt art = world.Art;
            Material rust = art.ArcadeAtmosphere("Rust", 0.68f, 0.42f, 0.045f);
            Material concrete = art.ArcadeAtmosphere("Concrete", 0.72f);
            for (int row = 0; row < 3; row++)
            {
                float z = -18f + row * 4.3f;
                art.Box("Suspended arcade ceiling", arcade, new Vector3(0, 3.13f, z),
                    new Vector3(21.7f, 0.17f, 4.27f), concrete);
                art.Box("Neon channel", arcade, new Vector3(0, 3.011f, z),
                    new Vector3(1.75f, 0.08f, 0.20f), rust);
                if (row == 0)
                {
                    Transform tube = art.Box("Unlit arcade tube", arcade, new Vector3(0, 2.955f, z),
                        new Vector3(1.57f, 0.035f, 0.067f), art.Ceiling);
                    circuit.Register(tube.gameObject);
                }
                else
                {
                    art.Box("Broken unlit tube", arcade, new Vector3(-0.63f, 2.964f, z),
                        new Vector3(0.47f, 0.028f, 0.038f), art.Ceiling).localRotation = Quaternion.Euler(0, 0, -5);
                    art.Box("Empty neon socket", arcade, new Vector3(0.71f, 2.955f, z),
                        new Vector3(0.12f, 0.06f, 0.09f), art.Trim);
                }
            }

            // Suspended ceiling: a rod from every panel corner up to the sloped roof underside.
            float ridgeX = 2.06f;
            float ridgeY = 11.2793f;
            float roofFall = (ridgeY - 10.1401f) / 10.85f;
            float panelTop = 3.215f;
            for (int row = 0; row < 3; row++)
            {
                float z = -18f + row * 4.3f;
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * 10.73f;
                    float worldX = arcade.TransformPoint(new Vector3(x, panelTop, z)).x;
                    float roof = ridgeY - roofFall * Mathf.Abs(worldX - ridgeX);
                    foreach (int end in new[] { -1, 1 })
                        art.Box("Ceiling hanger rod", arcade,
                            new Vector3(x, (panelTop + roof) * 0.5f, z + end * 2.015f),
                            new Vector3(0.05f, roof - panelTop, 0.05f), art.Trim);
                }
            }

            // The outer edge reads as a designed soffit instead of a cut slab.
            foreach (int side in new[] { -1, 1 })
            {
                art.Box("Soffit fascia", arcade, new Vector3(0, 3.065f, -13.7f + side * 6.365f),
                    new Vector3(21.7f, 0.30f, 0.14f), concrete);
                art.Box("Soffit fascia", arcade, new Vector3(side * 10.78f, 3.065f, -13.7f),
                    new Vector3(0.14f, 0.30f, 12.59f), concrete);
            }

            // The lobby is the first sightline for both arcade statues.
            var entranceBulb = new Vector3(0, 3.05f, -23.4f);
            art.Shape("Arcade entrance pendant shade", arcade, PrimitiveType.Cylinder, entranceBulb + Vector3.up * 0.093f,
                new Vector3(0.52f, 0.08f, 0.52f), rust);
            Transform bulb = art.Shape("Arcade entrance warm bulb", arcade, PrimitiveType.Sphere, entranceBulb,
                new Vector3(0.15f, 0.16f, 0.15f), art.Material(null, 0xe9ad65, 0, glow: 1.35f));
            circuit.Register(bulb.gameObject);
            Practical(circuit, arcade, "Arcade entrance pendant pool", entranceBulb + Vector3.down * 0.10f,
                Vector3.down, 2700f, 5.5f, 8.4f, 133f);
            foreach (int side in new[] { -1, 1 })
                WarningStrip(art, arcade, new Vector3(side * 2.43f, 1.12f, -20.13f), 0);
        }

        private static void CrtStack(BarnArt art, Transform stack)
        {
            for (int i = 0; i < 3; i++)
            {
                Transform unit = BarnArt.Node("Discarded television", stack,
                    new Vector3((i % 2 - 0.5f) * 0.075f, i * 0.322f + 0.18f, 0), (i - 1) * 11);
                art.Box("CRT casing", unit, Vector3.zero, new Vector3(0.52f, 0.31f, 0.36f), art.Trim);
                art.Box("CRT glass", unit, new Vector3(-0.033f, 0, -0.188f),
                    new Vector3(0.37f, 0.237f, 0.024f), art.Charcoal);
                art.Box("Tuner grille", unit, new Vector3(0.20f, 0.022f, -0.19f),
                    new Vector3(0.039f, 0.18f, 0.025f), art.Wood);
            }
        }

        private static void WarningStrip(BarnArt art, Transform parent, Vector3 at, float yaw)
        {
            Transform tape = BarnArt.Node("Warning tape", parent, at, yaw);
            tape.localRotation *= Quaternion.Euler(0, 0, 4.5f);
            art.Box("Yellow warning tape", tape, Vector3.zero,
                new Vector3(0.82f, 0.093f, 0.022f), art.Material(null, 0xc89936, 0, glow: 0.19f));
            for (int i = -3; i <= 3; i++)
                art.Box("Diagonal black marking", tape, new Vector3(i * 0.107f, 0, -0.015f),
                    new Vector3(0.057f, 0.104f, 0.009f), art.Charcoal).localRotation = Quaternion.Euler(0, 0, -28);
        }

        private static void Segment(BarnArt art, Transform parent, string name, Vector3 from, Vector3 to, float diameter, Material material)
        {
            Vector3 offset = to - from;
            art.Shape(name, parent, PrimitiveType.Cylinder, (from + to) * 0.5f,
                new Vector3(diameter, offset.magnitude * 0.5f, diameter), material).localRotation =
                Quaternion.FromToRotation(Vector3.up, offset);
        }

        private static void Practical(PowerCircuit circuit, Transform parent, string name, Vector3 at,
            Vector3 direction, float kelvin, float range, float intensity, float angle)
        {
            Light lamp = BarnArt.Node(name, parent, at).gameObject.AddComponent<Light>();
            lamp.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, direction);
            lamp.type = LightType.Spot;
            lamp.useColorTemperature = true;
            lamp.colorTemperature = kelvin;
            lamp.range = range;
            lamp.intensity = intensity;
            lamp.spotAngle = angle;
            lamp.innerSpotAngle = angle * 0.61f;
            lamp.shadows = LightShadows.None;
            circuit.Register(lamp.gameObject);
        }
    }
}
