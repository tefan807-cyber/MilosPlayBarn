using UnityEngine;

namespace PlayBarn
{
    public sealed class ArcadeFloor
    {
        public static readonly Vector3 Start = new Vector3(4.45f, 0.03f, -4.95f);
        public static readonly Vector3 TitleCamera = new Vector3(4.35f, 1.66f, 14.35f);
        public static readonly Vector3 TitleFocus = new Vector3(5.31f, 2.03f, 20.42f);

        private readonly Building building;
        private readonly BarnProps props;
        private BarnArt Art => building.Art;

        public ArcadeFloor(Building building)
        {
            this.building = building;
            props = new BarnProps(building);
        }

        public void Construct()
        {
            Transform arcade = BarnArt.Node("Arcade floor", building.Root, Vector3.zero);
            building.Floor(arcade, V(15, -0.145f, 11), V(30, 0.29f, 22), Art.Tile, Surface.Tile);
            building.Ceiling(arcade, V(15, 3.50f, 11), V(30.3f, 0.28f, 22.3f));
            building.LongWall(arcade, 0, 0, 3.30f, Art.Green);
            building.LongWall(arcade, 0, 5.65f, 30, Art.Green);
            building.LongWall(arcade, 22, 0, 19.5f, Art.Red);
            building.LongWall(arcade, 22, 24.1f, 30, Art.Red);
            building.CrossWall(arcade, 0, 0, 12.8f, Art.Green);
            building.CrossWall(arcade, 0, 15.8f, 22, Art.Red);
            building.CrossWall(arcade, 30, 0, 8.5f, Art.Green);
            building.CrossWall(arcade, 30, 11.3f, 22, Art.Green);
            building.LockedGate(arcade, V(21.8f, 0, 22), 0, 4.6f, "sign.maintenance", "gate.maintenance");
            building.LockedGate(arcade, V(30, 0, 9.90f), 90, 2.8f, "sign.party", "gate.party");
            building.LockedGate(arcade, V(0, 0, 14.30f), -90, 3f, "sign.ballpit", "gate.ballpit");

            building.Door(arcade, V(4.48f, 0, 0), 0, 2.34f, true);
            building.CrossWall(arcade, 8.30f, 2.15f, 5.1f, Art.Green);
            building.CrossWall(arcade, 8.30f, 7.22f, 9.3f, Art.Green);
            building.Door(arcade, V(8.30f, 0, 6.16f), 90, 2.12f, true);
            building.Sign(arcade, "sign.floor", V(8.47f, 2.68f, 6.16f), 90, 2.04f, 0.26f);
            building.Sign(arcade, "sign.floor", V(4.48f, 2.68f, -0.15f), 0, 2.19f, 0.29f);

            Art.Box("Entry carpet", arcade, V(4.50f, 0.006f, 2.50f), V(3.8f, 0.012f, 5f), Art.Carpet, true)
                .gameObject.AddComponent<FloorSurface>().Kind = Surface.Carpet;

            AddArcadeMachines(arcade);
            AddStage(arcade);
            AddPrizeCounter(arcade);
            AddRepairCorner(arcade);
            AddOffice();

            building.Lamp(arcade, V(4.45f, 3.22f, 3.2f), new Color(0.44f, 0.58f, 0.34f), 7.6f, 0);
            building.Lamp(arcade, V(13.1f, 3.22f, 5.35f), new Color(0.38f, 0.47f, 0.28f), 8f, 0);
            building.Lamp(arcade, V(17.8f, 3.22f, 13.3f), new Color(0.45f, 0.67f, 0.47f), 8.2f, 0);
            building.Lamp(arcade, V(26.0f, 3.22f, 16.3f), new Color(0.80f, 0.51f, 0.27f), 8.6f, 0);
            building.Lamp(arcade, V(2.4f, 3.22f, 10.8f), new Color(0.40f, 0.54f, 0.32f), 7.6f, 0);
            building.Lamp(arcade, V(26.0f, 3.22f, 5.05f), new Color(0.58f, 0.71f, 0.51f), 7.8f, 0);

            props.Locker(arcade, V(1.05f, 0, 5.65f), 270);
            props.Locker(arcade, V(29.27f, 0, 18.40f), 90);
            props.Table(arcade, V(5.4f, 0, 8.9f), 10, true);
            props.Table(arcade, V(20.5f, 0, 17.0f), 0, true);
            props.Paper(arcade, V(0.16f, 1.55f, 7.9f), 270, true);
            props.Paper(arcade, V(0.16f, 1.62f, 8.56f), 270, true);
            props.Pickup(arcade, Evidence.Drawing, V(0.174f, 1.44f, 9.42f), 270);

            var glass = Art.Box("Broken glass bed", arcade, V(11.4f, 0.007f, 16.65f),
                V(2.95f, 0.014f, 1.12f), Art.Charcoal, true);
            glass.gameObject.AddComponent<FloorSurface>().Kind = Surface.Glass;
            for (int index = 0; index < 24; index++)
            {
                float x = 10.06f + (index * 147 % 281) * 0.01f;
                float z = 16.21f + (index * 89 % 89 + index * 7 % 97) * 0.009f;
                Transform chip = Art.Box("Safety glass chip", arcade, V(x, 0.021f, z),
                    V(0.042f + index % 4 * 0.011f, 0.012f, 0.027f), index % 5 == 0 ? Art.Cream : Art.Metal);
                chip.localRotation = Quaternion.Euler(0, index * 19, 0);
            }
        }

