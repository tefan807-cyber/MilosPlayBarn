using UnityEngine;

namespace PlayBarn
{
    public sealed class BarnProps
    {
        private readonly Building building;
        private BarnArt Art => building.Art;

        public BarnProps(Building building) => this.building = building;

        public void ArcadeCabinet(Transform parent, Vector3 at, float yaw, string title, Material accent, int wing)
        {
            Transform root = BarnArt.Node("Upright arcade cabinet", parent, at, yaw);
            Transform lower = building.FixedBox("Cabinet base", root, new Vector3(0, 0.63f, 0.04f),
                new Vector3(0.88f, 1.26f, 0.68f), Art.Wood);
            Transform upper = Art.Box("Monitor housing", root, new Vector3(0, 1.43f, 0.11f),
                new Vector3(0.88f, 0.87f, 0.58f), Art.Trim);
            Transform details = BarnArt.Node("Cabinet detail", root, Vector3.zero);

            Art.Box("Marquee", details, new Vector3(0, 1.85f, -0.21f), new Vector3(0.85f, 0.16f, 0.06f), Art.Cream);
            Art.Type(details, title, new Vector3(0, 1.852f, -0.246f), 0, 0.083f, BarnArt.Color(0x282720));
            Art.Box("Glass bezel", details, new Vector3(0, 1.45f, -0.2f),
                new Vector3(0.73f, 0.49f, 0.052f), Art.Charcoal);
            Transform crt = Art.Box("CRT", details, new Vector3(0, 1.45f, -0.232f),
                new Vector3(0.51f, 0.35f, 0.043f), Art.Screen);
            building.Power[wing].Register(crt.gameObject);
            for (int led = -2; led <= 2; led++)
                Art.Box("Scan marks", crt, new Vector3(0.02f * led, 0.14f * led, -0.51f),
                    new Vector3(0.56f - Mathf.Abs(led) * 0.12f, 0.026f, 0.02f), Art.Mint);

            Art.Box("Control deck", details, new Vector3(0, 1.12f, -0.31f),
                new Vector3(0.85f, 0.078f, 0.39f), Art.Metal);
            Art.Shape("Joystick", details, PrimitiveType.Capsule, new Vector3(-0.23f, 1.19f, -0.34f),
                new Vector3(0.059f, 0.063f, 0.059f), accent);
            for (int button = 0; button < 4; button++)
                Art.Shape("Arcade button", details, PrimitiveType.Cylinder,
                    new Vector3(0.06f + 0.12f * (button % 2), 1.168f, -0.22f - 0.11f * (button / 2)),
                    new Vector3(0.063f, 0.014f, 0.063f), button == 0 ? Art.Brass : Art.Red);
            Art.Box("Coin return", details, new Vector3(0.13f, 0.74f, -0.31f),
                new Vector3(0.21f, 0.23f, 0.039f), Art.Trim);
            Art.Box("Coin slot", details, new Vector3(0.13f, 0.82f, -0.333f),
                new Vector3(0.098f, 0.024f, 0.021f), Art.Brass);

            // The silhouette remains present at range. Near-only pieces are grouped by the LOD.
            Renderer[] close = root.GetComponentsInChildren<Renderer>();
            Renderer[] far = { lower.GetComponent<Renderer>(), upper.GetComponent<Renderer>() };
            var lod = root.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.09f, close), new LOD(0.007f, far) });
            lod.RecalculateBounds();
        }

        public void Table(Transform parent, Vector3 at, float yaw, bool hides)
        {
            Transform root = BarnArt.Node("Party table", parent, at, yaw);
            Transform board = Art.Box("Laminate top", root, new Vector3(0, 0.82f, 0),
                new Vector3(1.92f, 0.09f, 1.13f), Art.Wood, true);
            foreach (int side in new[] { -1, 1 })
            {
                Art.Box("Table legs", root, new Vector3(side * 0.78f, 0.39f, 0),
                    new Vector3(0.081f, 0.80f, 0.93f), Art.Metal, true);
                Art.Box("Tablecloth ends", root, new Vector3(side * 0.95f, 0.59f, 0),
                    new Vector3(0.035f, 0.39f, 1.16f), Art.Red);
            }
            Art.Box("Tablecloth", root, new Vector3(0, 0.868f, 0), new Vector3(1.97f, 0.021f, 1.17f), Art.Red);
            Art.Box("Rear skirt", root, new Vector3(0, 0.42f, 0.55f), new Vector3(1.96f, 0.72f, 0.035f),
                Art.Red, true);
            Art.Box("Hem", root, new Vector3(0, 0.28f, -0.56f), new Vector3(1.96f, 0.05f, 0.039f), Art.Red);
            if (!hides)
            {
                building.AddToNavigation(board);
                return;
            }

            building.AddToNavigation(board);
            AddHide(root, "table", new Vector3(0, 0.49f, -0.12f), new Vector3(0, 0.024f, -1.08f));
            board.gameObject.layer = BarnLayers.Device;
        }

        public void Locker(Transform parent, Vector3 at, float yaw, bool hides = true)
        {
            Transform root = BarnArt.Node("Coat locker", parent, at, yaw);
            Transform frame = BarnArt.Node("Locker shell", root, Vector3.zero);
            Art.Box("Locker back", frame, new Vector3(0, 1.06f, 0.38f), new Vector3(0.94f, 2.12f, 0.09f),
                Art.Metal, true);
            for (int side = -1; side <= 1; side += 2)
                Art.Box("Locker side", frame, new Vector3(side * 0.45f, 1.06f, 0), new Vector3(0.08f, 2.12f, 0.78f),
                    Art.Metal, true);
            Art.Box("Locker cap", frame, new Vector3(0, 2.08f, 0), new Vector3(0.95f, 0.09f, 0.82f), Art.Green);
            var blocker = BarnArt.Node("Locker navigation bounds", root, new Vector3(0, 1.05f, 0));
            blocker.localScale = new Vector3(0.92f, 2.1f, 0.79f);
            building.AddToNavigation(blocker);

            Transform hinge = BarnArt.Node("Louver hinge", root, new Vector3(-0.43f, 0, -0.40f));
            Art.Box("Lower louver", hinge, new Vector3(0.42f, 0.65f, 0),
                new Vector3(0.85f, 1.28f, 0.055f), Art.Green, true);
            Art.Box("Header", hinge, new Vector3(0.42f, 1.94f, 0),
                new Vector3(0.85f, 0.26f, 0.055f), Art.Green, true);
            for (int side = -1; side <= 1; side += 2)
                Art.Box("Door edge", hinge, new Vector3(0.42f + side * 0.37f, 1.55f, 0),
                    new Vector3(0.115f, 0.54f, 0.056f), Art.Green, true);
            for (int bar = 0; bar < 4; bar++)
            {
                Transform slat = Art.Box("Louver slat", hinge, new Vector3(0.42f, 1.36f + 0.12f * bar, 0),
                    new Vector3(0.70f, 0.052f, 0.065f), Art.Metal, true);
                slat.localRotation = Quaternion.Euler(19, 0, 0);
            }
            Art.Box("Latch", hinge, new Vector3(0.74f, 1.07f, -0.05f),
                new Vector3(0.15f, 0.08f, 0.11f), Art.Brass);
            if (!hides)
                return;
            HideSpot hiding = AddHide(root, "locker", new Vector3(0, 1.53f, -0.16f), new Vector3(0, 0.02f, -1.02f));
            hiding.Door = hinge;
            hiding.OpenYaw = -28;
            hiding.SetDoor(true);
        }

        public void Curtain(Transform parent, Vector3 at, float yaw)
        {
            Transform root = BarnArt.Node("Curtain hiding space", parent, at, yaw);
            Art.Box("Curtain rail", root, new Vector3(0, 2.58f, -0.31f), new Vector3(1.73f, 0.082f, 0.10f), Art.Brass);
            for (int index = 0; index < 13; index++)
            {
                float x = -0.76f + index * 0.127f;
                if (index == 6)
                    continue;
                Art.Shape("Velvet fold", root, PrimitiveType.Cylinder,
                    new Vector3(x, 1.32f, -0.32f + Mathf.Abs(x) * 0.13f),
                    new Vector3(0.158f, 1.23f - 0.04f * (index % 3), 0.24f), Art.Red, true);
            }
            AddHide(root, "curtain", new Vector3(0, 1.54f, 0.04f), new Vector3(0, 0.02f, -0.92f));
        }

        public void CrateHide(Transform parent, Vector3 at, float yaw)
        {
            Transform root = BarnArt.Node("Slatted packing crate", parent, at, yaw);
            Art.Box("Crate back", root, Vec(0, 0.63f, 0.56f), Vec(1.43f, 1.26f, 0.11f), Art.Wood, true);
            Art.Box("Crate lid", root, Vec(0, 1.23f, 0), Vec(1.45f, 0.12f, 1.24f), Art.Wood, true);
            foreach (int side in new[] { -1, 1 })
            {
                Art.Box("Crate side", root, Vec(side * 0.67f, 0.63f, 0), Vec(0.10f, 1.26f, 1.23f), Art.Wood, true);
                Art.Box("Corner strap", root, Vec(side * 0.59f, 0.63f, -0.64f), Vec(0.12f, 1.26f, 0.06f), Art.Trim);
            }
            for (int slat = 0; slat < 5; slat++)
                Art.Box("Crate slat", root, Vec(0, 0.124f + slat * 0.24f, -0.57f),
                    Vec(1.38f, 0.15f, 0.10f), Art.Wood, true);
            var footprint = BarnArt.Node("Crate navigation bounds", root, Vec(0, 0.62f, 0));
            footprint.localScale = Vec(1.45f, 1.24f, 1.23f);
            building.AddToNavigation(footprint);
            AddHide(root, "crate", Vec(0, 0.74f, 0.08f), Vec(0, 0.02f, -1.10f));
        }

        public void VentGrate(Transform parent, Vector3 at, float yaw)
        {
            Transform root = BarnArt.Node("Crawl access grille", parent, at, yaw);
            Transform hinge = BarnArt.Node("Grille hinge", root, Vec(-0.57f, 0, 0));
            for (int bar = 0; bar < 6; bar++)
                Art.Box("Grille bar", hinge, Vec(0.08f + bar * 0.193f, 0.56f, 0),
                    Vec(0.038f, 1.07f, 0.044f), Art.Metal, true);
            foreach (float height in new[] { 0.047f, 0.56f, 1.077f })
                Art.Box("Grille rail", hinge, Vec(0.55f, height, 0), Vec(1.13f, 0.048f, 0.05f), Art.Trim, true);

            HideSpot hiding = AddHide(root, "vent", Vec(0, 0.79f, 0.25f), Vec(0, 0.02f, -0.93f));
            hiding.Door = hinge;
            hiding.OpenYaw = -90;
            hiding.SetDoor(true);
        }

        private static Vector3 Vec(float x, float y, float z) => new Vector3(x, y, z);

        private HideSpot AddHide(Transform root, string kind, Vector3 view, Vector3 approach)
        {
            var spot = root.gameObject.AddComponent<HideSpot>();
            spot.Kind = kind;
            spot.ViewPoint = BarnArt.Node("Hidden view", root, view, 180);
            spot.Approach = BarnArt.Node("Exit position", root, approach, 180);
            building.Hides.Add(spot);
            return spot;
        }

        public void Counter(Transform parent, Vector3 at, float yaw, float width)
        {
            Transform root = BarnArt.Node("Service counter", parent, at, yaw);
            building.FixedBox("Counter frame", root, Vec(0, 0.53f, 0), Vec(width, 1.06f, 0.64f), Art.Green);
            Art.Box("Counter laminate", root, Vec(0, 1.08f, 0), Vec(width + 0.16f, 0.11f, 0.77f), Art.Wood);
            for (float x = -width / 2 + 0.25f; x < width / 2; x += 0.52f)
                Art.Box("Counter seam", root, Vec(x, 0.55f, -0.33f), Vec(0.037f, 0.96f, 0.032f), Art.Trim);
        }

        public void Shelf(Transform parent, Vector3 at, float yaw, float width)
        {
            Transform root = BarnArt.Node("Storage shelves", parent, at, yaw);
            building.FixedBox("Shelf back", root, Vec(0, 0.96f, 0.26f), Vec(width, 1.92f, 0.12f), Art.Metal);
            for (int row = 0; row < 4; row++)
                Art.Box("Shelf", root, Vec(0, 0.15f + row * 0.54f, -0.01f), Vec(width, 0.05f, 0.58f), Art.Metal, true);
            foreach (int side in new[] { -1, 1 })
                Art.Box("Upright", root, Vec(side * width / 2, 0.99f, -0.20f), Vec(0.052f, 1.98f, 0.075f), Art.Trim);
        }

        public void Crate(Transform parent, Vector3 at, float yaw, Vector3 size)
        {
            Transform root = BarnArt.Node("Shipping crate", parent, at, yaw);
            building.FixedBox("Box", root, Vec(0, size.y / 2, 0), size, Art.Wood);
            for (int beam = -1; beam <= 1; beam += 2)
                Art.Box("Slat", root, Vec(beam * size.x * 0.37f, size.y / 2, -size.z / 2),
                    Vec(0.105f, size.y, 0.038f), Art.Brass);
        }

        public void Paper(Transform parent, Vector3 at, float yaw, bool picture, string key = null)
        {
            Transform root = BarnArt.Node("Notice", parent, at, yaw);
            Transform sheet = Art.Box("Sheet", root, Vector3.zero,
                picture ? Vec(0.48f, 0.60f, 0.018f) : Vec(0.51f, 0.31f, 0.021f),
                picture ? Art.Drawing : Art.Paper, key != null);
            Art.Shape("Pushpin", root, PrimitiveType.Sphere, Vec(-0.15f, 0.11f, -0.022f),
                Vec(0.032f, 0.032f, 0.032f), Art.Red);
            if (key != null)
            {
                sheet.gameObject.layer = BarnLayers.Device;
                sheet.gameObject.AddComponent<Readable>().TextKey = key;
                Art.Type(root, "sign.memo", Vec(0, 0, -0.018f), 0, 0.073f, BarnArt.Color(0x463f34));
            }
        }

        public EvidencePickup Pickup(Transform parent, Evidence kind, Vector3 at, float yaw = 0)
        {
            Transform root = BarnArt.Node("Evidence " + kind, parent, at, yaw);
            Vector3 bounds;
            switch (kind)
            {
                case Evidence.Tape:
                    Art.Box("VHS shell", root, Vector3.zero, Vec(0.26f, 0.046f, 0.16f), Art.Trim);
                    Art.Box("VHS spine", root, Vec(0, 0.024f, 0), Vec(0.19f, 0.007f, 0.076f), Art.Paper);
                    Art.Box("VHS marker", root, Vec(0.07f, 0.027f, 0), Vec(0.044f, 0.008f, 0.077f), Art.Red);
                    bounds = Vec(0.29f, 0.10f, 0.21f);
                    break;
                case Evidence.Fuse:
                    Transform cylinder = Art.Shape("Porcelain", root, PrimitiveType.Cylinder, Vector3.zero,
                        Vec(0.09f, 0.087f, 0.09f), Art.Cream);
                    cylinder.localRotation = Quaternion.Euler(0, 0, 90);
                    foreach (int end in new[] { -1, 1 })
                    {
                        Transform cap = Art.Shape("Copper cap", root, PrimitiveType.Cylinder, Vec(end * 0.078f, 0, 0),
                            Vec(0.10f, 0.023f, 0.10f), Art.Brass);
                        cap.localRotation = cylinder.localRotation;
                    }
                    bounds = Vec(0.24f, 0.15f, 0.14f);
                    break;
                case Evidence.Doll:
                    Art.Shape("Head", root, PrimitiveType.Sphere, Vec(0, 0.17f, 0), Vec(0.18f, 0.17f, 0.13f), Art.Cream);
                    Art.Shape("Dress", root, PrimitiveType.Capsule, Vec(0, -0.026f, 0), Vec(0.15f, 0.14f, 0.12f), Art.Red);
                    foreach (int side in new[] { -1, 1 })
                    {
                        Art.Shape("Doll arm", root, PrimitiveType.Capsule, Vec(side * 0.092f, 0.005f, 0),
                            Vec(0.061f, 0.103f, 0.059f), Art.Cream);
                        Art.Box("Stitched eye", root, Vec(side * 0.035f, 0.18f, -0.063f),
                            Vec(0.022f, 0.014f, 0.016f), Art.Trim);
                    }
                    bounds = Vec(0.27f, 0.49f, 0.20f);
                    break;
                case Evidence.Drawing:
                    Art.Box("Child's drawing", root, Vector3.zero, Vec(0.40f, 0.50f, 0.028f), Art.Drawing);
                    bounds = Vec(0.46f, 0.55f, 0.10f);
                    break;
                default:
                    Art.Shape("Key bow", root, PrimitiveType.Cylinder, Vec(-0.068f, 0, 0), Vec(0.082f, 0.017f, 0.082f),
                        Art.Brass);
                    Art.Box("Key shaft", root, Vec(0.042f, 0, 0), Vec(0.17f, 0.024f, 0.029f), Art.Brass);
                    Art.Box("Key teeth", root, Vec(0.098f, 0, 0.025f), Vec(0.047f, 0.024f, 0.055f), Art.Brass);
                    Art.Box("Service key tag", root, Vec(-0.096f, -0.006f, -0.046f), Vec(0.11f, 0.024f, 0.06f), Art.Red);
                    bounds = Vec(0.27f, 0.115f, 0.21f);
                    break;
            }
            root.gameObject.layer = BarnLayers.Device;
            root.gameObject.AddComponent<BoxCollider>().size = bounds;
            var pickup = root.gameObject.AddComponent<EvidencePickup>();
            pickup.Kind = kind;
            building.Evidence.Add(pickup);
            return pickup;
        }
    }
}
