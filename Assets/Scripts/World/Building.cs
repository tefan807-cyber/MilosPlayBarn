using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    public sealed class Building : IDisposable
    {
        public Transform Root { get; }
        public BarnArt Art { get; }
        public BarnGame Game { get; }
        public List<HideSpot> Hides { get; } = new List<HideSpot>();
        public List<WingDoor> Doors { get; } = new List<WingDoor>();
        public List<EvidencePickup> Evidence { get; } = new List<EvidencePickup>();
        public BakedPools Pools { get; } = new BakedPools();
        public PowerCircuit[] Power { get; }
        public Transform Stage { get; set; }
        public VhsDeck Deck { get; set; }

        private readonly List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        private readonly SceneryBatch scenery = new SceneryBatch();
        private NavMeshData data;
        private NavMeshDataInstance nav;

        public Building(BarnGame game, BarnArt art)
        {
            Game = game;
            Art = art;
            Root = BarnArt.Node("Milo's Play Barn", game.transform, Vector3.zero);
            Power = new PowerCircuit[4];
            for (int index = 0; index < Power.Length; index++)
                Power[index] = new PowerCircuit(game.Audio, game.Save.settings, Pools, index);
        }

        public Transform FixedBox(string name, Transform parent, Vector3 center, Vector3 size, Material material)
        {
            Transform shape = Art.Box(name, parent, center, size, material, true);
            AddToNavigation(shape);
            return shape;
        }

        public void AddToNavigation(Transform shape)
        {
            var source = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = shape.lossyScale,
                transform = Matrix4x4.TRS(shape.position, shape.rotation, Vector3.one),
                area = 0
            };
            sources.Add(source);
        }

        public void Floor(Transform parent, Vector3 center, Vector3 size, Material material, Surface surface)
        {
            Transform floor = FixedBox("Walkable floor", parent, center, size, material);
            floor.gameObject.AddComponent<FloorSurface>().Kind = surface;
        }

        public void Wall(Transform parent, Vector3 center, float length, float yaw, Material accent)
        {
            Transform wall = BarnArt.Node("Wall panels", parent, center, yaw);
            FixedBox("Plaster", wall, new Vector3(0, 1.68f, 0), new Vector3(length, 3.36f, 0.24f), Art.Wall);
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

        public void CrossWall(Transform parent, float x, float from, float to, Material trim) =>
            Wall(parent, new Vector3(x, 0, (from + to) / 2), to - from, 90, trim);

        public void LongWall(Transform parent, float z, float from, float to, Material trim) =>
            Wall(parent, new Vector3((from + to) / 2, 0, z), to - from, 0, trim);

        public void Ceiling(Transform parent, Vector3 center, Vector3 size)
        {
            Art.Box("Acoustic ceiling", parent, center, size, Art.Ceiling, true);
            for (float x = -size.x / 2 + 2; x < size.x / 2; x += 3.6f)
                Art.Box("Ceiling rail", parent, center + new Vector3(x, -0.17f, 0),
                    new Vector3(0.06f, 0.06f, size.z), Art.Trim);
        }

        public void Lamp(Transform parent, Vector3 position, Color color, float radius, int wing, bool tube = true)
        {
            Transform basePlate = BarnArt.Node("Practical fixture", parent, position);
            Art.Box("Fixture housing", basePlate, Vector3.zero, new Vector3(1.14f, 0.10f, 0.27f), Art.Trim);
            Material lens = tube ? Art.Cream : Art.Brass;
            Transform bulb = Art.Box("Powered diffuser", basePlate, new Vector3(0, -0.067f, 0),
                new Vector3(0.97f, 0.035f, 0.182f), lens);
            bulb.GetComponent<MeshRenderer>().sharedMaterial = Art.Mint;
            Power[wing].Register(bulb.gameObject);
            Pools.Add(basePlate.position + Vector3.down * 0.20f, color, radius);
        }

        public void Sign(Transform parent, string key, Vector3 at, float yaw, float width, float height)
        {
            Transform node = BarnArt.Node(key, parent, at, yaw);
            Art.Box("Sign Housing", node, Vector3.zero, new Vector3(width, height, 0.055f), Art.Trim);
            Art.Box("Painted enamel", node, Vector3.back * 0.032f,
                new Vector3(width - 0.045f, height - 0.045f, 0.014f), Art.Brass);
            Art.Type(node, key, Vector3.back * 0.048f, 0, height * 0.62f, BarnArt.Color(0x292720));
        }

        public void LockedGate(Transform parent, Vector3 at, float yaw, float width, string label, string memo)
        {
            Transform shutter = BarnArt.Node("Sealed shutter", parent, at, yaw);
            Transform leaf = Art.Box("Corrugated shutter", shutter, Vector3.up * 1.32f,
                new Vector3(width, 2.64f, 0.22f), Art.Metal, true);
            AddToNavigation(leaf);
            leaf.gameObject.layer = BarnLayers.Device;
            leaf.gameObject.AddComponent<Readable>().TextKey = memo;
            for (int index = 1; index < 15; index++)
                Art.Box("Shutter ridge", shutter, new Vector3(0, index * 0.17f, -0.13f),
                    new Vector3(width - 0.05f, 0.041f, 0.04f), Art.Trim);
            Sign(shutter, label, new Vector3(0, 2.71f, -0.16f), 0, width, 0.30f);
        }

        public void Door(Transform parent, Vector3 at, float yaw, float width, bool open)
        {
            Transform node = BarnArt.Node("Swing door", parent, at, yaw);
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
                Art.Box("Jamb", node, new Vector3(side * width / 2, 1.27f, 0),
                    new Vector3(0.115f, 2.54f, 0.24f), Art.Trim);
            }
            Art.Box("Lintel", node, new Vector3(0, 2.55f, 0),
                new Vector3(width + 0.16f, 0.13f, 0.24f), Art.Trim);
            Transform brace = Art.Box("Door brace", hinge, new Vector3(width / 2, 1.03f, -0.11f),
                new Vector3(width + 0.08f, 0.08f, 0.10f), Art.Brass);
            brace.gameObject.SetActive(false);

            var door = node.gameObject.AddComponent<WingDoor>();
            door.Install(Game, hinge, brace, new Vector3(width, 2.35f, 0.18f), open);
            Doors.Add(door);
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
            data = NavMeshBuilder.BuildNavMeshData(settings, sources,
                new Bounds(new Vector3(15, 0, 21), new Vector3(88, 24, 77)), Vector3.zero, Quaternion.identity);
            if (data == null)
                throw new InvalidOperationException("The Play Barn floor plan did not produce navigation data.");
            nav = NavMesh.AddNavMeshData(data);
            Pools.Bind(layout);
            scenery.Combine(Root);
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