        private void AddArcadeMachines(Transform room)
        {
            for (int index = 0; index < 5; index++)
            {
                float z = 3.35f + index * 1.3f;
                props.ArcadeCabinet(room, V(11.7f, 0, z), 90, index % 2 == 0 ? "cabinet.orbit" : "cabinet.moon",
                    index % 2 == 0 ? Art.Green : Art.Ochre, 0);
                props.ArcadeCabinet(room, V(12.51f, 0, z), -90, index % 2 == 0 ? "cabinet.depth" : "cabinet.orbit",
                    index % 2 == 0 ? Art.Ochre : Art.Red, 0);
            }
            for (int index = 0; index < 5; index++)
                props.ArcadeCabinet(room, V(17.52f + index * 1.13f, 0, 0.79f), 180,
                    index % 2 == 0 ? "cabinet.moon" : "cabinet.depth", index % 2 == 0 ? Art.Red : Art.Green, 0);

            for (int index = 0; index < 3; index++)
            {
                float x = 14.76f + 5.55f * index;
                building.FixedBox("Roof column", room, V(x, 1.66f, 11.45f),
                    V(0.44f, 3.34f, 0.44f), Art.Ceiling);
                Art.Box("Column guard", room, V(x, 0.47f, 11.45f), V(0.64f, 0.94f, 0.64f), Art.Trim);
                Art.Box("Column tape", room, V(x, 0.83f, 11.45f), V(0.651f, 0.076f, 0.651f), Art.Brass);
            }

            props.Crate(room, V(20.4f, 0, 5.1f), 2, V(1.7f, 0.93f, 0.92f));
            props.Crate(room, V(21.52f, 0, 5.11f), -9, V(0.57f, 0.58f, 0.68f));
        }

