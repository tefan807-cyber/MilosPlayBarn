using System;
using System.Collections.Generic;
using BarnArcade.Environment;
using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    internal sealed class BarnArcadeLevel
    {
        [Serializable] private class Layout
        {
            public BoxDef[] boxes;
            public DoorDef[] doors;
            public LightDef[] lights;
            public MarkerDef[] markers;
        }

        [Serializable] private class BoxDef
        {
            public string name, group, material;
            public float[] position, size, rotation;
            public bool collider, visible;
        }

        [Serializable] private class DoorDef
        {
            public string name;
            public float[] position;
            public float yaw, width, height;
            public int slide;
            public bool startsOpen;
        }

        [Serializable] private class LightDef { public float[] position, color; public float range, intensity; }
        [Serializable] private class MarkerDef { public string name; public float[] position; public float yaw; }
        [Serializable] private class Palette { public MaterialDef[] materials; }
        [Serializable] private class MaterialDef { public string name; public int[] rgb; }

        private readonly Building world;
        private readonly Dictionary<string, MarkerDef> markers = new Dictionary<string, MarkerDef>();
        private BarnArt Art => world.Art;
        private Transform Root { get; }
        private bool IsAnnex => Root != world.Root;
        public Vector3 Spawn => Root.TransformPoint(Position("PlayerSpawn"));
        public float SpawnYaw => Root.eulerAngles.y + markers["PlayerSpawn"].yaw;
        public Vector3 Loft => Root.TransformPoint(Position("LoftWaypoint"));

        public BarnArcadeLevel(Building world, Transform root = null, PowerCircuit power = null)
        {
            this.world = world;
            Root = root ?? world.Root;
            Layout layout = Read<Layout>("layout");
            var materials = LoadMaterials(Art);
            foreach (MarkerDef marker in layout.markers)
                markers.Add(marker.name, marker);
            var groups = new Dictionary<string, Transform>();
            foreach (BoxDef box in layout.boxes)
            {
                if (!groups.TryGetValue(box.group, out Transform group))
                    groups.Add(box.group, group = BarnArt.Node(box.group, Root, Vector3.zero));
                if (box.material.StartsWith("sign_", StringComparison.Ordinal))
                {
                    // Render one face per authored board. Exit checkpoints supply the exit lettering.
                    if (box.material != "sign_exit")
                        InstallSign(box, group);
                    continue;
                }

                Material surface = materials[box.material];
                if (box.group == "Walls" && box.material == "wood")
                    surface = Art.ArcadeAtmosphere("Concrete", 0.72f);
                if (box.name == "Barn slab" || box.name == "Arcade carpet")
                    surface = Art.ArcadeAtmosphere("Checker", 0.27f);
                if (IsAnnex && box.group == "Fixtures" && box.material == "light")
                    surface = Art.Trim;
                Transform shape = Art.Box(box.name, group, V(box.position), V(box.size), surface, box.collider);
                shape.localRotation = Quaternion.Euler(V(box.rotation));
                shape.GetComponent<MeshRenderer>().enabled = box.visible;
                if (box.visible && box.material == "screen")
                    power?.Register(shape.gameObject);
                if (box.collider)
                {
                    world.AddToNavigation(shape);
                    if (box.group == "Floors" || box.name == "Stair walk collider")
                        shape.gameObject.AddComponent<FloorSurface>().Kind =
                            box.name.EndsWith("apron", StringComparison.Ordinal) || box.name == "Front porch"
                                ? Surface.Dirt : box.material == "wood" || box.material == "timber" ? Surface.Wood :
                                box.material == "steel" ? Surface.Steel : Surface.Tile;
                }
            }

            AudioClip slide = BarnAudio.OptionalClip("BarnArcade/door_slide");
            foreach (DoorDef door in layout.doors)
                CreateDoor(door, materials, slide);
            foreach (LightDef light in layout.lights)
            {
                var color = new Color(light.color[0], light.color[1], light.color[2]);
                if (!IsAnnex)
                    world.Pools.Add(V(light.position), color * Mathf.Clamp(light.intensity, 0.5f, 1.8f), light.range);
            }

            // Keep exits on the playable apron and the two balcony stairs clear.
            AddObjectives();
        }

        internal static void BuildReelView(BarnArt art, Transform parent)
        {
            var materials = LoadMaterials(art);
            foreach (BoxDef box in Read<Layout>("layout").boxes)
            {
                if (box.visible && materials.TryGetValue(box.material, out Material material))
                    art.Box(box.name, parent, V(box.position), V(box.size), material)
                        .localRotation = Quaternion.Euler(V(box.rotation));
            }
        }

        private static Dictionary<string, Material> LoadMaterials(BarnArt art)
        {
            Palette palette = Read<Palette>("palette");
            var materials = new Dictionary<string, Material>();
            foreach (MaterialDef surface in palette.materials)
            {
                if (surface.name.StartsWith("sign_", StringComparison.Ordinal))
                    continue;
                var tint = new Color32((byte)surface.rgb[0], (byte)surface.rgb[1], (byte)surface.rgb[2], 255);
                materials[surface.name] = surface.name switch
                {
                    "steel" or "roof" => art.ArcadeAtmosphere("Rust", 0.68f, 0.42f, 0.045f),
                    "carpet" or "hay" => art.ArcadeAtmosphere("Fabric", 1.4f),
                    _ => art.BarnArcadeSurface(surface.name, tint)
                };
            }

            return materials;
        }

        private Vector3 Position(string marker) => V(markers[marker].position);
        private static Vector3 V(float[] value) => new Vector3(value[0], value[1], value[2]);

        private static T Read<T>(string name) =>
            JsonUtility.FromJson<T>(Resources.Load<TextAsset>("BarnArcade/" + name).text);

        private void CreateDoor(DoorDef d, Dictionary<string, Material> materials, AudioClip slide)
        {
            Vector3 at = V(d.position);
            if (IsAnnex && (at.z < -29 || at.z > 29))
                return; // Linked lobby and exit have dedicated gates.
            Transform root = BarnArt.Node(d.name, Root, at, d.yaw);
            // Interior links start open so routes can traverse all three ground-floor aisles.
            bool exterior = Mathf.Abs(at.x) > 39 || Mathf.Abs(at.z) > 29;
            float width = d.width + 0.18f;
            var door = root.gameObject.AddComponent<BarnManualDoor>();
            door.startsOpen = !exterior || d.startsOpen;
            door.closedLocalPosition = Vector3.up * (d.height * 0.5f + 0.025f);
            door.openLocalPosition = door.closedLocalPosition + Vector3.right * d.slide * (d.width + 0.28f);
            Transform panel = Art.Box("Sliding panel", root, door.closedLocalPosition,
                new Vector3(width, d.height, 0.18f), materials["red"], true);
            door.panel = panel;
            door.panelCollider = panel.GetComponent<BoxCollider>();
            var body = panel.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var obstacle = panel.gameObject.AddComponent<NavMeshObstacle>();
            // The panel transform is scaled, so obstacle dimensions are in unit-cube space.
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(1, 1, 1.7f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            door.obstacle = obstacle;

            foreach (int side in new[] { -1, 1 })
                Art.Box("Manual door handle", root,
                    new Vector3(-d.slide * (d.width * 0.5f + 0.11f), 1.25f, side * 0.56f),
                    new Vector3(0.22f, 0.38f, 0.16f), materials["yellow"], true);
            Art.Box("Overhead rail", root, new Vector3(d.slide * (d.width + 0.28f) * 0.5f, d.height + 0.14f, 0),
                new Vector3(width + d.width + 0.62f, 0.14f, 0.18f), materials["steel"]);

            var source = root.gameObject.AddComponent<AudioSource>();
            source.clip = slide;
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 1;
            source.maxDistance = 18;
            source.volume = world.Game.Save.settings.effects * world.Game.Save.settings.master * 0.65f;
            door.slideAudio = source;
            door.SetImmediate(door.startsOpen);
            var interactable = root.gameObject.AddComponent<BarnArcadeDoor>();
            interactable.Install(world.Game);
            world.SlideDoors.Add(interactable);
        }

        private void AddObjectives()
        {
            var props = new BarnProps(world);
            if (IsAnnex)
            {
                props.CrateHide(Root, new Vector3(-25, 0, 26), 0);
                props.Curtain(Root, new Vector3(33, 0, -27), 0);
                LimitAprons();
                return;
            }
            props.Pickup(Root, Evidence.Tape, new Vector3(36, 1.08f, -3));
            props.Pickup(Root, Evidence.Fuse, new Vector3(-10, 1.10f, 22));
            props.Pickup(Root, Evidence.Key, Loft + Vector3.up * 0.38f);
            props.Pickup(Root, Evidence.Drawing, new Vector3(0, 1.19f, -18));
            props.Pickup(Root, Evidence.Doll, new Vector3(-33, 0.24f, -10.5f));
            world.Deck = VhsDeck.Place(world, Root, new Vector3(36, 1.05f, 2));
            world.Breaker(Root, Position("ElectricalRoom") + Vector3.up * 1.30f, 0, 0, "arcade.breaker");
            props.CrateHide(Root, new Vector3(-25, 0, 26), 180);
            props.Curtain(Root, new Vector3(33, 0, -27), 0);
            InstallExit(Position("EscapeFront"), 0);
            InstallExit(Position("EscapeRear"), 180);
            LimitAprons();
        }

        private void LimitAprons()
        {
            if (!IsAnnex)
                Apron(0, -33, 16, 6, 0, -1);
            Apron(27, 33, 12, 6, 0, 1);
            Apron(-43, -12, 6, 10, -1, 0);
            Apron(43, 0, 6, 8, 1, 0);
        }

        private void Apron(float x, float z, float width, float depth, int outwardX, int outwardZ)
        {
            void Boundary(float bx, float bz, float sx, float sz)
            {
                var edge = BarnArt.Node("Apron boundary", Root, new Vector3(bx, 1.5f, bz));
                edge.gameObject.AddComponent<BoxCollider>().size = new Vector3(sx, 3, sz);
            }

            if (outwardX == 0)
            {
                Boundary(x, z + outwardZ * depth / 2, width, 0.16f);
                Boundary(x - width / 2, z, 0.16f, depth);
                Boundary(x + width / 2, z, 0.16f, depth);
            }
            else
            {
                Boundary(x + outwardX * width / 2, z, 0.16f, depth);
                Boundary(x, z - depth / 2, width, 0.16f);
                Boundary(x, z + depth / 2, width, 0.16f);
            }
        }

        private void InstallSign(BoxDef box, Transform parent)
        {
            Vector3 position = V(box.position);
            float yaw = box.rotation[1] + 180;
            if (box.material == "sign_barn_arcade")
            {
                // The main title greets players from the lobby side of the entrance lintel.
                position.z -= 0.32f;
            }
            world.Sign(parent, "arcade.label." + box.material.Substring(5), position, yaw, box.size[0], box.size[1]);
        }

        private void InstallExit(Vector3 point, float yaw)
        {
            Transform exit = BarnArt.Node("Exit checkpoint", Root, point, yaw);
            Art.Box("Exit marker", exit, new Vector3(1.1f, 1.15f, 0),
                new Vector3(0.55f, 0.68f, 0.14f), Art.Brass, true);
            world.Sign(exit, "sign.exit", new Vector3(0, 3.50f, 2.17f), 180, 2.3f, 0.36f);
            exit.gameObject.AddComponent<ExitDoor>();
        }

        public MascotPatrol[] Patrols() => new[]
        {
            Route(Mascot.Barnaby, new Vector3(0, 0, 19), new Vector3(0, 0, 10), new Vector3(0, 0, -5),
                new Vector3(0, 0, -15)),
            Route(Mascot.Pip, new Vector3(-29, 0, -12), new Vector3(-25, 0, -12),
                new Vector3(-21, 0, -12), new Vector3(-10, 0, -12)),
            Route(Mascot.Hollow, new Vector3(-27, 0, 15), new Vector3(-25, 0, 3),
                new Vector3(-20, 0, 3), new Vector3(-10, 0, 8)),
            Route(Mascot.Milo, new Vector3(30, 0, -12), new Vector3(25, 0, -12), new Vector3(21, 0, -12),
                new Vector3(10, 0, -12))
        };

        private MascotPatrol Route(Mascot mascot, params Vector3[] points)
        {
            var stops = new Vector3[points.Length + 1];
            stops[0] = FloorAt(Root.TransformPoint(Position(mascot + "Spawn")));
            for (int i = 0; i < points.Length; i++)
                stops[i + 1] = FloorAt(Root.TransformPoint(points[i]));
            return new MascotPatrol(mascot, stops);
        }

        private static Vector3 FloorAt(Vector3 point)
        {
            if (NavMesh.SamplePosition(point, out NavMeshHit floor, 2.2f, NavMesh.AllAreas))
                return floor.position;
            throw new InvalidOperationException("No Barn Arcade walkable floor near " + point);
        }
    }
}
