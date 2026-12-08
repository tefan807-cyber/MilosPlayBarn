using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace PlayBarn
{
    public sealed class Building : IDisposable
    {
        public Transform Root { get; }
        public BarnArt Art { get; }
        public BarnGame Game { get; }
        public List<HideSpot> Hides { get; } = new List<HideSpot>();
        internal List<BarnArcadeDoor> SlideDoors { get; } = new List<BarnArcadeDoor>();
        public List<WingDoor> Doors { get; } = new List<WingDoor>();
        public List<EvidencePickup> Evidence { get; } = new List<EvidencePickup>();
        public BakedPools Pools { get; } = new BakedPools();
        public PowerCircuit[] Power { get; }
        public Transform Stage { get; set; }
        internal BreakerBox ArcadeAccess { get; private set; }
        internal ArcadeAnnex Annex { get; set; }
        internal WingDoor SecurityDoor { get; set; }
        internal HideSpot LoftLocker { get; set; }
        internal OfficePhone Phone { get; set; }
        internal bool LinkArcade { get; }
        public VhsDeck Deck { get; set; }

        internal WingDoor NearestWingDoor(Vector3 location)
        {
            WingDoor nearest = null;
            float distance = float.PositiveInfinity;
            foreach (WingDoor door in Doors)
            {
                if (door == null)
                    continue;
                float candidate = (door.transform.position - location).sqrMagnitude;
                if (candidate >= distance)
                    continue;
                nearest = door;
                distance = candidate;
            }
            return nearest;
        }

        private readonly List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        private readonly SceneryBatch scenery = new SceneryBatch();
        private NavMeshData data;
        private NavMeshDataInstance nav;

        public Building(BarnGame game, BarnArt art, bool linkArcade = false)
        {
            Game = game;
            Art = art;
            LinkArcade = linkArcade;
            Root = BarnArt.Node("Milo's Play Barn", game.transform, Vector3.zero);
            Power = new PowerCircuit[4];
            for (int index = 0; index < Power.Length; index++)
                Power[index] = new PowerCircuit(game.Audio, game.Save.settings, Pools, index);
        }

        public Transform FixedBox(string name, Transform parent, Vector3 center, Vector3 size, Material material, int area = 0)
        {
            Transform shape = Art.Box(name, parent, center, size, material, true);
            AddToNavigation(shape, area);
            return shape;
        }

        public void AddToNavigation(Transform shape, int area = 0)
        {
            var source = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = shape.lossyScale,
                transform = Matrix4x4.TRS(shape.position, shape.rotation, Vector3.one),
                area = area
            };
            sources.Add(source);
        }

        public void Floor(Transform parent, Vector3 center, Vector3 size, Material material, Surface surface)
        {
            Transform floor = FixedBox("Walkable floor", parent, center, size, material);
            floor.gameObject.AddComponent<FloorSurface>().Kind = surface;
        }

        public void Wall(Transform parent, Vector3 center, float length, float yaw, Material accent, Material plaster = null)
        {
            Transform wall = BarnArt.Node("Wall panels", parent, center, yaw);
            FixedBox("Plaster", wall, new Vector3(0, 1.68f, 0), new Vector3(length, 3.36f, 0.24f), plaster != null ? plaster : Art.Wall);
            Art.Box("Wainscot", wall, new Vector3(0, 0.51f, 0), new Vector3(length, 0.98f, 0.27f), accent);
            Art.Box("Rubber skirting", wall, new Vector3(0, 0.075f, 0), new Vector3(length, 0.15f, 0.31f), Art.Trim);
            Art.Box("Chair rail", wall, new Vector3(0, 1.035f, 0), new Vector3(length, 0.065f, 0.31f), Art.Wood);
            int count = Mathf.FloorToInt(length / 2.8f);
            for (int index = 1; index <= count; index++)
            {
                float x = -length / 2 + length * index / (count + 1);
                Art.Box("Panel seam", wall, new Vector3(x, 0.52f, 0), new Vector3(0.023f, 0.96f, 0.29f), Art.Trim);
            }
        }

        public void CrossWall(Transform parent, float x, float from, float to, Material trim, Material plaster = null) =>
            Wall(parent, new Vector3(x, 0, (from + to) / 2), to - from, 90, trim, plaster);

        public void LongWall(Transform parent, float z, float from, float to, Material trim) =>
            Wall(parent, new Vector3((from + to) / 2, 0, z), to - from, 0, trim);

        public void Ceiling(Transform parent, Vector3 center, Vector3 size)
        {
            Art.Box("Acoustic ceiling", parent, center, size, Art.Ceiling, true);
            for (float x = -size.x / 2 + 2; x < size.x / 2; x += 3.6f)
                Art.Box("Ceiling rail", parent, center + new Vector3(x, -0.17f, 0),
                    new Vector3(0.06f, 0.06f, size.z), Art.Trim);
        }

        private readonly HashSet<Transform> litCorridors = new HashSet<Transform>();

        public void Lamp(Transform parent, Vector3 position, Color color, float radius, int wing, bool tube = true)
        {
            Transform basePlate = BarnArt.Node("Practical fixture", parent, position);
            Art.Box("Fixture housing", basePlate, Vector3.zero, new Vector3(1.14f, 0.10f, 0.27f), Art.Trim);
            Material lens = tube ? Art.Cream : Art.Brass;
            Transform bulb = Art.Box("Powered diffuser", basePlate, new Vector3(0, -0.067f, 0),
                new Vector3(0.97f, 0.035f, 0.182f), lens);
            if (!litCorridors.Add(parent))
                return;
            bulb.GetComponent<MeshRenderer>().sharedMaterial = Art.Brass;
            Power[wing].Register(bulb.gameObject);
            var lamp = bulb.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.useColorTemperature = true;
            lamp.colorTemperature = 2700f;
            lamp.range = radius;
            lamp.intensity = 3f;
        }

        public void Sign(Transform parent, string key, Vector3 at, float yaw, float width, float height)
        {
            Transform node = BarnArt.Node(key, parent, at, yaw);
            Art.Box("Sign housing", node, Vector3.zero, new Vector3(width, height, 0.055f), Art.Trim);
            Art.Type(node, key, Vector3.back * 0.037f, 0, height * 0.64f, BarnArt.Color(0xd7c29b), width - 0.13f);
            Pools.Add(node.TransformPoint(new Vector3(0, 0.14f, -0.18f)),
                new Color(0.12f, 0.084f, 0.041f), 1.65f);
        }

        public void LockedGate(Transform parent, Vector3 at, float yaw, float width, string label, string memo)
        {
            Transform shutter = BarnArt.Node("Raised shutter", parent, at, yaw);
            Art.Box("Corrugated shutter", shutter, Vector3.up * 3.02f,
                new Vector3(width, 0.62f, 0.22f), Art.Metal);
            for (int index = 0; index < 4; index++)
                Art.Box("Shutter ridge", shutter, new Vector3(0, 2.78f + index * 0.15f, -0.13f),
                    new Vector3(width - 0.05f, 0.041f, 0.04f), Art.Trim);
            Sign(shutter, label, new Vector3(0, 2.78f, -0.16f), 0, width, 0.30f);
            Transform notice = Art.Box("Shutter inspection tag", shutter,
                new Vector3(-width / 2 - 0.15f, 1.47f, -0.16f), new Vector3(0.24f, 0.29f, 0.10f), Art.Paper, true);
            notice.gameObject.layer = BarnLayers.Device;
            notice.gameObject.AddComponent<Readable>().TextKey = memo;
            Door(parent, at, yaw, width, true);
        }

        public WingDoor Door(Transform parent, Vector3 at, float yaw, float width, bool open)
        {
            Transform node = DoorFrame(parent, at, yaw, width);
            Transform hinge = BarnArt.Node("Hinge", node, Vector3.left * width / 2);
            Transform slab = Art.Box("Door slab", hinge, new Vector3(width / 2, 1.19f, 0),
                new Vector3(width - 0.035f, 2.35f, 0.10f), Art.Green, true);
            slab.gameObject.layer = BarnLayers.Device;
            for (int side = -1; side <= 1; side += 2)
            {
                Art.Box("Kick plate", hinge, new Vector3(width / 2, 0.28f, side * 0.06f),
                    new Vector3(width - 0.1f, 0.38f, 0.028f), Art.Metal);
                Art.Box("Pull handle", hinge, new Vector3(width - 0.20f, 1.06f, side * 0.095f),
                    new Vector3(0.24f, 0.055f, 0.12f), Art.Brass);
            }
            Transform brace = Art.Box("Door brace", hinge, new Vector3(width / 2, 1.03f, -0.11f),
                new Vector3(width + 0.08f, 0.08f, 0.10f), Art.Brass);
            brace.gameObject.SetActive(false);

            var door = node.gameObject.AddComponent<WingDoor>();
            door.Install(Game, hinge, brace, new Vector3(width, 2.35f, 0.18f), open);
            Doors.Add(door);
            // Give paths room around the parked leaf. WingDoor carves the opening when it closes.
            if (open)
                AddToNavigation(slab);
            return door;
        }

        public Transform DoorFrame(Transform parent, Vector3 at, float yaw, float width)
        {
            Transform node = BarnArt.Node("Door frame", parent, at, yaw);
            foreach (int side in new[] { -1, 1 })
                Art.Box("Jamb", node, new Vector3(side * width / 2, 1.27f, 0),
                    new Vector3(0.115f, 2.54f, 0.24f), Art.Trim);
            Art.Box("Lintel", node, new Vector3(0, 2.55f, 0),
                new Vector3(width + 0.16f, 0.13f, 0.24f), Art.Trim);
            return node;
        }

        public void Breaker(Transform parent, Vector3 position, float yaw, int wing, string location)
        {
            Transform breaker = BarnArt.Node("Circuit breaker", parent, position, yaw);
            Art.Box("Breaker housing", breaker, Vector3.zero, new Vector3(0.64f, 0.73f, 0.15f), Art.Metal, true);
            Art.Box("Lever slot", breaker, new Vector3(-0.034f, -0.02f, -0.09f), new Vector3(0.15f, 0.32f, 0.032f), Art.Trim);
            Art.Box("Breaker handle", breaker, new Vector3(-0.034f, 0.05f, -0.123f), new Vector3(0.12f, 0.14f, 0.08f), Art.Red);
            Art.Type(breaker, "sign.breaker", new Vector3(0, 0.245f, -0.095f), 0, 0.103f, BarnArt.Color(0xd0bd8b));
            var panel = breaker.gameObject.AddComponent<BreakerBox>();
            panel.Circuit = Power[wing];
            panel.Location = location;
            if (location == "wing.arcade")
            {
                ArcadeAccess = panel;
                Transform indicator = BarnArt.Node("Arcade reel indicator", breaker, new Vector3(0.20f, 0.08f, -0.115f));
                Art.Box("Ready lamp", indicator, Vector3.zero, new Vector3(0.076f, 0.076f, 0.035f), Art.Mint);
                var glow = indicator.gameObject.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = BarnArt.Color(0xb1e3b1);
                glow.range = 1.2f;
                glow.intensity = 0.58f;
                glow.shadows = LightShadows.None;
                panel.SetupTransition(Game, indicator.gameObject);
            }
        }

        public void Speaker(Transform parent, Vector3 at, int wing, float volume)
        {
            Transform node = BarnArt.Node("Speaker", parent, at);
            Art.Box("Speaker housing", node, Vector3.zero, new Vector3(0.46f, 0.49f, 0.34f), Art.Trim);
            for (int stripe = -3; stripe <= 3; stripe++)
                Art.Box("Baffle", node, new Vector3(0, stripe * 0.046f, -0.181f),
                    new Vector3(0.38f, 0.012f, 0.022f), Art.Metal);
            AudioSource speaker = BarnAudio.CreateSource("Show speaker", node, node.position, true);
            speaker.maxDistance = 19;
            Power[wing].Register(speaker, volume);
        }

        public void Finish(int layout)
        {
            Physics.SyncTransforms();
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.39f;
            settings.agentHeight = 1.98f;
            settings.agentSlope = 40;
            settings.agentClimb = 0.29f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.13f;
            settings.overrideTileSize = true;
            settings.tileSize = 128;
            Bounds bounds = NavigationBounds();
            var timer = Stopwatch.StartNew();
            data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (data == null)
                throw new InvalidOperationException("The Play Barn floor plan did not produce navigation data.");
            nav = NavMesh.AddNavMeshData(data);
            Debug.Log($"NAVMESH_MS {timer.ElapsedMilliseconds} SOURCES {sources.Count}");
            Debug.Log(FormattableString.Invariant($"WALKABLE_M2 {WalkableArea():F2}"));

            Pools.Bind(layout);
            timer.Restart();
            scenery.Combine(Root);
            Debug.Log($"MERGE_MS {timer.ElapsedMilliseconds}");
        }

        private Bounds NavigationBounds()
        {
            Bounds world = SourceBounds(sources[0]);
            for (int index = 1; index < sources.Count; index++)
                world.Encapsulate(SourceBounds(sources[index]));
            world.Expand(4);
            return world;
        }

        private static Bounds SourceBounds(NavMeshBuildSource source)
        {
            Vector3 x = source.transform.MultiplyVector(Vector3.right * source.size.x);
            Vector3 y = source.transform.MultiplyVector(Vector3.up * source.size.y);
            Vector3 z = source.transform.MultiplyVector(Vector3.forward * source.size.z);
            var size = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            return new Bounds(source.transform.MultiplyPoint3x4(Vector3.zero), size);
        }

        private static float WalkableArea()
        {
            NavMeshTriangulation mesh = NavMesh.CalculateTriangulation();
            float area = 0;
            for (int index = 0; index < mesh.indices.Length; index += 3)
            {
                Vector3 start = mesh.vertices[mesh.indices[index]];
                Vector3 edge = mesh.vertices[mesh.indices[index + 1]] - start;
                Vector3 diagonal = mesh.vertices[mesh.indices[index + 2]] - start;
                area += Mathf.Abs(edge.x * diagonal.z - edge.z * diagonal.x) * 0.5f;
            }
            return area;
        }

        public void Dispose()
        {
            if (Root == null)
                return;
            Root.gameObject.SetActive(false);
            if (nav.valid)
                nav.Remove();
            if (data != null)
                UnityEngine.Object.Destroy(data);
            scenery.Release();
            UnityEngine.Object.Destroy(Root.gameObject);
        }
    }
}