        private void AddStage(Transform room)
        {
            Transform stage = BarnArt.Node("Show stage", room, V(6.5f, 0, 19.8f));
            building.Stage = stage;
            building.Floor(stage, V(0, 0.094f, 0.02f), V(9.8f, 0.188f, 3.8f), Art.Wood, Surface.Wood);
            Art.Box("Stage edge", stage, V(0, 0.114f, -1.895f), V(9.88f, 0.23f, 0.08f), Art.Trim);
            Art.Box("Footlight rim", stage, V(0, 0.229f, -1.85f), V(9.8f, 0.035f, 0.12f), Art.Brass);
            for (int index = 0; index < 31; index++)
            {
                float x = -4.68f + index * 0.313f;
                Art.Shape("Stage drape", stage, PrimitiveType.Cylinder, V(x, 1.62f, 1.79f),
                    V(0.35f, 1.41f - 0.02f * (index % 3), 0.23f), Art.Red);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 4.35f;
                Art.Box("Proscenium post", stage, V(x, 1.85f, -0.40f), V(0.19f, 2.92f, 0.20f), Art.Trim);
                for (int index = 0; index < 5; index++)
                    Art.Shape("Footlight", stage, PrimitiveType.Sphere, V(x - side * index * 0.76f, 0.28f, -1.80f),
                        V(0.073f, 0.054f, 0.075f), Art.Brass);
            }

            Art.Box("Proscenium", stage, V(0, 3.01f, -0.38f), V(8.9f, 0.39f, 0.21f), Art.Trim);
            building.Sign(stage, "sign.stage", V(0, 2.96f, -0.53f), 0, 3.95f, 0.31f);
            Art.Box("Printed mascot lithograph", stage, V(-2.25f, 1.45f, 1.58f),
                V(1.71f, 2.14f, 0.055f), Art.Poster);
            building.Speaker(stage, V(3.88f, 2.71f, 1.53f), 0, 0.51f);
            building.Lamp(stage, V(0.1f, 3.23f, -1.2f), new Color(0.99f, 0.61f, 0.29f), 8.5f, 0, false);
            building.Pools.Add(stage.TransformPoint(V(2.2f, 0.51f, -1.88f)), new Color(0.51f, 0.22f, 0.086f), 4.8f);
            props.Curtain(stage, V(-3.73f, 0.19f, 0.71f), 0);
            props.Crate(stage, V(0.05f, 0.19f, 0.78f), 0, V(0.69f, 0.63f, 0.58f));
            props.Pickup(stage, Evidence.Key, V(0.08f, 0.86f, 0.76f));
        }

        private void AddPrizeCounter(Transform room)
        {
            Transform prize = BarnArt.Node("Prize counter", room, V(26.3f, 0, 17.33f));
            props.Counter(prize, V(0, 0, -0.61f), 0, 3.8f);
            props.Shelf(prize, V(0, 0, 2.94f), 0, 4.77f);
            building.Sign(prize, "sign.prizes", V(0, 2.6f, 0), 0, 2.52f, 0.32f);
            props.Crate(prize, V(-1.10f, 0, 1.83f), -14, V(0.81f, 0.65f, 0.75f));
            props.Crate(prize, V(1.22f, 0, 1.88f), 11, V(0.9f, 0.76f, 0.72f));
            props.Pickup(prize, Evidence.Doll, V(0.72f, 0.89f, 2.76f), 0);
            for (int item = 0; item < 6; item++)
                Art.Shape("Vinyl prize", prize, PrimitiveType.Sphere,
                    V(-2.0f + item * 0.74f, 1.39f, 2.83f), V(0.23f, 0.25f, 0.22f),
                    item % 2 == 0 ? Art.Red : Art.Cream);
        }

        private void AddRepairCorner(Transform room)
        {
            Transform corner = BarnArt.Node("Token repair bench", room, V(26.26f, 0, 5.65f), -90);
            props.Shelf(corner, V(0, 0, 2.50f), 0, 3.0f);
            building.Sign(corner, "sign.service", V(0, 2.5f, 2.3f), 0, 2.4f, 0.30f);
            props.Pickup(corner, Evidence.Fuse, V(0.77f, 0.83f, 2.30f));
            props.Crate(corner, V(-0.88f, 0, 1.73f), 0, V(0.91f, 0.47f, 0.72f));

            Transform breaker = BarnArt.Node("Arcade breaker", room, V(29.73f, 1.47f, 7.71f), 90);
            Art.Box("Breaker housing", breaker, Vector3.zero, V(0.64f, 0.73f, 0.15f), Art.Metal, true);
            Art.Box("Lever slot", breaker, V(0.15f, -0.02f, -0.09f), V(0.15f, 0.32f, 0.033f), Art.Charcoal);
            Art.Box("Breaker handle", breaker, V(0.157f, 0.05f, -0.123f), V(0.12f, 0.074f, 0.08f), Art.Red);
            Art.Type(breaker, "sign.breaker", V(-0.063f, 0.245f, -0.095f), 0, 0.103f, BarnArt.Color(0xd0bd8b));
            var panel = breaker.gameObject.AddComponent<BreakerBox>();
            panel.Circuit = building.Power[0];
            panel.Location = "wing.arcade";
        }

