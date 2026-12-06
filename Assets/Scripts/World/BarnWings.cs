using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    public sealed class BarnWings
    {
        private const int PartyCircuit = 1;
        private const int MaintenanceCircuit = 2;
        private const int BallPitCircuit = 3;
        private readonly Building building;
        private readonly BarnProps props;
        private BarnArt Art => building.Art;

        public BarnWings(Building building)
        {
            this.building = building;
            props = new BarnProps(building);
        }

        public void Construct()
        {
            BallPit();
            PartyRooms();
            Maintenance();
        }

        private void BallPit()
        {
            Transform wing = BarnArt.Node("Ball pit wing", building.Root, Vector3.zero);
            FloorAndCeiling(wing, -36, 0, 0, 22, Art.Carpet, Surface.Carpet);
            building.CrossWall(wing, -36, 0, 22, Art.Red);
            building.LongWall(wing, 0, -36, 0, Art.Red);
            building.LongWall(wing, 22, -36, 0, Art.Red);
            building.LongWall(wing, 12.8f, -6, 0, Art.Red);
            building.LongWall(wing, 15.8f, -6, 0, Art.Red);

            building.Floor(wing, V(-20, 0.025f, 9), V(12, 0.05f, 8), Art.Red, Surface.Carpet);
            PitEdge(wing, V(-20, 0, 5), V(12.3f, 0, 0.30f), Vector3.back);
            PitEdge(wing, V(-20, 0, 13), V(12.3f, 0, 0.30f), Vector3.forward);
            PitEdge(wing, V(-26, 0, 9), V(0.30f, 0, 7.7f), Vector3.left);
            PitEdge(wing, V(-14, 0, 9), V(0.30f, 0, 7.7f), Vector3.right);

            var random = new System.Random(1986);
            Material[] colors = { Art.Red, Art.Brass, Art.Green };
            for (int index = 0; index < 78; index++)
            {
                float x = -25.2f + (float)random.NextDouble() * 10.4f;
                float z = 5.75f + (float)random.NextDouble() * 6.5f;
                float size = 0.11f + (float)random.NextDouble() * 0.07f;
                Art.Shape("Scattered play ball", wing, PrimitiveType.Sphere, V(x, 0.05f + size / 2, z),
                    Vector3.one * size, colors[index % colors.Length]);
            }

            BallPitNib(wing, 2, 5);
            BallPitNib(wing, 17, 20);
            props.CrateHide(wing, V(-30.1f, 0, 14.5f), -90);
            props.Curtain(wing, V(-33.15f, 0, 18.60f), -90);
            props.Pickup(wing, Evidence.Drawing, V(-33.81f, 1.48f, 4.53f), -90);
            building.Sign(wing, "sign.ballpit", V(-13.98f, 2.56f, 9), -90, 2.9f, 0.30f);
            building.Breaker(wing, V(-4.0f, 1.45f, 15.63f), 0, BallPitCircuit, "wing.ballpit");
            building.Speaker(wing, V(-33.72f, 2.63f, 19.1f), BallPitCircuit, 0.16f);

            var amber = new Color(0.67f, 0.47f, 0.28f);
            var green = new Color(0.35f, 0.52f, 0.40f);
            building.Lamp(wing, V(-4, 3.22f, 14.35f), green, 7.3f, BallPitCircuit);
            building.Lamp(wing, V(-10.1f, 3.22f, 7.2f), amber, 8.7f, BallPitCircuit);
            building.Lamp(wing, V(-20.5f, 3.22f, 9.1f), amber, 9.1f, BallPitCircuit);
            building.Lamp(wing, V(-31.0f, 3.22f, 9.4f), green, 9.3f, BallPitCircuit);
            building.Lamp(wing, V(-27.2f, 3.22f, 18.1f), green, 8.0f, BallPitCircuit);
        }

        private void BallPitNib(Transform wing, float south, float north)
        {
            building.CrossWall(wing, -34, south, north, Art.Red);
            building.LongWall(wing, south, -34, -31.4f, Art.Red);
            building.LongWall(wing, north, -34, -31.4f, Art.Red);
        }

        private void PitEdge(Transform wing, Vector3 center, Vector3 size, Vector3 outside)
        {
            size.y = 0.35f;
            building.FixedBox("Padded ball pit rim", wing, center + Vector3.up * 0.175f, size, Art.Red);
            var ledgeSize = size + V(Mathf.Abs(outside.x), 0, Mathf.Abs(outside.z)) * 0.15f;
            ledgeSize.y = 0.12f;
            building.FixedBox("Outer step", wing, center + outside * 0.34f + Vector3.up * 0.06f, ledgeSize, Art.Wood);
            ledgeSize.y = 0.14f;
            building.FixedBox("Inner step", wing, center - outside * 0.34f + Vector3.up * 0.07f, ledgeSize, Art.Wood);
        }

        private void PartyRooms()
        {
            Transform wing = BarnArt.Node("Party wing", building.Root, Vector3.zero);
            FloorAndCeiling(wing, 30, 62, 0, 22, Art.Carpet, Surface.Carpet);
            building.LongWall(wing, 0, 30, 62, Art.Ochre);
            building.CrossWall(wing, 62, 0, 22, Art.Ochre);
            building.LongWall(wing, 22, 30, 55.5f, Art.Green);
            building.LongWall(wing, 22, 58.5f, 62, Art.Green);
            building.Door(wing, V(57, 0, 22), 0, 3, true);

            foreach (float wall in new[] { 8.5f, 11.3f })
            {
                building.LongWall(wing, wall, 30, 33.8f, Art.Ochre);
                building.LongWall(wing, wall, 36.1f, 38, Art.Ochre);
            }
            foreach (float wall in new[] { 38f, 49f, 51f })
            {
                building.CrossWall(wing, wall, 0, 9, Art.Red);
                building.CrossWall(wing, wall, 13, 22, Art.Ochre);
            }
            foreach (float wall in new[] { 9f, 13f })
            {
                PartyDoor(wing, wall, 38, 49, 43.5f);
                PartyDoor(wing, wall, 51, 62, 56.5f);
            }

            props.Table(wing, V(43.5f, 0, 5.80f), 11, true);
            props.Table(wing, V(42.0f, 0, 2.32f), -6, false);
            props.Crate(wing, V(46.1f, 0, 2.60f), 4, V(0.96f, 0.91f, 0.72f));
            props.Pickup(wing, Evidence.Doll, V(46.1f, 1.05f, 2.60f));
            props.CrateHide(wing, V(59.0f, 0, 6.23f), 90);
            props.Table(wing, V(54.2f, 0, 2.8f), 11, false);
            props.Curtain(wing, V(45.0f, 0, 20.62f), 0);
            props.Table(wing, V(44.5f, 0, 17.2f), 8, false);
            props.Paper(wing, V(42.9f, 1.55f, 21.82f), 0, true);
            props.Crate(wing, V(34.45f, 0, 3.02f), -8, V(1.6f, 0.93f, 0.76f));
            props.Shelf(wing, V(34.3f, 0, 18.92f), 0, 2.9f);
            props.Shelf(wing, V(50.0f, 0, 1.85f), 180, 1.48f);
            props.Shelf(wing, V(50.0f, 0, 20.97f), 0, 1.48f);

            SurfacePatch(wing, V(56.5f, 0, 17.5f), V(10.92f, 0.02f, 8.95f), Art.Tile, Surface.Tile);
            props.Counter(wing, V(60.98f, 0, 18.1f), 90, 4.4f);
            props.Shelf(wing, V(51.65f, 0, 18.7f), -90, 3.7f);
            building.FixedBox("Catering refrigerator", wing, V(60.92f, 1.04f, 14.20f), V(1.02f, 2.08f, 1.18f), Art.Metal);
            SurfacePatch(wing, V(58.4f, 0, 17.6f), V(1.7f, 0.022f, 0.82f), Art.Charcoal, Surface.Glass);
            building.Sign(wing, "sign.kitchen", V(56.5f, 2.75f, 13.16f), 0, 2.3f, 0.28f);
            building.Breaker(wing, V(37.72f, 1.45f, 11.54f), 180, PartyCircuit, "wing.party");
            building.Speaker(wing, V(45.25f, 2.61f, 12.92f), PartyCircuit, 0.18f);

            var warm = new Color(0.77f, 0.47f, 0.29f);
            var cool = new Color(0.39f, 0.59f, 0.40f);
            building.Lamp(wing, V(35.2f, 3.22f, 9.98f), warm, 9.1f, PartyCircuit);
            building.Lamp(wing, V(43.6f, 3.22f, 4.55f), warm, 8.2f, PartyCircuit);
            building.Lamp(wing, V(55.4f, 3.22f, 5.7f), warm, 8.8f, PartyCircuit);
            building.Lamp(wing, V(43.0f, 3.22f, 17.5f), cool, 8.1f, PartyCircuit);
            building.Lamp(wing, V(56.4f, 3.22f, 17.4f), cool, 9.8f, PartyCircuit);
        }

        private void PartyDoor(Transform wing, float wall, float left, float right, float opening)
        {
            building.LongWall(wing, wall, left, opening - 1.2f, Art.Ochre);
            building.LongWall(wing, wall, opening + 1.2f, right, Art.Ochre);
            building.Door(wing, V(opening, 0, wall), 0, 2.4f, true);
        }

        private void Maintenance()
        {
            Transform wing = BarnArt.Node("Maintenance wing", building.Root, Vector3.zero);
            FloorAndCeiling(wing, 0, 30, 22, 56, Art.Tile, Surface.Tile);
            FloorAndCeiling(wing, 30, 62, 22, 30, Art.Metal, Surface.Steel);
            building.CrossWall(wing, 0, 22, 56, Art.Green);
            building.CrossWall(wing, 30, 30, 56, Art.Green);
            building.CrossWall(wing, 62, 22, 30, Art.Green);
            building.LongWall(wing, 56, 0, 30, Art.Green);
            building.LongWall(wing, 30, 30, 62, Art.Green);

            building.CrossWall(wing, 19.5f, 22, 26, Art.Green);
            building.CrossWall(wing, 24.1f, 22, 26, Art.Green);
            building.LongWall(wing, 26, 6, 19.5f, Art.Green);
            building.LongWall(wing, 26, 24.1f, 25.87f, Art.Green);
            building.LongWall(wing, 29, 6, 14, Art.Green);
            building.LongWall(wing, 29, 17, 25.87f, Art.Green);
            SurfacePatch(wing, V(15, 0, 27.5f), V(18, 0.018f, 2.9f), Art.Metal, Surface.Steel);
            SurfacePatch(wing, V(15.5f, 0, 39.5f), V(2.87f, 0.02f, 21), Art.Metal, Surface.Steel);

            building.CrossWall(wing, 14, 29, 32.25f, Art.Green);
            building.CrossWall(wing, 14, 34.85f, 41.35f, Art.Green);
            building.CrossWall(wing, 14, 43.95f, 46, Art.Green);
            building.CrossWall(wing, 17, 29, 32.25f, Art.Green);
            building.CrossWall(wing, 17, 34.85f, 46, Art.Green);
            SideRoom(wing, 30, 37, 32.25f, true);
            SideRoom(wing, 39, 46, 41.35f, true);
            SideRoom(wing, 30, 37, 32.25f, false);

            building.LongWall(wing, 46, 9, 14, Art.Green);
            building.LongWall(wing, 46, 17, 21, Art.Green);
            building.CrossWall(wing, 9, 46, 56, Art.Green);
            building.CrossWall(wing, 21, 46, 48.65f, Art.Green);
            building.CrossWall(wing, 21, 51.35f, 56, Art.Green);
            building.Sign(wing, "sign.boiler", V(15.5f, 2.7f, 45.97f), 0, 2.55f, 0.30f);
            Boiler(wing);
            Crawl(wing);

            props.Locker(wing, V(5.05f, 0, 35.92f), -90);
            props.CrateHide(wing, V(24.02f, 0, 36.12f), 0);
            props.Shelf(wing, V(8.05f, 0, 45.17f), 0, 3.2f);
            props.Shelf(wing, V(21.65f, 0, 36.41f), 0, 2.25f);
            props.Crate(wing, V(5.06f, 0, 40.9f), 8, V(0.92f, 0.82f, 0.80f));
            props.Crate(wing, V(38.2f, 0, 29.2f), 2, V(1.7f, 1.02f, 0.85f));
            props.Shelf(wing, V(52.9f, 0, 29.46f), 0, 3.26f);
            building.Breaker(wing, V(19.69f, 1.45f, 24.9f), -90, MaintenanceCircuit, "wing.maintenance");
            building.Speaker(wing, V(35.85f, 2.63f, 29.6f), MaintenanceCircuit, 0.10f);

            var green = new Color(0.39f, 0.63f, 0.47f);
            var amber = new Color(0.72f, 0.43f, 0.22f);
            building.Lamp(wing, V(22.05f, 3.22f, 24.32f), green, 8.0f, MaintenanceCircuit);
            building.Lamp(wing, V(8.0f, 3.22f, 33.85f), green, 8.6f, MaintenanceCircuit);
            building.Lamp(wing, V(22.65f, 3.22f, 33.10f), amber, 9.0f, MaintenanceCircuit);
            building.Lamp(wing, V(15.5f, 3.22f, 42.46f), green, 8.4f, MaintenanceCircuit);
            building.Lamp(wing, V(15.55f, 3.22f, 52.4f), amber, 10.1f, MaintenanceCircuit);
            building.Lamp(wing, V(47.0f, 3.22f, 26.45f), green, 12.5f, MaintenanceCircuit);
        }

        private void SideRoom(Transform wing, float south, float north, float doorFrom, bool west)
        {
            float roomLeft = west ? 4 : 19;
            float roomRight = west ? 12 : 25.87f;
            building.LongWall(wing, south, roomLeft, roomRight, Art.Green);
            building.LongWall(wing, north, roomLeft, roomRight, Art.Green);
            float outer = west ? roomLeft : roomRight;
            float inner = west ? roomRight : roomLeft;
            building.CrossWall(wing, outer, south, north, Art.Green);
            building.CrossWall(wing, inner, south, doorFrom, Art.Green);
            building.CrossWall(wing, inner, doorFrom + 2.6f, north, Art.Green);

            float sleeveLeft = west ? 12 : 17;
            float sleeveRight = west ? 14 : 19;
            building.LongWall(wing, doorFrom, sleeveLeft, sleeveRight, Art.Green);
            building.LongWall(wing, doorFrom + 2.6f, sleeveLeft, sleeveRight, Art.Green);
        }

        private void Boiler(Transform wing)
        {
            for (int index = 0; index < 2; index++)
            {
                float z = 52.2f + index * 2.22f;
                Transform tank = Art.Shape("Boiler tank", wing, PrimitiveType.Cylinder, V(18.52f, 1.20f, z),
                    V(1.44f, 1.20f, 1.44f), Art.Metal, true);
                building.AddToNavigation(tank);
                Art.Shape("Boiler top pipe", wing, PrimitiveType.Cylinder, V(18.52f, 2.68f, z),
                    V(0.26f, 0.35f, 0.26f), Art.Trim);
                Art.Box("Boiler access plate", wing, V(17.80f, 1.14f, z), V(0.23f, 0.50f, 0.61f), Art.Brass);
            }
            props.Crate(wing, V(11.1f, 0, 52.95f), 0, V(0.94f, 0.81f, 0.84f));
            props.Pickup(wing, Evidence.Fuse, V(11.10f, 0.96f, 52.95f));
            SurfacePatch(wing, V(14.7f, 0, 50.2f), V(2, 0.02f, 1.86f), Art.Metal, Surface.Steel);
        }

        private void Crawl(Transform wing)
        {
            int blocked = NavMesh.GetAreaFromName("Not Walkable");
            building.FixedBox("Low crawl ceiling", wing, V(26.6f, 1.22f, 24.08f), V(1.2f, 0.14f, 4.16f), Art.Trim, blocked);
            building.FixedBox("Low crawl ceiling", wing, V(26.6f, 1.22f, 37.42f), V(1.2f, 0.14f, 17.16f), Art.Trim, blocked);
            building.FixedBox("Crawl west liner", wing, V(25.938f, 0.575f, 34), V(0.124f, 1.15f, 24), Art.Metal, blocked);
            building.FixedBox("Crawl east liner", wing, V(27.262f, 0.575f, 34), V(0.124f, 1.15f, 24), Art.Metal, blocked);
            SurfacePatch(wing, V(26.6f, -0.013f, 34), V(1.18f, 0.014f, 24), Art.Metal, Surface.Steel);
            props.VentGrate(wing, V(26.6f, 0, 22.17f), 0);
            props.VentGrate(wing, V(26.6f, 0, 45.83f), 180);
            building.Sign(wing, "sign.crawl", V(26.60f, 1.39f, 21.84f), 0, 1.13f, 0.18f);

            // Walkable steel above the crawl closes the loading passage's short route.
            building.Floor(wing, V(26.6f, 1.22f, 27.5f), V(1.2f, 0.14f, 2.68f), Art.Metal, Surface.Steel);
            CrossoverRamp(wing, 23, 26);
            CrossoverRamp(wing, 30.2f, 27.2f);
        }

        private void CrossoverRamp(Transform wing, float foot, float upper)
        {
            const float height = 1.29f;
            float run = upper - foot;
            float length = Mathf.Sqrt(run * run + height * height);
            Transform ramp = BarnArt.Node("Crossover ramp", wing, V((foot + upper) / 2, height / 2, 27.5f));
            ramp.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(height, Mathf.Abs(run)) * Mathf.Rad2Deg * Mathf.Sign(run));
            building.Floor(ramp, V(0, -0.07f, 0), V(length, 0.14f, 2.68f), Art.Metal, Surface.Steel);
        }

        private void FloorAndCeiling(Transform wing, float left, float right, float south, float north,
            Material material, Surface surface)
        {
            var center = V((left + right) / 2, -0.145f, (south + north) / 2);
            var size = V(right - left, 0.29f, north - south);
            building.Floor(wing, center, size, material, surface);
            building.Ceiling(wing, V(center.x, 3.50f, center.z), V(size.x + 0.24f, 0.28f, size.z + 0.24f));
        }

        private void SurfacePatch(Transform wing, Vector3 position, Vector3 size, Material material, Surface surface)
        {
            Transform patch = Art.Box("Floor patch", wing, position + Vector3.up * size.y / 2, size, material, true);
            patch.gameObject.AddComponent<FloorSurface>().Kind = surface;
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    }
}