        private void AddOffice()
        {
            Transform office = BarnArt.Node("Security office", building.Root, Vector3.zero);
            building.Floor(office, V(4, -0.145f, -3.5f), V(8, 0.29f, 7), Art.Carpet, Surface.Carpet);
            building.Ceiling(office, V(4, 3.5f, -3.5f), V(8.2f, 0.28f, 7));
            building.CrossWall(office, 0, -7, 0, Art.Green);
            building.CrossWall(office, 8, -7, 0, Art.Green);
            building.LongWall(office, -7, 0, 8, Art.Green);
            building.Lamp(office, V(4.4f, 3.23f, -3.6f), new Color(0.77f, 0.51f, 0.35f), 7.0f, 0);
            props.Locker(office, V(1.06f, 0, -2.6f), -90);

            Transform exit = BarnArt.Node("Car park door", office, V(4.4f, 0, -6.78f), 180);
            Art.Box("Exit door", exit, V(0, 1.21f, 0), V(1.79f, 2.36f, 0.16f), Art.Green, true);
            Art.Box("Exit push bar", exit, V(0, 1.07f, -0.112f), V(1.40f, 0.095f, 0.09f), Art.Brass);
            building.Sign(exit, "sign.exit", V(0, 2.61f, -0.11f), 0, 0.88f, 0.30f);
            exit.gameObject.AddComponent<ExitDoor>();

            Transform desk = BarnArt.Node("Watch desk", office, V(6.66f, 0, -3.6f), 90);
            building.FixedBox("Desk frame", desk, V(-0.59f, 0.59f, 0), V(0.70f, 1.18f, 0.71f), Art.Wood);
            building.FixedBox("Desk end", desk, V(0.81f, 0.59f, 0), V(0.17f, 1.18f, 0.71f), Art.Wood);
            Art.Box("Desk top", desk, V(0, 1.19f, 0), V(1.93f, 0.11f, 0.81f), Art.Wood, true);
            Transform drawerRoot = BarnArt.Node("Desk drawer", desk, V(-0.59f, 0.92f, -0.39f));
            Transform tray = BarnArt.Node("Sliding drawer", drawerRoot, Vector3.zero);
            Art.Box("Drawer front", tray, V(0, -0.069f, 0), V(0.698f, 0.182f, 0.063f), Art.Wood, true);
            Art.Box("Drawer pull", tray, V(0, -0.060f, -0.051f), V(0.24f, 0.061f, 0.088f), Art.Brass);
            Art.Box("Drawer floor", tray, V(0, -0.135f, 0.224f), V(0.65f, 0.042f, 0.45f), Art.Trim, true);
            var drawer = drawerRoot.gameObject.AddComponent<Drawer>();
            drawer.Tray = tray;
            drawer.ClosedPosition = Vector3.zero;
            drawer.Contents = props.Pickup(tray, Evidence.Tape, V(0, -0.067f, 0.225f));
            drawer.Contents.gameObject.SetActive(false);

            AddNoticeboard(office);
            building.Deck = VhsDeck.Place(building, desk, V(0.46f, 1.25f, 0.035f));
        }

        private void AddNoticeboard(Transform office)
        {
            Transform board = BarnArt.Node("Noticeboard", office, V(0.18f, 1.65f, -4.84f), -90);
            Art.Box("Cork board", board, Vector3.zero, V(2.20f, 1.16f, 0.075f), Art.Ochre);
            Art.Box("Header rail", board, V(0, 0.48f, -0.05f), V(2.21f, 0.16f, 0.045f), Art.Trim);
            Art.Type(board, "sign.staff", V(0, 0.488f, -0.079f), 0, 0.093f, BarnArt.Color(0xcbbd9c));
            props.Paper(board, V(-0.66f, 0.11f, -0.05f), 0, false, "memo.rules");
            props.Paper(board, V(-0.07f, -0.15f, -0.05f), 0, false, "memo.show");
            props.Paper(board, V(0.63f, -0.01f, -0.05f), 0, true);
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    }
}
